using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Telefon kamerasi: serbest/ozcekim kamera, fotograf ceker, telefonun galerisine kaydeder.</summary>
    public class PhotoMode : MonoBehaviour
    {
        public static PhotoMode I;
        public static event Action<Camera> OnPhoto;
        float yaw, pitch = 8f, dist = 5f, zoomFov = 55f;
        bool selfie, hideUI, busy;
        float flashT, msgT;
        string msg = "";
        int finger = -1;
        Vector3 lastMouse;
        Texture2D white, ring;
        Texture2D thumb;

        public static string Dir { get { return Path.Combine(Application.persistentDataPath, "Fotograflar"); } }

        public static string[] Files()
        {
            try
            {
                if (!Directory.Exists(Dir)) return new string[0];
                string[] f = Directory.GetFiles(Dir, "*.jpg");
                Array.Sort(f);
                Array.Reverse(f);
                return f;
            }
            catch (Exception) { return new string[0]; }
        }

        void Awake()
        {
            I = this;
            white = new Texture2D(2, 2);
            white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            white.Apply();
            const int n = 128;
            ring = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    float a = Mathf.Clamp01(n / 2f - d) * (d > n / 2f - 9f || d < n / 2f - 16f ? 1f : 0f);
                    px[y * n + x] = new Color(1, 1, 1, a);
                }
            ring.SetPixels(px);
            ring.Apply();
        }

        public void Enter()
        {
            Game g = Game.I;
            g.rig.manual = true;
            yaw = g.cam.transform.eulerAngles.y;
            pitch = 8f;
            dist = g.inCar ? 7f : 3.2f;
            zoomFov = 55f;
            selfie = false;
            g.SetState(GameState.Photo);
        }

        public void Exit()
        {
            Game g = Game.I;
            g.rig.manual = false;
            g.rig.SnapBehind();
            g.cam.fieldOfView = Ayarlar.fov;
            g.SetState(GameState.Playing);
        }

        Vector3 Target()
        {
            Game g = Game.I;
            if (g.inCar && g.car != null) return g.car.transform.position + Vector3.up * (g.car.roofY * 0.6f);
            return g.player.transform.position + Vector3.up * 1.55f;
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Photo) return;
            float W = Screen.width, H = Screen.height;
            Vector2 d = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && finger < 0 && t.position.x < W * 0.78f && t.position.y > H * 0.15f) finger = t.fingerId;
                if (t.fingerId == finger)
                {
                    if (t.phase == TouchPhase.Moved) d += t.deltaPosition;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) finger = -1;
                }
            }
            if (Input.touchCount == 0)
            {
                finger = -1;
                if (!Application.isMobilePlatform && Input.GetMouseButton(1)) d += (Vector2)(Input.mousePosition - lastMouse);
                lastMouse = Input.mousePosition;
            }
            float k = 900f / Mathf.Max(1f, H) * 0.25f * Ayarlar.sens;
            yaw += d.x * k;
            pitch = Mathf.Clamp(pitch - d.y * k, -25f, 70f);

            Transform ct = g.cam.transform;
            Vector3 tg = Target();
            if (selfie && !g.inCar)
            {
                // ozcekim: telefon oyuncunun onunde, yuzune bakar
                Transform pt = g.player.transform;
                Vector3 side = Quaternion.Euler(0f, (yaw - pt.eulerAngles.y) * 0.3f, 0f) * pt.forward;
                Vector3 p = tg + side * 1.05f + pt.right * 0.25f + Vector3.up * (0.15f + pitch * 0.01f);
                ct.position = p;
                ct.rotation = Quaternion.LookRotation(tg + Vector3.up * 0.05f - p);
                g.cam.fieldOfView = Mathf.Clamp(zoomFov + 8f, 40f, 75f);
            }
            else
            {
                Quaternion r = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 back = r * Vector3.back;
                float allowed = dist;
                RaycastHit h;
                if (Physics.SphereCast(tg, 0.25f, back, out h, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                    allowed = Mathf.Max(0.8f, h.distance);
                Vector3 p = tg + back * allowed;
                if (p.y < 0.3f) p.y = 0.3f;
                ct.position = p;
                ct.rotation = Quaternion.LookRotation(tg - p);
                g.cam.fieldOfView = zoomFov;
            }
            if (flashT > 0f) flashT -= Time.unscaledDeltaTime;
            if (msgT > 0f) msgT -= Time.unscaledDeltaTime;
        }

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Photo) return;
            float W = Screen.width, H = Screen.height, S = H / 720f;
            if (flashT > 0f)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(flashT * 4f));
                GUI.DrawTexture(new Rect(0, 0, W, H), white);
                GUI.color = Color.white;
            }
            if (hideUI) return;
            GUIStyle btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(22 * S), fontStyle = FontStyle.Bold };
            GUIStyle lab = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * S), alignment = TextAnchor.MiddleLeft };
            // vizor cercevesi
            GUI.color = new Color(1, 1, 1, 0.35f);
            float m = 40 * S, L = 60 * S, th = 3 * S;
            GUI.DrawTexture(new Rect(m, m, L, th), white); GUI.DrawTexture(new Rect(m, m, th, L), white);
            GUI.DrawTexture(new Rect(W * 0.78f - m - L, m, L, th), white); GUI.DrawTexture(new Rect(W * 0.78f - m - th, m, th, L), white);
            GUI.DrawTexture(new Rect(m, H - m - th, L, th), white); GUI.DrawTexture(new Rect(m, H - m - L, th, L), white);
            GUI.DrawTexture(new Rect(W * 0.78f - m - L, H - m - th, L, th), white); GUI.DrawTexture(new Rect(W * 0.78f - m - th, H - m - L, th, L), white);
            GUI.color = Color.white;
            GUI.Label(new Rect(m + 14 * S, m + 8 * S, 700 * S, 34 * S), Loc.T("KAMERA") + (selfie ? "  •  " + Loc.T("ÖZÇEKİM") : "") + "   " + Loc.T("(parmağınla çevir)"), lab);

            // sag panel
            Rect panel = new Rect(W * 0.8f, 0, W * 0.2f, H);
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(panel, white);
            GUI.color = Color.white;
            float cx = panel.center.x, bw = panel.width - 30 * S;
            Rect shot = new Rect(cx - 62 * S, H * 0.5f - 62 * S, 124 * S, 124 * S);
            GUI.DrawTexture(shot, ring);
            if (GUI.Button(new Rect(shot.x + 18 * S, shot.y + 18 * S, 88 * S, 88 * S), "", GUIStyle.none) && !busy) StartCoroutine(Capture());
            GUI.color = new Color(1, 1, 1, 0.9f);
            GUI.DrawTexture(new Rect(shot.x + 22 * S, shot.y + 22 * S, 80 * S, 80 * S), ring);
            GUI.color = Color.white;
            float y = 30 * S;
            if (GUI.Button(new Rect(cx - bw / 2, y, bw, 64 * S), Loc.T("KAPAT"), btn)) { Exit(); return; }
            y += 80 * S;
            if (!g.inCar && GUI.Button(new Rect(cx - bw / 2, y, bw, 64 * S), selfie ? Loc.T("ARKA KAMERA") : Loc.T("ÖZÇEKİM"), btn)) selfie = !selfie;
            y = H * 0.5f + 90 * S;
            if (GUI.Button(new Rect(cx - bw / 2, y, bw * 0.47f, 64 * S), "−", btn)) { dist = Mathf.Min(dist + 1f, 14f); zoomFov = Mathf.Min(zoomFov + 6f, 75f); }
            if (GUI.Button(new Rect(cx + bw * 0.03f, y, bw * 0.47f, 64 * S), "+", btn)) { dist = Mathf.Max(dist - 1f, 1.4f); zoomFov = Mathf.Max(zoomFov - 6f, 22f); }
            y += 80 * S;
            if (thumb != null)
            {
                Rect tr = new Rect(cx - bw / 2, y, bw, bw * thumb.height / Mathf.Max(1, thumb.width));
                GUI.DrawTexture(tr, thumb, ScaleMode.ScaleToFit);
            }
            if (msgT > 0f)
            {
                GUIStyle c = new GUIStyle(lab) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * S) };
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(W * 0.39f - 300 * S, H - 110 * S, 600 * S, 56 * S), white);
                GUI.color = new Color(1f, 0.9f, 0.4f);
                GUI.Label(new Rect(W * 0.39f - 300 * S, H - 110 * S, 600 * S, 56 * S), msg, c);
                GUI.color = Color.white;
            }
        }

        IEnumerator Capture()
        {
            busy = true;
            hideUI = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D tex = null;
            try
            {
                tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                tex.Apply();
            }
            catch (Exception e) { Debug.Log("Ekran alinamadi: " + e.Message); }
            hideUI = false;
            flashT = Ayarlar.epi ? 0f : 0.3f;
            Sfx.UI(Sfx.shutter, 0.9f);
            if (tex != null)
            {
                string saved = Save(tex);
                // kucuk onizleme
                if (thumb != null) Destroy(thumb);
                thumb = Scale(tex, 256);
                Destroy(tex);
                msg = saved != null ? Loc.T("Fotoğraf galeriye kaydedildi") : Loc.T("Fotoğraf kaydedilemedi");
                msgT = 2.2f;
            }
            if (OnPhoto != null) OnPhoto(Game.I.cam);
            busy = false;
        }

        static Texture2D Scale(Texture2D src, int w)
        {
            int h = Mathf.Max(1, src.height * w / Mathf.Max(1, src.width));
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0);
            Graphics.Blit(src, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        static string Save(Texture2D tex)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string name = "CeyoCity_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
                string path = Path.Combine(Dir, name);
                File.WriteAllBytes(path, tex.EncodeToJPG(92));
                ToGallery(path, name);
                return path;
            }
            catch (Exception e) { Debug.Log("Fotograf kaydedilemedi: " + e.Message); return null; }
        }

        /// <summary>Android: fotografi telefonun Galeri uygulamasina ekler (MediaStore).</summary>
        static void ToGallery(string path, string name)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject act = up.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject cr = act.Call<AndroidJavaObject>("getContentResolver");
                AndroidJavaClass media = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                media.CallStatic<string>("insertImage", cr, path, name, "Ceyo City");
            }
            catch (Exception e) { Debug.Log("Galeriye eklenemedi: " + e.Message); }
#elif UNITY_WEBGL && !UNITY_EDITOR
            try { Web.Kaydet(name, File.ReadAllBytes(path)); } catch (Exception e) { Debug.Log("Fotograf indirilemedi: " + e.Message); }
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try   // bilgisayar: Resimler\Ceyo City klasorune de kopyala
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Ceyo City");
                Directory.CreateDirectory(d);
                File.Copy(path, Path.Combine(d, name), true);
            }
            catch (Exception e) { Debug.Log("Resimler klasorune kopyalanamadi: " + e.Message); }
#endif
        }

        public static Texture2D LoadPhoto(string path)
        {
            try
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGB24, false);
                t.LoadImage(File.ReadAllBytes(path));
                return t;
            }
            catch (Exception) { return null; }
        }
    }
}
