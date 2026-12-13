using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Erisilebilirlik: sesli menu (Android TextToSpeech), ses gostergeleri ve altyazi,
    /// titresim, mono ses, ilk acilista epilepsi uyarisi, flas sinirlayici (saniyede en fazla 3),
    /// kontrol dugmelerini surukleyip yerlestirme.
    /// </summary>
    public class Erisim : MonoBehaviour
    {
        public static Erisim I;

        // ---------------------------------------------------------------- flas sinirlayici
        static float flashWin;
        static int flashCount;
        /// <summary>Parlak bir efekt (patlama, namlu alevi) gosterilebilir mi? Her durumda saniyede en fazla 3.</summary>
        public static bool AllowFlash()
        {
            if (Ayarlar.epi) return false;
            float t = Time.unscaledTime;
            if (t - flashWin > 1f) { flashWin = t; flashCount = 0; }
            if (flashCount >= 3) return false;
            flashCount++;
            return true;
        }

        // ---------------------------------------------------------------- titresim
        static float lastVib;
        public static void Vibrate()
        {
            if (!Ayarlar.vibrate || Time.unscaledTime - lastVib < 0.35f) return;
            lastVib = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        // ---------------------------------------------------------------- mono ses
        static bool monoApplied;
        public static void ApplyMono()
        {
            if (monoApplied == Ayarlar.mono) return;
            monoApplied = Ayarlar.mono;
            AudioConfiguration ac = AudioSettings.GetConfiguration();
            ac.speakerMode = Ayarlar.mono ? AudioSpeakerMode.Mono : AudioSpeakerMode.Stereo;
            AudioSettings.Reset(ac);
        }

        // ---------------------------------------------------------------- sesli menu
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject tts;
        bool ttsReady;
        class TtsInit : AndroidJavaProxy
        {
            readonly Erisim e;
            public TtsInit(Erisim e) : base("android.speech.tts.TextToSpeech$OnInitListener") { this.e = e; }
            public void onInit(int status) { e.ttsReady = status == 0; }
        }
#endif
        string lastSpoken; float lastSpokenT;

        /// <summary>Ayar ne olursa olsun sesli oku (radyo haberleri).</summary>
        public static void SayAlways(string text) { SpeakImpl(text, true); }

        public static void Speak(string text) { SpeakImpl(text, false); }

        static void SpeakImpl(string text, bool force)
        {
            if ((!Ayarlar.reader && !force) || I == null || string.IsNullOrEmpty(text)) return;
            text = text.Replace("\n", " ");
            if (text == I.lastSpoken && Time.unscaledTime - I.lastSpokenT < 1.2f) return;
            I.lastSpoken = text; I.lastSpokenT = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (I.tts == null)
                {
                    AndroidJavaObject act = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
                    I.tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", act, new TtsInit(I));
                }
                if (!I.ttsReady) return;
                AndroidJavaObject loc = new AndroidJavaObject("java.util.Locale", Ayarlar.en ? "en" : "tr", Ayarlar.en ? "US" : "TR");
                I.tts.Call<int>("setLanguage", loc);
                I.tts.Call<int>("speak", text, 0, null, "ceyo");
            }
            catch (System.Exception) { }
#endif
        }

        // ---------------------------------------------------------------- ses gostergeleri + altyazi
        struct SoundEv { public string label; public Vector3 pos; public float t; }
        readonly List<SoundEv> evs = new List<SoundEv>();

        public static void Sound(AudioClip c, Vector3 pos)
        {
            if (I == null || c == null || (!Ayarlar.soundInd && !Ayarlar.subs)) return;
            string l = null;
            if (c == Sfx.crash) l = "Çarpışma";
            else if (c == Sfx.boom) l = "Patlama";
            else if (c == Sfx.gun) l = "Silah sesi";
            else if (c == Sfx.horn) l = "Korna";
            else if (c == Sfx.siren) l = "Siren";
            else if (c == Sfx.ring) l = "Telefon çalıyor";
            if (l == null) return;
            for (int i = 0; i < I.evs.Count; i++)
                if (I.evs[i].label == l && Time.time - I.evs[i].t < 0.6f) return;
            I.evs.Add(new SoundEv { label = l, pos = pos, t = Time.time });
            if (I.evs.Count > 8) I.evs.RemoveAt(0);
        }

        /// <summary>Altyaziya metin (diyalog / bildirim) ekler.</summary>
        public static void Caption(string text)
        {
            if (I == null || !Ayarlar.subs) return;
            I.evs.Add(new SoundEv { label = text, pos = new Vector3(float.NaN, 0, 0), t = Time.time });
            if (I.evs.Count > 8) I.evs.RemoveAt(0);
        }

        float sirenScan;

        void Awake() { I = this; }

        void Start()
        {
            Ayarlar.Load();
            ApplyMono();
        }

        void Update()
        {
            ApplyMono();
            if (Game.I != null) Game.I.SoftBloom();
            for (int i = evs.Count - 1; i >= 0; i--) if (Time.time - evs[i].t > 3.5f || Time.time < evs[i].t) evs.RemoveAt(i);
            // yaklasan siren
            if ((Ayarlar.soundInd || Ayarlar.subs) && Game.I != null && Game.I.cam != null && (sirenScan -= Time.deltaTime) <= 0f)
            {
                sirenScan = 1.2f;
                Vector3 cp = Game.I.cam.transform.position;
                for (int i = 0; i < Vehicle.All.Count; i++)
                {
                    Vehicle v = Vehicle.All[i];
                    if (v == null || !v.isPolice || v.sirenOn <= 0f) continue;
                    if ((v.transform.position - cp).sqrMagnitude < 90f * 90f) { Sound(Sfx.siren, v.transform.position); break; }
                }
            }
            // yavas mod: sadece offline ve oynarken
            if (Game.I != null && Time.timeScale > 0f)
            {
                float want = (!Online.InRoom && Game.I.state == GameState.Playing) ? Ayarlar.SlowFactor : 1f;
                if (Mathf.Abs(Time.timeScale - want) > 0.01f) Time.timeScale = want;
            }
        }

        // ---------------------------------------------------------------- dugme duzenleme
        public static bool editing;
        static int dragIdx = -1;
        public static readonly string[] BtnKeys = { "sol", "sag", "gaz", "fren", "elfren", "nitro", "korna" };
        public static readonly string[] BtnNames = { "SOL", "SAĞ", "GAZ", "FREN", "EL FRENİ", "NİTRO", "KORNA" };

        /// <summary>Kaydedilmis kaydirma (ekranin H oraninda).</summary>
        public static Vector2 Offset(int i)
        {
            return new Vector2(PlayerPrefs.GetFloat("e_d_" + BtnKeys[i] + "_x", 0f), PlayerPrefs.GetFloat("e_d_" + BtnKeys[i] + "_y", 0f));
        }

        public static void ResetButtons()
        {
            foreach (string k in BtnKeys) { PlayerPrefs.DeleteKey("e_d_" + k + "_x"); PlayerPrefs.DeleteKey("e_d_" + k + "_y"); }
            PlayerPrefs.Save();
        }

        Texture2D white;

        void OnGUI()
        {
            GUI.depth = -50;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            float W = Screen.width, H = Screen.height, S = H / 720f;

            // ilk acilis: epilepsi uyarisi
            if (!Ayarlar.epiAsked && Game.I != null && Game.I.state == GameState.Title)
            {
                GUI.color = new Color(0, 0, 0, 0.92f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
                GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = (int)(26 * S * Ayarlar.TextScale), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(W * 0.5f - 480 * S, H * 0.18f, 960 * S, 70 * S), Loc.T("SAĞLIK UYARISI"), new GUIStyle(st) { fontSize = (int)(40 * S) });
                st.fontStyle = FontStyle.Normal;
                GUI.Label(new Rect(W * 0.5f - 480 * S, H * 0.18f + 80 * S, 960 * S, 220 * S),
                    Loc.T("Bu oyunda hızlı kamera hareketleri, parlak ışıklar ve yanıp sönen efektler olabilir. Işığa duyarlı epilepsin varsa Epilepsi Güvenli Modu'nu aç: sirenler sabit yanar, flaş efektleri kapanır, kamera yumuşak hareket eder. Bu ayarı sonra Ayarlar > Erişilebilirlik'ten değiştirebilirsin."), st);
                GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = (int)(24 * S), fontStyle = FontStyle.Bold };
                if (GUI.Button(new Rect(W * 0.5f - 430 * S, H * 0.18f + 320 * S, 420 * S, 80 * S), Loc.T("GÜVENLİ MODU AÇ"), b)) { Ayarlar.epi = true; Ayarlar.epiAsked = true; Ayarlar.Save(); }
                if (GUI.Button(new Rect(W * 0.5f + 10 * S, H * 0.18f + 320 * S, 420 * S, 80 * S), Loc.T("NORMAL DEVAM ET"), b)) { Ayarlar.epiAsked = true; Ayarlar.Save(); }
                return;
            }

            if (editing) { EditorGUI(W, H, S); return; }

            // ses gostergeleri + altyazi
            if (evs.Count == 0 || Game.I == null || Game.I.cam == null) return;
            Camera cam = Game.I.cam;
            float y = H - 210 * S;
            GUIStyle cs = new GUIStyle(GUI.skin.label) { fontSize = (int)(22 * S * Ayarlar.TextScale), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            for (int i = evs.Count - 1; i >= 0; i--)
            {
                SoundEv e = evs[i];
                float a = Mathf.Clamp01((3.5f - (Time.time - e.t)) * 2f);
                bool hasPos = !float.IsNaN(e.pos.x);
                if (Ayarlar.subs)
                {
                    string txt = hasPos ? "[" + Loc.T(e.label) + "]" : Loc.T(e.label);
                    Vector2 sz = cs.CalcSize(new GUIContent(txt));
                    Rect r = new Rect(W * 0.5f - sz.x * 0.5f - 14 * S, y, sz.x + 28 * S, 40 * S * Ayarlar.TextScale);
                    GUI.color = new Color(0, 0, 0, 0.7f * a); GUI.DrawTexture(r, white);
                    GUI.color = new Color(1, 1, 1, a); GUI.Label(r, txt, cs);
                    y -= 46 * S * Ayarlar.TextScale;
                }
                if (Ayarlar.soundInd && hasPos)
                {
                    // ekranin kenarinda yon oku
                    Vector3 d = cam.transform.InverseTransformDirection(e.pos - cam.transform.position);
                    float ang = Mathf.Atan2(d.x, d.z);
                    Vector2 c = new Vector2(W * 0.5f, H * 0.5f);
                    Vector2 dir = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang));
                    Vector2 p = c + dir * (H * 0.36f);
                    Matrix4x4 m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(ang * Mathf.Rad2Deg, p);
                    GUI.color = new Color(1f, 0.85f, 0.2f, a);
                    GUI.DrawTexture(new Rect(p.x - 6 * S, p.y - 26 * S, 12 * S, 34 * S), white);
                    GUI.DrawTexture(new Rect(p.x - 16 * S, p.y - 30 * S, 32 * S, 10 * S), white);
                    GUI.matrix = m;
                    GUIStyle ls = new GUIStyle(cs) { fontSize = (int)(16 * S * Ayarlar.TextScale) };
                    GUI.color = new Color(1, 1, 1, a);
                    GUI.Label(new Rect(p.x - 90 * S, p.y + 10 * S, 180 * S, 26 * S), Loc.T(e.label), ls);
                }
            }
            GUI.color = Color.white;
        }

        void EditorGUI(float W, float H, float S)
        {
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
            GUIStyle st = new GUIStyle(GUI.skin.label) { fontSize = (int)(24 * S), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            GUI.Label(new Rect(W * 0.5f - 400 * S, 20 * S, 800 * S, 60 * S), Loc.T("Düğmeleri sürükleyerek yerleştir"), st);
            Vector3[] b = Hud.CarButtons();
            Vector2 mp = Event.current.mousePosition;
            if (Event.current.type == EventType.MouseDown)
            {
                dragIdx = -1;
                for (int i = 0; i < b.Length; i++) if (b[i].z > 0f && (mp - new Vector2(b[i].x, b[i].y)).magnitude < b[i].z) { dragIdx = i; Event.current.Use(); break; }
            }
            if (Event.current.type == EventType.MouseDrag && dragIdx >= 0)
            {
                Vector2 o = Offset(dragIdx) + Event.current.delta / H;
                o.x = Mathf.Clamp(o.x, -2f, 2f); o.y = Mathf.Clamp(o.y, -1f, 1f);
                PlayerPrefs.SetFloat("e_d_" + BtnKeys[dragIdx] + "_x", o.x);
                PlayerPrefs.SetFloat("e_d_" + BtnKeys[dragIdx] + "_y", o.y);
                Event.current.Use();
            }
            if (Event.current.type == EventType.MouseUp) { dragIdx = -1; PlayerPrefs.Save(); }
            GUIStyle ls = new GUIStyle(st) { fontSize = (int)(17 * S) };
            for (int i = 0; i < b.Length; i++)
            {
                Rect r = new Rect(b[i].x - b[i].z, b[i].y - b[i].z, b[i].z * 2, b[i].z * 2);
                GUI.color = i == dragIdx ? new Color(1f, 0.82f, 0.2f, 0.8f) : new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(r, white);
                GUI.color = Color.white;
                GUI.Label(r, Loc.T(BtnNames[i]), ls);
            }
            GUIStyle bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(22 * S), fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(W * 0.5f - 330 * S, 90 * S, 320 * S, 60 * S), Loc.T("SIFIRLA"), bs)) ResetButtons();
            if (GUI.Button(new Rect(W * 0.5f + 10 * S, 90 * S, 320 * S, 60 * S), Loc.T("TAMAM"), bs)) { editing = false; PlayerPrefs.Save(); }
        }
    }
}
