using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Ceyo golgelendiricilerinin ortak ayarlari (gunes, gece, islaklik, pozlama) ve gece araba farlarinin haleleri.
    /// Hepsi tek cizim cagrisi: yuzlerce isik nesnesi yok.
    /// </summary>
    public class Goruntu : MonoBehaviour
    {
        public static Goruntu I;
        static readonly int idTon = Shader.PropertyToID("_CeyoTon"), idPoz = Shader.PropertyToID("_CeyoPoz"), idGece = Shader.PropertyToID("_CeyoGece"),
            idIslak = Shader.PropertyToID("_CeyoIslak"), idGunduz = Shader.PropertyToID("_CeyoGunduz"), idYon = Shader.PropertyToID("_CeyoGunYon"),
            idRenk = Shader.PropertyToID("_CeyoGunRenk"), idGurultu = Shader.PropertyToID("_CeyoGurultu"), idGuc = Shader.PropertyToID("_Guc"),
            idUst = Shader.PropertyToID("_Ust"), idBulut = Shader.PropertyToID("_Bulut");

        /// <summary>Sahne kurulurken bir kez: doku ve makul baslangic degerleri (ilk kare siyah olmasin).</summary>
        public static void Hazirla()
        {
            Texture2D t = Resources.Load<Texture2D>("Tex/gurultu");
            if (t != null) Shader.SetGlobalTexture(idGurultu, t);
            Shader.SetGlobalFloat(idTon, 1f);
            Shader.SetGlobalFloat(idPoz, 1.25f);
            Shader.SetGlobalFloat(idGece, 0f);
            Shader.SetGlobalFloat(idIslak, 0f);
            Shader.SetGlobalFloat(idGunduz, 1f);
            Shader.SetGlobalVector(idYon, new Vector4(0.4f, 0.74f, -0.5f, 0f));
            Shader.SetGlobalColor(idRenk, new Color(1f, 0.93f, 0.82f));
        }

        /// <summary>ULTRA'da ton eslemeyi post-process yapar, digerlerinde golgelendiricinin kendisi.</summary>
        public static void TonAyari(bool postProcess) { Shader.SetGlobalFloat(idTon, postProcess ? 0f : 1f); }
        public static void Islak(float w) { Shader.SetGlobalFloat(idIslak, w); }

        /// <summary>Gece.cs her kare cagirir.</summary>
        public static void Gun(Light sun, float day, float dusk, float bulut, bool gunesVar)
        {
            Vector3 y = -sun.transform.forward;
            Shader.SetGlobalVector(idYon, new Vector4(y.x, y.y, y.z, 0f));
            Color r = sun.color * (gunesVar ? Mathf.Lerp(0.9f, 1.25f, dusk) * Mathf.Lerp(1f, 0.25f, bulut) * Mathf.Clamp01(day * 1.3f) : 0.10f);
            r.a = 1f;
            Shader.SetGlobalColor(idRenk, r);
            Shader.SetGlobalFloat(idGece, 1f - Mathf.Clamp01(day * 1.6f));
            Shader.SetGlobalFloat(idGunduz, Mathf.Lerp(0.12f, 1f, day));
            Shader.SetGlobalFloat(idPoz, Mathf.Lerp(1.95f, 1.25f, day));
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty(idUst))
            {
                Color ust = Color.Lerp(new Color(0.03f, 0.045f, 0.11f), Color.Lerp(new Color(0.17f, 0.38f, 0.76f), new Color(0.24f, 0.31f, 0.56f), dusk), day);
                ust = Color.Lerp(ust, new Color(0.46f, 0.5f, 0.56f) * Mathf.Max(0.18f, day), bulut * 0.75f);
                sky.SetColor(idUst, ust);
                sky.SetFloat(idBulut, Mathf.Lerp(0.42f, 1f, bulut));
            }
        }

        // ---------------------------------------------------------------- gece: araba far / stop haleleri
        const int Max = 160;
        Mesh mesh;
        MeshRenderer mr;
        Material mat;
        int[] tri;
        readonly List<Vector3> V = new List<Vector3>(Max * 4);
        readonly List<Vector2> E = new List<Vector2>(Max * 4), U = new List<Vector2>(Max * 4);
        readonly List<Color> C = new List<Color>(Max * 4);

        void Awake() { I = this; }

        public static Material IsikMalzemesi()
        {
            Material m = Resources.Load<Material>("Mat/Isik");
            return m != null ? new Material(m) : null;
        }

        /// <summary>Bir isik dortgeni ekler. boy > 0: kameraya donuk hale; boy = 0: yere yatik (koseler verilir).</summary>
        public static void Hale(List<Vector3> v, List<Vector2> u, List<Vector2> e, List<Color> c, Vector3 p, float boy, float guc, Color renk)
        {
            for (int k = 0; k < 4; k++)
            {
                v.Add(p);
                u.Add(new Vector2(k == 1 || k == 2 ? 1f : 0f, k >= 2 ? 1f : 0f));
                e.Add(new Vector2(boy, guc));
                c.Add(renk);
            }
        }

        public static int[] Ucgenler(int dortgen)
        {
            int[] t = new int[dortgen * 6];
            for (int i = 0; i < dortgen; i++)
            {
                int a = i * 4, b = i * 6;
                t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            return t;
        }

        void Kur()
        {
            mat = IsikMalzemesi();
            if (mat == null) { enabled = false; return; }
            mat.SetFloat(idGuc, 1f);
            GameObject g = new GameObject("far_haleleri");
            g.transform.SetParent(transform, false);
            mesh = new Mesh();
            mesh.name = "far_haleleri";
            mesh.MarkDynamic();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = false;
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.cam == null) return;
            if (mesh == null) { Kur(); if (mesh == null) return; }
            float on = Mathf.Clamp01((0.6f - Gece.Day) * 3f);
            if (on < 0.02f || Ayarlar.alwaysDay) { if (mr.enabled) mr.enabled = false; return; }
            V.Clear(); U.Clear(); E.Clear(); C.Clear();
            transform.position = Vector3.zero;
            Vector3 cp = g.cam.transform.position, cf = g.cam.transform.forward;
            int n = 0;
            for (int i = 0; i < Vehicle.All.Count && n < Max - 3; i++)
            {
                Vehicle v = Vehicle.All[i];
                if (v == null || v.exploded || !v.gameObject.activeInHierarchy) continue;
                if (v.isParked || !v.engineOn) continue;
                Transform t = v.transform;
                Vector3 d = t.position - cp;
                float m = d.magnitude;
                if (m > 170f || m < 0.5f || Vector3.Dot(d, cf) < -4f) continue;
                float yuz = -Vector3.Dot(d / m, t.forward);
                bool ben = v == g.car;
                float hx = Mathf.Max(0.5f, v.width * 0.36f), hz = v.length * 0.5f;
                if (yuz > 0.08f)
                {
                    float k = on * yuz * 0.85f;
                    for (int s = -1; s <= 1; s += 2) { Hale(V, U, E, C, t.TransformPoint(new Vector3(s * hx, 0.66f, hz + 0.1f)), 0.75f, k, new Color(1f, 0.93f, 0.8f)); n++; }
                }
                else if (yuz < -0.08f)
                {
                    float k = on * -yuz * (v.brake > 0.1f ? 0.95f : 0.34f) * (ben ? 0.7f : 1f);
                    for (int s = -1; s <= 1; s += 2) { Hale(V, U, E, C, t.TransformPoint(new Vector3(s * hx, 0.78f, -hz - 0.08f)), v.brake > 0.1f ? 0.5f : 0.36f, k, new Color(1f, 0.05f, 0.04f)); n++; }
                }
            }
            mr.enabled = n > 0;
            if (n == 0) return;
            mesh.Clear();
            mesh.SetVertices(V);
            mesh.SetUVs(0, U);
            mesh.SetUVs(1, E);
            mesh.SetColors(C);
            if (tri == null) tri = Ucgenler(Max);
            mesh.SetIndices(tri, 0, n * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(cp, Vector3.one * 600f);
        }
    }
}
