using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Araba radyosu: muzik oyunun icinde aninda uretilir (telifsiz, disaridan sarki yok).
    /// Kanallar: Ceyo FM (pop), Zip Lo-Fi, Gece Synth, Ceyo Haber (haber basliklari; Android'de sesli okunur, ekranda yazi).
    /// </summary>
    public class Radyo : MonoBehaviour
    {
        public static Radyo I;
        public static readonly string[] Channels = { "KAPALI", "Ceyo FM", "Zıp Lo-Fi", "Gece Synth", "Ceyo Haber" };
        public static int channel;
        public static Rect btnRect = new Rect(-1, -1, 0, 0);
        AudioSource src;
        const int SR = 22050;
        // ses ipligi icin kopyalar
        volatile int ch;
        volatile float vol;
        double t;
        uint noise = 22222;
        float hpPrev, lpCrackle, lpOut;
        string ticker = "";
        float newsT = 3f;
        int newsIdx;

        static readonly string[] News =
        {
            "Ceyo City'de trafik yoğun, sürücülerin dikkatli olması bekleniyor.",
            "Zıp Adası'na feribot seferleri her gün devam ediyor.",
            "Ceyo Burger yeni menüsünü tanıttı, drive-thru önünde kuyruk var.",
            "Polis, şehir merkezinde hız yapan sürücülere ceza yağdırdı.",
            "Ceyo Ring pistinde tur rekoru yine kırıldı.",
            "ZıpHat yeni sınırsız paketini duyurdu.",
            "Uzmanlar uyarıyor: para isteyen uygulamalara güvenmeyin.",
            "Arabalı sinemada bu akşam yeni film var.",
            "Dağ yolunda sis bekleniyor, farlarınızı açın.",
            "Liman Kasabası'nda balıkçılar bereketli bir gün geçirdi.",
        };

        void Awake() { I = this; channel = PlayerPrefs.GetInt("radyo_kanal", 0); }

        void Start()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.clip = AudioClip.Create("radyo", SR * 2, 1, SR, true, OnRead);
            src.loop = true; src.spatialBlend = 0f; src.volume = 0.55f;
            src.Play();
        }

        public static void Next()
        {
            channel = (channel + 1) % Channels.Length;
            PlayerPrefs.SetInt("radyo_kanal", channel);
            if (I != null) { I.newsT = 1.5f; I.ticker = ""; }
            Erisim.Speak(Loc.T(Channels[channel]));
        }

        void Update()
        {
            Game g = Game.I;
            bool on = g != null && g.inCar && (g.state == GameState.Playing || g.state == GameState.Phone || g.state == GameState.Map) && channel > 0;
            ch = on ? channel : 0;
            vol = on ? 1f : 0f;
            if (on && channel == 4)
            {
                newsT -= Time.deltaTime;
                if (newsT <= 0f)
                {
                    newsT = 22f;
                    string n = newsIdx % 3 == 2 ? Loc.T("Hava durumu:") + " " + Hava.Text + ". " + Loc.T("Saat") + " " + Hud.PhoneTime() + "." : Loc.T(News[newsIdx % News.Length]);
                    newsIdx++;
                    ticker = n;
                    Erisim.SayAlways(n);
                    Erisim.Caption(Loc.T("Ceyo Haber:") + " " + n);
                }
            }
        }

        // ---------------------------------------------------------------- muzik uretimi (ses ipligi)
        float Noise() { noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; return (noise & 0xFFFF) / 32768f - 1f; }
        static float Hz(int semi) { return 440f * Mathf.Pow(2f, (semi - 9) / 12f); }   // 0 = C4
        static float Tri(double ph) { float f = (float)(ph - System.Math.Floor(ph)); return 4f * Mathf.Abs(f - 0.5f) - 1f; }
        static float Saw(double ph) { float f = (float)(ph - System.Math.Floor(ph)); return f * 2f - 1f; }
        static float Sq(double ph) { return (ph - System.Math.Floor(ph)) < 0.5 ? 0.7f : -0.7f; }

        static readonly int[][] ProgPop = { new[] { 0, 4, 7 }, new[] { 7, 11, 14 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 } };       // I V vi IV
        static readonly int[][] ProgLofi = { new[] { 2, 5, 9, 12 }, new[] { 7, 11, 14, 17 }, new[] { 0, 4, 7, 11 }, new[] { 9, 12, 16, 19 } }; // ii7 V7 Imaj7 vi7
        static readonly int[][] ProgSynth = { new[] { 9, 12, 16 }, new[] { 5, 9, 12 }, new[] { 0, 4, 7 }, new[] { 7, 11, 14 } };      // vi IV I V

        static uint Hash(int a, int b) { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h; }

        void OnRead(float[] data)
        {
            int c = ch;
            float v = vol;
            for (int i = 0; i < data.Length; i++)
            {
                float s = 0f;
                if (c >= 1 && c <= 3) s = Music(c);
                else if (c == 4) s = Jingle();
                lpOut += (s - lpOut) * (c == 2 ? 0.35f : 0.75f);
                data[i] = Mathf.Clamp(lpOut * v, -1f, 1f);
                t += 1.0 / SR;
            }
        }

        float Jingle()
        {
            // haber kanali: her 22 sn'de kisa 3 notali tanitim, arada hafif fon
            double u = t % 22.0;
            float s = 0f;
            if (u < 0.9)
            {
                int n = (int)(u / 0.3);
                int[] notes = { 7, 12, 16 };
                double ph = t * Hz(notes[Mathf.Clamp(n, 0, 2)] + 12);
                float env = Mathf.Exp(-(float)(u % 0.3) * 8f);
                s += Tri(ph) * env * 0.25f;
            }
            s += Mathf.Sin((float)(t * Hz(-12) * 2.0 * System.Math.PI)) * 0.03f;
            return s;
        }

        float Music(int c)
        {
            float bpm = c == 1 ? 112f : c == 2 ? 78f : 100f;
            double beat = t * bpm / 60.0;
            int b = (int)beat;
            float bf = (float)(beat - b);
            int bar = b / 4, inBar = b % 4;
            int song = bar / 16;                                // 16 olcude bir yeni "sarki"
            int key = (int)(Hash(song, c) % 7) - 3;
            int[][] prog = c == 1 ? ProgPop : c == 2 ? ProgLofi : ProgSynth;
            int[] ch3 = prog[bar % 4];
            float s = 0f;
            // pad (akorlar)
            for (int k = 0; k < ch3.Length; k++)
            {
                double ph = t * Hz(ch3[k] + key);
                s += (c == 3 ? Saw(ph) * 0.35f : Mathf.Sin((float)(ph * 2.0 * System.Math.PI))) * (c == 2 ? 0.05f : 0.045f);
            }
            // bas
            int bassStep = (int)(beat * 2) % 8;
            float bEnv = Mathf.Exp(-(float)((beat * 2) % 1.0) * (c == 2 ? 2f : 4f));
            double bph = t * Hz(ch3[0] + key - 24);
            s += (c == 3 ? Sq(bph) * 0.5f : Mathf.Sin((float)(bph * 2.0 * System.Math.PI)) + 0.3f * Mathf.Sin((float)(bph * 6.0 * System.Math.PI))) * 0.16f * bEnv * (c == 2 && bassStep % 2 == 1 ? 0.4f : 1f);
            // melodi / arpej (16'liklar)
            int st = (int)(beat * 4);
            float sf = (float)(beat * 4 - st);
            uint h = Hash(st % 64 + song * 64, c);
            bool play = c == 3 || (h & 3) != 0;
            if (play)
            {
                int note = ch3[c == 3 ? st % ch3.Length : (int)((h >> 3) % (uint)ch3.Length)] + 12 + ((h >> 7) % 4 == 0 ? 12 : 0);
                float env = Mathf.Exp(-sf * (c == 2 ? 3f : 6f));
                double mph = t * Hz(note + key);
                s += (c == 1 ? Sq(mph) * 0.6f : Tri(mph)) * 0.07f * env;
            }
            // davul
            float kick = 0f, snare = 0f, hat = 0f;
            if (inBar == 0 || inBar == 2 || (c == 1 && inBar == 3 && bf > 0.5f))
            {
                float kt = c == 1 && inBar == 3 ? bf - 0.5f : bf;
                kick = Mathf.Sin(2f * Mathf.PI * (50f + 120f * Mathf.Exp(-kt * 25f)) * kt) * Mathf.Exp(-kt * 9f) * 0.5f;
            }
            if (inBar == 1 || inBar == 3) snare = Noise() * Mathf.Exp(-bf * 14f) * (c == 2 ? 0.12f : 0.22f);
            float ef = (float)((beat * 2) % 1.0);
            float n = Noise();
            hat = (n - hpPrev) * Mathf.Exp(-ef * 30f) * (c == 2 ? 0.05f : 0.08f);
            hpPrev = n;
            s += kick + snare + hat;
            if (c == 2)
            {
                // plak cizirtisi
                float cr = Noise();
                lpCrackle += (cr - lpCrackle) * 0.1f;
                s += lpCrackle * 0.02f + ((noise & 0x3FF) == 0 ? 0.15f : 0f);
            }
            return s;
        }

        // ---------------------------------------------------------------- dugme
        GUIStyle bs;

        void OnGUI()
        {
            Game g = Game.I;
            btnRect = new Rect(-1, -1, 0, 0);
            if (g == null || !g.inCar || g.state != GameState.Playing || Hud.hideAll) return;
            float S = Screen.height / 720f;
            if (bs == null || bs.fontSize != (int)(16 * S * Ayarlar.TextScale)) bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(16 * S * Ayarlar.TextScale), fontStyle = FontStyle.Bold, wordWrap = false };
            Rect r = new Rect(18 * S, 256 * S, 230 * S, 44 * S);
            btnRect = r;
            if (GUI.Button(r, "♪ " + Loc.T(Channels[channel]), bs)) Next();
            if (channel == 4 && !string.IsNullOrEmpty(ticker))
            {
                GUIStyle ts = new GUIStyle(GUI.skin.label) { fontSize = (int)(14 * S * Ayarlar.TextScale), wordWrap = true };
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(r.x, r.yMax + 4 * S, 300 * S, 60 * S), Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 6 * S, r.yMax + 6 * S, 290 * S, 56 * S), ticker, ts);
            }
        }
    }
}
