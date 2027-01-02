using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Oyuncu karakteri: model + ten / sac / ust / alt / ayakkabi rengi. Kod "model;ten;sac;ust;alt;ayak" (-1 = modelin kendi rengi).
    /// Kurucuda ozellestirme yok: kendi karakter dolabindan hazir bir karakter secer (yalniz kurucu hesabinda gorunur).
    /// </summary>
    public static class Karakter
    {
        public static readonly string[] Parca = { "ten", "sac", "ust", "alt", "ayak" };
        public static readonly Color[][] Renkler =
        {
            new[] { C(250, 220, 196), C(236, 190, 156), C(213, 158, 120), C(176, 120, 84), C(128, 84, 56), C(84, 54, 38) },
            new[] { C(22, 18, 16), C(62, 38, 22), C(116, 72, 36), C(206, 164, 92), C(150, 46, 26), C(150, 150, 155), C(238, 238, 238), C(60, 110, 200), C(214, 80, 150) },
            new[] { C(240, 240, 238), C(24, 24, 27), C(110, 112, 118), C(190, 30, 34), C(232, 120, 24), C(240, 200, 50), C(36, 140, 70), C(34, 90, 190), C(110, 60, 170), C(226, 110, 160) },
            new[] { C(30, 44, 84), C(66, 96, 150), C(24, 24, 27), C(104, 106, 112), C(196, 172, 128), C(86, 60, 40), C(70, 84, 52), C(140, 28, 32), C(232, 232, 230) },
            new[] { C(240, 240, 240), C(20, 20, 22), C(96, 62, 38), C(186, 30, 32), C(34, 90, 190), C(240, 180, 40), C(44, 150, 80) },
        };
        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }

        // ---------------------------------------------------------------- secim
        static string kod;
        /// <summary>Oyuncunun ozellestirmesi (kurucu disinda).</summary>
        public static string Kod
        {
            get { if (kod == null) kod = Temiz(PlayerPrefs.GetString("karakter", ""), false); return kod; }
            set { kod = Temiz(value, false); PlayerPrefs.SetString("karakter", kod); }
        }

        static string kurucuSec;
        /// <summary>Kurucunun karakter dolabindan sectigi model.</summary>
        public static string KurucuSec
        {
            get
            {
                if (kurucuSec == null) kurucuSec = PlayerPrefs.GetString("karakter_kurucu", "");
                if (kurucuSec == "" || !Person.Var(kurucuSec)) { List<string> o = Person.OzelAdlar(); return o.Count > 0 ? o[0] : "oyuncu"; }
                return kurucuSec;
            }
            set { kurucuSec = value; PlayerPrefs.SetString("karakter_kurucu", value); }
        }

        static bool KurucuMu { get { return Account.I != null && Account.I.IsFounder; } }
        /// <summary>Bu telefondaki oyuncunun gorunusu (online'da da bu gonderilir).</summary>
        public static string Ben { get { return KurucuMu ? KurucuSec : Kod; } }

        /// <summary>Gecersiz / yetkisiz kodu duzeltir: ozel karakterler yalniz kurucuda.</summary>
        public static string Temiz(string k, bool kurucu)
        {
            string[] p = (k ?? "").Split(';');
            string m = p[0];
            if (m == "" || !Person.Var(m) || (m.StartsWith("ozel_") && !kurucu) || m == "polis") m = "oyuncu";
            if (kurucu) return m;
            string s = m;
            for (int i = 0; i < 5; i++)
            {
                int v;
                if (i + 1 >= p.Length || !int.TryParse(p[i + 1], out v) || v < -1 || v >= Renkler[i].Length) v = -1;
                s += ";" + v;
            }
            return s;
        }

        public static int Renk(string k, int i) { string[] p = k.Split(';'); int v; return p.Length > i + 1 && int.TryParse(p[i + 1], out v) ? v : -1; }
        public static string Degis(string k, int i, int v) { string[] p = Temiz(k, false).Split(';'); p[i + 1] = v.ToString(); return string.Join(";", p); }
        public static string ModelDegis(string k, string m) { string[] p = Temiz(k, false).Split(';'); p[0] = m; return string.Join(";", p); }

        public static string Ad(string model)
        {
            if (model == "ozel_kiz") return "Ceyo Kız";
            if (model == "oyuncu") return "Klasik";
            if (model == "polis") return "Polis";
            int a = model.IndexOf('_'), n;
            if (a > 0 && int.TryParse(model.Substring(a + 1), out n)) return (model.StartsWith("kadin") ? "Kadın " : "Erkek ") + (n + 1);
            string s = model.StartsWith("ozel_") ? model.Substring(5) : model;
            s = s.Replace('_', ' ');
            return s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
        }

        // ---------------------------------------------------------------- renk uygulama (palet dokusunun kisiye ozel kopyasi)
        static Dictionary<string, int[][]> harita;
        static int[][] Bolge(string model)
        {
            if (harita == null)
            {
                harita = new Dictionary<string, int[][]>();
                TextAsset t = Resources.Load<TextAsset>("insan_parca");
                if (t != null)
                    foreach (string satir in t.text.Split('\n'))
                    {
                        string[] p = satir.Trim().Split(' ');
                        if (p.Length < 2) continue;
                        int[][] b = new int[5][];
                        for (int i = 0; i < 5; i++)
                        {
                            List<int> l = new List<int>();
                            foreach (string q in p)
                                if (q.StartsWith(Parca[i] + "=")) foreach (string z in q.Substring(Parca[i].Length + 1).Split(',')) { int v; if (int.TryParse(z, out v)) l.Add(v); }
                            b[i] = l.ToArray();
                        }
                        harita[p[0]] = b;
                    }
            }
            int[][] r;
            return harita.TryGetValue(model, out r) ? r : null;
        }

        public static void Boya(Person p, string k)
        {
            if (p == null || p.anim == null) return;
            bool var = false;
            for (int i = 0; i < 5; i++) var |= Renk(k, i) >= 0;
            int[][] b = Bolge(p.prefabName);
            if (!var || b == null) return;
            foreach (SkinnedMeshRenderer r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name != "govde_mesh") continue;
                Material m = r.material;                          // kopya (ortak malzeme degismez)
                Texture2D t = m.mainTexture as Texture2D;
                if (t == null) continue;
                Texture2D n = Object.Instantiate(t);
                for (int i = 0; i < 5; i++)
                {
                    int v = Renk(k, i);
                    if (v < 0 || b[i].Length == 0) continue;
                    Color h = Renkler[i][v];
                    float l0 = Mathf.Max(0.05f, Isik(t.GetPixel(b[i][0] % 16, b[i][0] / 16)));
                    foreach (int ix in b[i])
                    {
                        // parcanin ikinci tonlari (kol agzi, golge rengi) ana renge gore acik / koyu kalir
                        float f = Mathf.Clamp(Isik(t.GetPixel(ix % 16, ix / 16)) / l0, 0.55f, 1.35f);
                        n.SetPixel(ix % 16, ix / 16, new Color(Mathf.Clamp01(h.r * f), Mathf.Clamp01(h.g * f), Mathf.Clamp01(h.b * f), 1f));
                    }
                }
                n.Apply(false, false);
                m.mainTexture = n;
                p.gameObject.AddComponent<BoyaTemizle>().Al(m, n);
            }
        }
        static float Isik(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        class BoyaTemizle : MonoBehaviour
        {
            Material m; Texture2D t;
            public void Al(Material a, Texture2D b) { m = a; t = b; }
            void OnDestroy() { if (m != null) Destroy(m); if (t != null) Destroy(t); }
        }

        /// <summary>Kod ile insan olustur (oyuncu, online oyuncu, onizleme).</summary>
        public static Person Yap(Transform parent, string k, bool kurucu, int tohum)
        {
            k = Temiz(k, kurucu);
            string m = k.Split(';')[0];
            Person p = Person.CreateModel(parent, m, new System.Random(tohum));
            if (!kurucu) Boya(p, k);
            return p;
        }

        // ---------------------------------------------------------------- direksiyondaki eller icin renkler
        public static Color TenRengi
        {
            get { if (KurucuMu) return C(246, 212, 190); int v = Renk(Kod, 0); return v >= 0 ? Renkler[0][v] : C(226, 176, 142); }
        }
        public static Color KolRengi
        {
            get { if (KurucuMu) return C(26, 26, 30); int v = Renk(Kod, 2); return v >= 0 ? Renkler[2][v] : C(52, 62, 84); }
        }
        public static Color BacakRengi
        {
            get { if (KurucuMu) return C(30, 30, 36); int v = Renk(Kod, 3); return v >= 0 ? Renkler[3][v] : C(40, 52, 82); }
        }
        public static Color AyakRengi
        {
            get { if (KurucuMu) return C(18, 18, 20); int v = Renk(Kod, 4); return v >= 0 ? Renkler[Renkler.Length > 4 ? 4 : 3][v] : C(42, 40, 42); }
        }
    }

    /// <summary>Telefondaki karakter ekrani icin canli 3B onizleme (haritanin cok altinda, ayri kamera).</summary>
    public class KarakterSahne : MonoBehaviour
    {
        static KarakterSahne I;
        Camera cam; RenderTexture rt; Person p; string cur = "~"; float son, aci = 20f;
        static readonly Vector3 Yer = new Vector3(0f, -900f, 0f);

        public static Texture Goster(string kod, bool kurucu, float cevir)
        {
            if (I == null) I = new GameObject("karakter_sahne").AddComponent<KarakterSahne>();
            I.son = Time.unscaledTime;
            I.aci += cevir;
            if (!I.gameObject.activeSelf) I.gameObject.SetActive(true);
            I.Kur();
            string k = (kurucu ? "K" : "O") + kod;
            if (I.cur != k)
            {
                I.cur = k;
                if (I.p != null) Destroy(I.p.gameObject);
                I.p = Karakter.Yap(I.transform, kod, kurucu, 5);
                if (I.p != null && I.p.anim != null) I.p.anim.cullingType = AnimationCullingType.AlwaysAnimate;
            }
            if (I.p != null) I.p.transform.localRotation = Quaternion.Euler(0f, 180f + I.aci, 0f);
            return I.rt;
        }

        void Kur()
        {
            if (cam != null) return;
            transform.position = Yer;
            rt = new RenderTexture(384, 576, 24) { name = "karakter_onizleme" };
            GameObject c = new GameObject("kamera");
            c.transform.SetParent(transform, false);
            c.transform.localPosition = new Vector3(0f, 1.05f, -3.3f);
            c.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);
            cam = c.AddComponent<Camera>();
            cam.targetTexture = rt; cam.fieldOfView = 36f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 12f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.13f, 0.14f, 0.2f, 1f);
            cam.cullingMask = 1 << City.LayerPeople; cam.allowHDR = false; cam.allowMSAA = false;
            GameObject l = new GameObject("isik");
            l.transform.SetParent(transform, false);
            l.transform.localPosition = new Vector3(-1.4f, 2.6f, -2.2f);
            Light li = l.AddComponent<Light>();
            li.type = LightType.Point; li.range = 9f; li.intensity = 1.6f; li.cullingMask = 1 << City.LayerPeople; li.shadows = LightShadows.None;
        }

        void Update()
        {
            if (Time.unscaledTime - son < 0.4f) return;      // ekran kapandi: hicbir maliyeti kalmasin
            if (p != null) Destroy(p.gameObject);
            p = null; cur = "~";
            gameObject.SetActive(false);
        }

        void OnDestroy() { if (rt != null) rt.Release(); }
    }
}
