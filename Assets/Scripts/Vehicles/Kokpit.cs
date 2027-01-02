using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Ic kameradaki calisan parcalar: hiz / devir / yakit ibreleri, vites gostergesi, uyari isiklari, vites kolu (ya da direksiyon
    /// arkasi kulakciklar), el freni ve pedallar. Hepsi arabanin gercek durumundan okunur. Yerler: Resources/ic_parca.txt (modelden olculur).
    /// Modelin kendi kolu varsa ("vites" / "elfren" parcasi) o hareket eder, yoksa kodla uretilen konur.
    /// </summary>
    public class Kokpit : MonoBehaviour
    {
        public class Kayit
        {
            public Vector3 gos, gosN; public float gosW; public int stil;
            public int vitTip; public Vector3 vitUst, vitAlt;          // 0 modelin kendi kolu, 1 kulakcik, 2 uretilen kol
            public int hbTip; public Vector3 hbUst, hbAlt;             // 0 modelin kendi kolu, 1 uretilen
            public Vector3 pedal;
        }
        static Dictionary<string, Kayit> tablo;
        public static Kayit Bul(string model)
        {
            if (tablo == null)
            {
                tablo = new Dictionary<string, Kayit>();
                TextAsset a = Resources.Load<TextAsset>("ic_parca");
                if (a != null)
                    foreach (string satir in a.text.Split('\n'))
                    {
                        string[] p = satir.Trim().Split(' ');
                        if (p.Length < 26) continue;
                        float[] f = new float[25]; bool ok = true;
                        for (int i = 0; i < 25; i++) ok &= float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]);
                        if (!ok) continue;
                        tablo[p[0]] = new Kayit
                        {
                            gos = new Vector3(f[0], f[1], f[2]), gosN = new Vector3(f[3], f[4], f[5]), gosW = f[6], stil = Mathf.Clamp((int)f[7], 0, 2),
                            vitTip = (int)f[8], vitUst = new Vector3(f[9], f[10], f[11]), vitAlt = new Vector3(f[12], f[13], f[14]),
                            hbTip = (int)f[15], hbUst = new Vector3(f[16], f[17], f[18]), hbAlt = new Vector3(f[19], f[20], f[21]),
                            pedal = new Vector3(f[22], f[23], f[24])
                        };
                    }
            }
            Kayit k;
            return model != null && tablo.TryGetValue(model, out k) ? k : null;
        }

        Vehicle v; Kayit k; IcGoz.Kayit dir;
        Material yuz, ibre; Transform ibHiz, ibDevir, ibYakit; GameObject isikP, isikM;
        Transform vitesT, frenT, pGaz, pFren, pDeb, kulSol, kulSag;
        Mesh vitesM; Vector3[] vitesV; float vitesH; Mesh vitesEski; MeshFilter vitesF;
        Mesh yaziM; int yaziVites = -99, yaziHiz = -99;
        readonly List<Object> cop = new List<Object>();
        float hizMax, devMax, aHiz, aDevir, aYakit = 1f;
        // animasyon
        int vites = 0; float hareket = 9f; Vector2 kolAci, kolBas, kolHedef; int kolYon;
        float elK, hbK, hbAci, gazK, frenK, debK;
        /// <summary>Konsol eli: 0 direksiyonda, 1 kolda. Yer / donus araba uzayinda.</summary>
        public float ElAgirlik; public Vector3 ElYer; public Quaternion ElDonus = Quaternion.identity; public int KonsolEl = 1;
        public float Gaz { get { return gazK; } }
        public float Fren { get { return frenK; } }
        public float Debriyaj { get { return debK; } }
        public bool DebriyajVar { get { return k.vitTip != 1; } }
        public Vector3 PedalYer(int i) { return i == 0 ? Uc(pDeb) : i == 1 ? Uc(pFren) : Uc(pGaz); }
        Vector3 Uc(Transform t) { return t == null ? k.pedal + new Vector3(-0.17f, -0.02f, -0.03f) : t.localPosition + t.localRotation * new Vector3(0f, -PED, -0.012f); }
        const float PED = 0.13f;
        public string Durum { get { return "stil=" + k.stil + " vitTip=" + k.vitTip + " kol=" + (vitesT != null) + " hbTip=" + k.hbTip + " fren=" + (frenT != null) + " vites=" + vites + " hizIbre=" + aHiz.ToString("0") + " devIbre=" + aDevir.ToString("0") + " el=" + ElAgirlik.ToString("0.0"); } }

        // ---------------------------------------------------------------- kurulum
        public static Kokpit Kur(Vehicle v, IcGoz.Kayit dir, Transform simit)
        {
            Kayit k = Bul(v.VisualModel);
            if (k == null || dir == null) return null;
            GameObject o = new GameObject("kokpit") { layer = City.LayerCar };
            o.transform.SetParent(v.transform, false);
            Kokpit c = o.AddComponent<Kokpit>();
            c.v = v; c.k = k; c.dir = dir;
            c.KonsolEl = k.vitUst.x >= dir.goz.x ? 1 : 0;
            c.vites = v.Vites; c.kolAci = c.kolHedef = c.Yuva(c.vites);
            c.Gosterge(); c.VitesKur(simit); c.FrenKur(); c.PedalKur();
            foreach (Transform t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = City.LayerCar;
            return c;
        }

        void OnDestroy()
        {
            if (vitesF != null && vitesEski != null && vitesF.sharedMesh == vitesM) vitesF.sharedMesh = vitesEski;      // modelin paylasilan agi geri
            if (kulSol != null) Destroy(kulSol.gameObject);
            if (kulSag != null) Destroy(kulSag.gameObject);
            foreach (Object o in cop) if (o != null) Destroy(o);
        }

        Transform Nesne(string ad, Transform ata, Mesh m, Material mt)
        {
            GameObject o = new GameObject(ad) { layer = City.LayerCar };
            o.transform.SetParent(ata, false);
            if (m != null)
            {
                o.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mt;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            return o.transform;
        }

        static Transform Kutu(Transform ata, Vector3 p, Vector3 s, Material m)
        {
            GameObject o = Prims.Part(PrimitiveType.Cube, ata, p, s, m);
            Collider c = o.GetComponent<Collider>(); if (c != null) Destroy(c);
            MeshRenderer r = o.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return o.transform;
        }

        class Yuzey
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
            public void Dort(float x, float y, float w, float h, Rect uv, Color c, float z = 0f)
            {
                int i = V.Count;
                V.Add(new Vector3(x - w / 2, y - h / 2, z)); V.Add(new Vector3(x - w / 2, y + h / 2, z)); V.Add(new Vector3(x + w / 2, y + h / 2, z)); V.Add(new Vector3(x + w / 2, y - h / 2, z));
                U.Add(new Vector2(uv.xMin, uv.yMin)); U.Add(new Vector2(uv.xMin, uv.yMax)); U.Add(new Vector2(uv.xMax, uv.yMax)); U.Add(new Vector2(uv.xMax, uv.yMin));
                for (int j = 0; j < 4; j++) C.Add(c);
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
            }
            public void Yaz(Mesh m) { m.Clear(); m.SetVertices(V); m.SetUVs(0, U); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds(); }
        }
        /// <summary>Atlas hucresi (4x4, sol ustten).</summary>
        static Rect Hucre(int i) { return new Rect(i % 4 * 0.25f + 0.001f, 1f - (i / 4 + 1) * 0.25f + 0.001f, 0.248f, 0.248f); }
        static Rect Rakam(int i) { return new Rect(i * 85f / 1024f, 1f - 968f / 1024f, 84f / 1024f, 144f / 1024f); }

        Transform Ibre(Transform ata, float x, float y, float R, Color c)
        {
            Yuzey s = new Yuzey();
            int n = 20; float g = R * 0.055f;
            s.V.Add(new Vector3(-g, -R * 0.2f, 0)); s.V.Add(new Vector3(-g * 0.3f, R * 0.8f, 0)); s.V.Add(new Vector3(g * 0.3f, R * 0.8f, 0)); s.V.Add(new Vector3(g, -R * 0.2f, 0));
            s.T.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            for (int i = 0; i < 4; i++) { s.U.Add(Vector2.zero); s.C.Add(c); }
            int m = s.V.Count; Color gb = new Color(0.07f, 0.07f, 0.08f);
            s.V.Add(new Vector3(0, 0, -0.0006f)); s.U.Add(Vector2.zero); s.C.Add(new Color(0.25f, 0.25f, 0.27f));
            for (int i = 0; i <= n; i++) { float a = -i * Mathf.PI * 2f / n; s.V.Add(new Vector3(Mathf.Cos(a) * R * 0.13f, Mathf.Sin(a) * R * 0.13f, -0.0006f)); s.U.Add(Vector2.zero); s.C.Add(gb); if (i > 0) { s.T.Add(m); s.T.Add(m + i); s.T.Add(m + i + 1); } }
            Mesh me = new Mesh { name = "ibre" }; s.Yaz(me); cop.Add(me);
            Transform t = Nesne("ibre", ata, me, ibre); t.localPosition = new Vector3(x, y, -0.0022f);
            return t;
        }

        void Gosterge()
        {
            float w = k.gosW;
            Transform p = Nesne("gosterge", transform, null, null);
            p.localPosition = k.gos; p.localRotation = Quaternion.LookRotation(-k.gosN, Vector3.up);
            Material koyu = Mats.Color(new Color(0.03f, 0.03f, 0.035f), 0f, 0.3f);
            Kutu(p, new Vector3(0f, 0f, 0.0135f), new Vector3(w, w * 0.45f, 0.025f), koyu);
            Transform sap = Kutu(p, new Vector3(0f, w * 0.235f, -0.008f), new Vector3(w * 1.02f, 0.008f, 0.05f), koyu);      // ust siperlik
            sap.localRotation = Quaternion.Euler(-6f, 0f, 0f);
            Shader sh = Shader.Find("Sprites/Default");
            yuz = new Material(sh) { mainTexture = Resources.Load<Texture2D>("Tex/gosterge_" + k.stil), renderQueue = 3001 };
            ibre = new Material(sh) { renderQueue = 3003 };
            cop.Add(yuz); cop.Add(ibre);
            // arabanin son hizina ve motorun kirmizi cizgisine uyan kadran
            float km = v.def.maxSpeed * 3.6f * 1.02f, kir = Mathf.Max(1000f, v.DevirMax);
            float[] hz = { 200f, 260f, 320f, 400f }, dz = { 3000f, 7000f, 8000f, 9000f, 10000f }, dk = { 2600f, 6300f, 7100f, 8300f, 99999f };
            int ih = 0; while (ih < 3 && km > hz[ih]) ih++;
            int id = 0; while (id < 4 && kir > dk[id]) id++;
            hizMax = hz[ih]; devMax = dz[id];
            Yuzey s = new Yuzey();
            float R = w * 0.205f, rx = w * 0.275f;
            s.Dort(-rx, 0f, R * 2f, R * 2f, Hucre(ih), Color.white);
            s.Dort(rx, 0f, R * 2f, R * 2f, Hucre(4 + id), Color.white);
            s.Dort(0f, -w * 0.115f, w * 0.19f, w * 0.19f, Hucre(9), Color.white);
            Mesh m = new Mesh { name = "kadran" }; s.Yaz(m); cop.Add(m);
            Nesne("kadran", p, m, yuz).localPosition = new Vector3(0, 0, -0.001f);
            Color ic = k.stil == 0 ? new Color(0.62f, 0.1f, 0.06f) : k.stil == 1 ? new Color(1f, 0.16f, 0.08f) : new Color(0.35f, 0.9f, 1f);
            ibHiz = Ibre(p, -rx, 0f, R, ic); ibDevir = Ibre(p, rx, 0f, R, ic); ibYakit = Ibre(p, 0f, -w * 0.115f, w * 0.095f, ic);
            isikP = Isik(p, 10, -w * 0.05f, w * 0.05f); isikM = Isik(p, 11, w * 0.05f, w * 0.05f);
            yaziM = new Mesh { name = "gosterge_yazi" }; cop.Add(yaziM);
            Transform yt = Nesne("yazi", p, yaziM, yuz); yt.localPosition = new Vector3(0, 0, -0.0015f);
        }

        GameObject Isik(Transform p, int h, float x, float y)
        {
            Yuzey s = new Yuzey(); s.Dort(0, 0, k.gosW * 0.065f, k.gosW * 0.065f, Hucre(h), Color.white);
            Mesh m = new Mesh { name = "isik" }; s.Yaz(m); cop.Add(m);
            Transform t = Nesne("isik", p, m, yuz); t.localPosition = new Vector3(x, y, -0.0012f); t.gameObject.SetActive(false);
            return t.gameObject;
        }

        void Yazi(int vit, int kmh)
        {
            if (vit == yaziVites && kmh == yaziHiz) return;
            yaziVites = vit; yaziHiz = kmh;
            Yuzey s = new Yuzey(); float w = k.gosW;
            Color c = k.stil == 2 ? new Color(0.8f, 0.95f, 1f) : new Color(0.95f, 0.93f, 0.88f);
            int g = vit < 0 ? 10 : vit == 0 ? 11 : Mathf.Min(9, vit);
            s.Dort(0f, w * 0.14f, w * 0.062f, w * 0.106f, Rakam(g), vit < 0 ? new Color(1f, 0.5f, 0.3f) : c);
            if (k.stil == 2)
            {
                // dijital hiz: sol kadranin ortasinda
                string t = kmh.ToString(); float gw = w * 0.047f;
                for (int i = 0; i < t.Length; i++) s.Dort(-w * 0.275f + (i - (t.Length - 1) * 0.5f) * gw, -w * 0.005f, gw, gw * 1.71f, Rakam(t[i] - '0'), c, -0.0016f);
            }
            s.Yaz(yaziM);
        }

        // ---------------------------------------------------------------- vites kolu
        static Mesh KolAgi(float L)
        {
            // korukle + cubuk + topuz; y yukari, taban 0
            List<Vector3> V = new List<Vector3>(); List<Vector3> N = new List<Vector3>(); List<int> T = new List<int>();
            float[] y = { 0f, 0.004f, 0.012f, 0.02f, 0.03f, 0.038f, 0.05f, 0.055f, L - 0.045f, L - 0.04f, L - 0.03f, L - 0.012f, L, L + 0.006f };
            float[] r = { 0.05f, 0.05f, 0.043f, 0.039f, 0.031f, 0.027f, 0.014f, 0.0065f, 0.0065f, 0.012f, 0.021f, 0.0235f, 0.016f, 0.001f };
            const int K = 14;
            for (int i = 0; i < y.Length; i++)
                for (int j = 0; j <= K; j++)
                {
                    float a = j * Mathf.PI * 2f / K;
                    V.Add(new Vector3(Mathf.Cos(a) * r[i], y[i], Mathf.Sin(a) * r[i]));
                    int p0 = Mathf.Max(0, i - 1), p1 = Mathf.Min(y.Length - 1, i + 1);
                    float dy = y[p1] - y[p0], dr = r[p1] - r[p0];
                    N.Add(new Vector3(Mathf.Cos(a) * dy, -dr, Mathf.Sin(a) * dy).normalized);
                }
            for (int i = 0; i + 1 < y.Length; i++)
                for (int j = 0; j < K; j++) { int a = i * (K + 1) + j, c = a + K + 1; T.Add(a); T.Add(c); T.Add(a + 1); T.Add(a + 1); T.Add(c); T.Add(c + 1); }
            Mesh m = new Mesh { name = "vites_kolu" }; m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0); m.RecalculateBounds();
            return m;
        }

        void VitesKur(Transform simit)
        {
            if (k.vitTip == 1) { Kulakciklar(simit); return; }
            vitesT = k.vitTip == 0 ? v.transform.Find("vites") : null;
            if (vitesT != null)
            {
                vitesF = vitesT.GetComponent<MeshFilter>();
                Mesh s = vitesF != null ? vitesF.sharedMesh : null;
                if (s != null && s.isReadable) { vitesEski = s; vitesM = Instantiate(s); vitesM.name = s.name; vitesF.sharedMesh = vitesM; }
            }
            else
            {
                float L = Mathf.Max(0.09f, Vector3.Distance(k.vitUst, k.vitAlt));
                vitesM = KolAgi(L);
                vitesT = Nesne("vites_kolu", transform, vitesM, Mats.Color(new Color(0.05f, 0.05f, 0.055f), 0.15f, 0.45f));
            }
            if (vitesM != null) { cop.Add(vitesM); vitesM.MarkDynamic(); vitesV = vitesM.vertices; vitesH = Mathf.Max(0.03f, k.vitUst.y - k.vitAlt.y); }
            KolCiz();
        }

        /// <summary>Simidin arkasindaki kulakciklar (sag: yukari, sol: asagi). Simitle doner.</summary>
        void Kulakciklar(Transform simit)
        {
            if (simit == null) return;
            Vector3 n = dir.eksen, sag = (Vector3.right - n * n.x).normalized, yuk = Vector3.Cross(sag, n).normalized; if (yuk.y < 0f) yuk = -yuk;
            Material m = Mats.Color(new Color(0.16f, 0.16f, 0.18f), 0.6f, 0.6f);
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? -1f : 1f;
                Transform t = Nesne(i == 0 ? "kulak_sol" : "kulak_sag", simit, null, null);
                t.localPosition = sag * (y * dir.r * 0.34f) - n * 0.034f + yuk * 0.012f;
                t.localRotation = Quaternion.LookRotation(-n, yuk);
                Transform b = Kutu(t, new Vector3(y * dir.r * 0.24f, 0.012f, 0f), new Vector3(dir.r * 0.42f, 0.062f, 0.005f), m);
                b.localRotation = Quaternion.Euler(0f, 0f, y * 8f);
                foreach (Transform q in t.GetComponentsInChildren<Transform>()) q.gameObject.layer = City.LayerCar;
                if (i == 0) kulSol = t; else kulSag = t;
            }
        }

        /// <summary>H duzeni: tekler ileri, ciftler geri; her iki viteste bir sutun saga.</summary>
        Vector2 Yuva(int g)
        {
            if (g == 0) return Vector2.zero;
            int n = Mathf.Max(5, v.VitesSayisi), sut = (n + 1) / 2;
            float ara = sut <= 3 ? 8f : 6f, x = g < 0 ? sut * 0.5f * ara + 4f : ((g - 1) / 2 - (sut - 1) * 0.5f) * ara;
            return new Vector2(g < 0 || g % 2 == 0 ? -10f : 10f, x);       // x: ileri egim, y: saga egim (derece)
        }

        Quaternion KolDonus(Vector2 a) { return Quaternion.Euler(a.x, 0f, -a.y); }

        Vector2 cizili = new Vector2(99, 99); Vector3[] gecici;
        void KolCiz()
        {
            if (vitesT == null || (cizili - kolAci).sqrMagnitude < 0.01f) return;
            cizili = kolAci;
            if (vitesV == null) return;
            if (gecici == null) gecici = new Vector3[vitesV.Length];
            // taban plakasi yerinde kalir, koruk esner, cubuk ve topuz oldugu gibi yatar
            Quaternion tam = KolDonus(kolAci);
            for (int i = 0; i < vitesV.Length; i++)
            {
                float t = Mathf.Clamp01((vitesV[i].y / vitesH - 0.08f) / 0.4f);
                gecici[i] = t <= 0f ? vitesV[i] : Vector3.LerpUnclamped(vitesV[i], tam * vitesV[i], t * t * (3f - 2f * t));
            }
            vitesM.vertices = gecici;
        }

        // ---------------------------------------------------------------- el freni + pedallar
        void FrenKur()
        {
            frenT = k.hbTip == 0 ? v.transform.Find("elfren") : null;
            if (frenT != null) return;
            Material s = Mats.Color(new Color(0.045f, 0.045f, 0.05f), 0.05f, 0.35f), g = Mats.Color(new Color(0.55f, 0.55f, 0.58f), 0.8f, 0.7f);
            Vector3 d = k.hbUst - k.hbAlt; float L = Mathf.Max(0.16f, d.magnitude);
            Transform yuva = Kutu(transform, k.hbAlt + new Vector3(0f, -0.008f, 0.02f), new Vector3(0.05f, 0.03f, 0.13f), s); yuva.name = "fren_yuva";
            frenT = Nesne("el_freni", transform, null, null);
            frenT.localPosition = k.hbAlt;
            Transform ic = Nesne("kol", frenT, null, null); ic.localRotation = Quaternion.LookRotation(d, Vector3.up);
            Kutu(ic, new Vector3(0, 0, L * 0.35f), new Vector3(0.018f, 0.022f, L * 0.7f), s);
            Kapsul(ic, new Vector3(0, 0, L * 0.72f), 0.031f, L * 0.56f, s);
            Kapsul(ic, new Vector3(0, 0, L * 1.02f), 0.013f, 0.03f, g);
            foreach (Transform q in ic.GetComponentsInChildren<Transform>()) q.gameObject.layer = City.LayerCar;
        }

        static void Kapsul(Transform ata, Vector3 p, float cap, float boy, Material m)
        {
            GameObject o = Prims.Part(PrimitiveType.Capsule, ata, p, new Vector3(cap, boy * 0.5f, cap), m);
            o.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Collider c = o.GetComponent<Collider>(); if (c != null) Destroy(c);
            o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void PedalKur()
        {
            Material kol = Mats.Color(new Color(0.08f, 0.08f, 0.09f), 0.3f, 0.4f), ust = Mats.Color(new Color(0.42f, 0.43f, 0.46f), 0.7f, 0.55f);
            pGaz = Pedal(0.115f, 0.042f, 0.105f, kol, ust); pFren = Pedal(0.005f, 0.075f, 0.06f, kol, ust);
            if (k.vitTip != 1) pDeb = Pedal(-0.11f, 0.062f, 0.06f, kol, ust);
        }

        Transform Pedal(float dx, float w, float h, Material kol, Material ust)
        {
            Transform t = Nesne("pedal", transform, null, null);
            t.localPosition = k.pedal + new Vector3(dx, PED, 0.02f);          // mentese yukarida
            Kutu(t, new Vector3(0f, -PED * 0.45f, 0.006f), new Vector3(0.014f, PED * 0.95f, 0.01f), kol);
            Transform p = Kutu(t, new Vector3(0f, -PED, -0.006f), new Vector3(w, h, 0.01f), ust);
            p.localRotation = Quaternion.Euler(28f, 0f, 0f);
            for (int i = -1; i <= 1; i++) { Transform c = Kutu(t, new Vector3(0f, -PED, -0.006f) + p.localRotation * new Vector3(0f, i * h * 0.28f, -0.007f), new Vector3(w * 0.86f, h * 0.1f, 0.006f), kol); c.localRotation = p.localRotation; }
            return t;
        }

        // ---------------------------------------------------------------- her kare
        static float Yumusak(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public void Tik(float dt, Transform govde)
        {
            Vector3 gp = govde != null ? govde.localPosition : Vector3.zero; Quaternion gq = govde != null ? govde.localRotation : Quaternion.identity;
            transform.localPosition = gp; transform.localRotation = gq;
            bool calisiyor = v.engineOn && v.health > 0f;

            // ---- ibreler
            float kmh = v.Speed * 3.6f, dev = calisiyor ? v.DevirDk : 0f;
            aHiz = Mathf.Lerp(aHiz, Mathf.Min(kmh, hizMax * 1.02f), 1f - Mathf.Exp(-dt * 9f));
            aDevir = Mathf.Lerp(aDevir, Mathf.Min(dev, devMax * 1.02f), 1f - Mathf.Exp(-dt * 16f));
            float yak = YeniMekanik.I != null ? YeniMekanik.I.fuel : 1f;
            aYakit = Mathf.MoveTowards(aYakit, yak, dt * 0.6f);
            ibHiz.localRotation = Quaternion.Euler(0f, 0f, 135f - 270f * aHiz / hizMax);
            ibDevir.localRotation = Quaternion.Euler(0f, 0f, 135f - 270f * aDevir / devMax);
            ibYakit.localRotation = Quaternion.Euler(0f, 0f, 90f - 180f * Mathf.Clamp01(aYakit));
            float par = Gece.IsNight ? 0.72f : 1f;
            yuz.color = ibre.color = new Color(par, par, par, 1f);
            if (isikP.activeSelf != v.handbrake > 0.5f) isikP.SetActive(v.handbrake > 0.5f);
            bool ariza = v.health < 350f; if (isikM.activeSelf != ariza) isikM.SetActive(ariza);

            // ---- vites
            int g = v.Vites;
            if (g != vites && hareket > 0.26f)
            {
                kolYon = g > vites ? 1 : -1;
                vites = g; kolBas = kolAci; kolHedef = Yuva(g); hareket = 0f;
            }
            Yazi(vites, Mathf.RoundToInt(kmh));
            hareket += dt;
            // 0-0.12 el kola gider, 0.10-0.26 kol bostan gecip yerine oturur, sonra el doner
            float h = Mathf.Clamp01((hareket - 0.1f) / 0.17f);
            if (vitesT != null)
            {
                Vector2 orta = new Vector2(0f, (kolBas.y + kolHedef.y) * 0.5f);
                kolAci = h < 0.5f ? Vector2.Lerp(kolBas, orta, Yumusak(h * 2f)) : Vector2.Lerp(orta, kolHedef, Yumusak(h * 2f - 1f));
                KolCiz();
                if (k.vitTip == 0) { vitesT.localPosition = gp + gq * k.vitAlt; vitesT.localRotation = gq; }
                else vitesT.localPosition = k.vitAlt;
            }
            if (kulSol != null)
            {
                float c = Mathf.Sin(Mathf.Clamp01(hareket / 0.24f) * Mathf.PI) * 13f;
                Kulak(kulSag, kolYon > 0 ? c : 0f); Kulak(kulSol, kolYon < 0 ? -c : 0f);
            }

            // ---- pedallar
            float ileri = v.ForwardSpeed, gaz = Mathf.Abs(v.throttle), fren = v.brake > 0.05f ? v.brake : 0f;
            gazK = Mathf.MoveTowards(gazK, calisiyor && hareket > 0.2f ? gaz : gaz * 0.25f, dt * 7f);
            frenK = Mathf.MoveTowards(frenK, fren, dt * 7f);
            debK = Mathf.MoveTowards(debK, hareket < 0.24f || (vites == 0 && calisiyor) ? 1f : 0f, dt * 9f);
            pGaz.localRotation = Quaternion.Euler(-15f * gazK, 0f, 0f);
            pFren.localRotation = Quaternion.Euler(-13f * frenK, 0f, 0f);
            if (pDeb != null) pDeb.localRotation = Quaternion.Euler(-17f * debK, 0f, 0f);

            // ---- el freni: kol cekilince kalkar
            bool cek = v.handbrake > 0.5f;
            hbK = Mathf.MoveTowards(hbK, cek ? 1f : 0f, dt * (cek ? 7f : 4.5f));
            hbAci = Mathf.MoveTowards(hbAci, cek && hbK > 0.55f ? 24f : 0f, dt * 170f);
            Quaternion hq = Quaternion.Euler(-hbAci, 0f, 0f);
            if (frenT != null)
            {
                if (k.hbTip == 0 && frenT.parent == v.transform) { frenT.localPosition = gp + gq * k.hbAlt; frenT.localRotation = gq * hq; }
                else frenT.localRotation = hq;
            }

            // ---- konsol eli
            float vk = k.vitTip == 1 ? 0f : hareket < 0.12f ? Yumusak(hareket / 0.11f) : hareket < 0.3f ? 1f : 1f - Yumusak((hareket - 0.3f) / 0.26f);
            elK = Mathf.Max(vk, Yumusak(hbK));
            if (elK > 0f)
            {
                float y = KonsolEl == 1 ? 1f : -1f;
                Quaternion kd = KolDonus(kolAci);
                Vector3 vy = k.vitAlt + kd * (k.vitUst - k.vitAlt) + new Vector3(0f, -0.006f, 0f);
                // topuzu arkadan / ustten kavrar
                Quaternion vr = kd * Quaternion.LookRotation(new Vector3(-y * 0.25f, -0.62f, 0.75f), new Vector3(-y * 0.15f, 0.75f, 0.62f));
                Vector3 hd = (hq * (k.hbUst - k.hbAlt)).normalized;
                Vector3 hy = k.hbAlt + hq * (k.hbUst - k.hbAlt) - hd * 0.03f;
                Quaternion hr = Quaternion.LookRotation(Vector3.Cross(Vector3.right, hd).y < 0f ? Vector3.Cross(Vector3.right, hd) : -Vector3.Cross(Vector3.right, hd), hd);
                float t = hbK > 0f ? (vk > 0f ? Yumusak(hbK) : 1f) : 0f;
                ElYer = gp + gq * Vector3.Lerp(vy, hy, t); ElDonus = gq * Quaternion.Slerp(vr, hr, t);
            }
            ElAgirlik = elK;
        }

        void Kulak(Transform t, float a)
        {
            Vector3 n = dir.eksen, sag = (Vector3.right - n * n.x).normalized, yuk = Vector3.Cross(sag, n).normalized; if (yuk.y < 0f) yuk = -yuk;
            t.localRotation = Quaternion.LookRotation(-n, yuk) * Quaternion.Euler(0f, a, 0f);
        }

        /// <summary>Ic kameradan cikinca modelin kendi kollari dinlenme yerine doner.</summary>
        public void Birak(Transform govde)
        {
            kolAci = kolHedef; hareket = 9f; KolCiz(); hbK = hbAci = 0f; ElAgirlik = 0f;
            if (k.vitTip == 0 && vitesT != null) { vitesT.localPosition = k.vitAlt; vitesT.localRotation = Quaternion.identity; }
            if (k.hbTip == 0 && frenT != null && frenT.parent == v.transform) { frenT.localPosition = k.hbAlt; frenT.localRotation = Quaternion.identity; }
        }
    }
}
