using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Ic kamerada direksiyonu tutan iki el + kollar. Direksiyonla doner, kol dirsekten gelir. Renkler karakterden.</summary>
    public class Eller : MonoBehaviour
    {
        static Mesh elMesh, kolMesh;
        readonly Transform[] el = new Transform[2], kol = new Transform[2], bilek = new Transform[2];
        Material ten, kumas;
        float renkT;

        // ---------------------------------------------------------------- ag uretimi
        class Ag
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<int> T = new List<int>();
            const int K = 10;
            /// <summary>Nokta zinciri boyunca yuvarlak uclu boru.</summary>
            public void Boru(Vector3[] p, float[] r, float yassi = 1f, Vector3 yassiEks = default(Vector3))
            {
                List<Vector3> P = new List<Vector3>(); List<float> R = new List<float>();
                Vector3 b = (p[0] - p[1]).normalized, s = (p[p.Length - 1] - p[p.Length - 2]).normalized;
                for (int i = 0; i < 4; i++) { float a = (1f - i / 4f) * Mathf.PI * 0.5f; P.Add(p[0] + b * r[0] * Mathf.Sin(a)); R.Add(Mathf.Max(0.0004f, r[0] * Mathf.Cos(a))); }
                for (int i = 0; i < p.Length; i++) { P.Add(p[i]); R.Add(r[i]); }
                int n = p.Length - 1;
                for (int i = 1; i <= 4; i++) { float a = i / 4f * Mathf.PI * 0.5f; P.Add(p[n] + s * r[n] * Mathf.Sin(a)); R.Add(Mathf.Max(0.0004f, r[n] * Mathf.Cos(a))); }
                Vector3 u = Vector3.zero; int ilk = V.Count;
                for (int i = 0; i < P.Count; i++)
                {
                    Vector3 t = (P[Mathf.Min(i + 1, P.Count - 1)] - P[Mathf.Max(i - 1, 0)]).normalized;
                    if (i == 0) { u = Vector3.Cross(t, Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right).normalized; }
                    else u = (u - t * Vector3.Dot(u, t)).normalized;
                    Vector3 w = Vector3.Cross(t, u);
                    for (int j = 0; j <= K; j++)
                    {
                        float a = j / (float)K * Mathf.PI * 2f;
                        Vector3 d = u * Mathf.Cos(a) + w * Mathf.Sin(a), nn = d;
                        if (yassi != 1f) { float h = Vector3.Dot(d, yassiEks); d += yassiEks * h * (yassi - 1f); nn = (nn + yassiEks * h * (1f / yassi - 1f)).normalized; }
                        V.Add(P[i] + d * R[i]); N.Add(nn);
                    }
                }
                for (int i = 0; i + 1 < P.Count; i++)
                    for (int j = 0; j < K; j++)
                    {
                        int a = ilk + i * (K + 1) + j, c = a + K + 1;
                        // on yuz disari baksin
                        Vector3 yn = Vector3.Cross(V[c] - V[a], V[a + 1] - V[a]);
                        if (Vector3.Dot(yn, N[a] + N[c]) >= 0f) { T.Add(a); T.Add(c); T.Add(a + 1); T.Add(a + 1); T.Add(c); T.Add(c + 1); }
                        else { T.Add(a); T.Add(a + 1); T.Add(c); T.Add(a + 1); T.Add(c + 1); T.Add(c); }
                    }
            }
            public Mesh Yap(string ad) { Mesh m = new Mesh { name = ad }; m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0); m.RecalculateBounds(); return m; }
        }

        /// <summary>Sag el. Yerel eksen: x = simitten disari, y = simit boyunca yukari, z = surucuden uzaga. Merkez: simit borusunun ortasi.</summary>
        static Mesh ElYap()
        {
            Ag g = new Ag();
            const float ic = 0.0255f;      // parmak orta cizgisi: simit (~1.6 cm) + parmak kalinligi
            float[] boy = { 1f, 1.08f, 1.02f, 0.86f }, kal = { 0.0094f, 0.0098f, 0.0094f, 0.0082f };
            for (int f = 0; f < 4; f++)
            {
                float y = 0.031f - f * 0.0198f;
                List<Vector3> p = new List<Vector3>(); List<float> r = new List<float>();
                p.Add(new Vector3(ic + 0.013f, y * 0.94f, -0.021f)); r.Add(kal[f] * 1.12f);
                int s = 9; float son = -205f * boy[f];
                for (int i = 0; i <= s; i++)
                {
                    float a = Mathf.Lerp(8f, son, i / (float)s) * Mathf.Deg2Rad;      // disaridan, simidin arkasindan dolanip ice
                    p.Add(new Vector3(Mathf.Cos(a) * ic, y - 0.002f * i / s, -Mathf.Sin(a) * ic)); r.Add(kal[f] * Mathf.Lerp(1.06f, 0.84f, i / (float)s));
                }
                g.Boru(p.ToArray(), r.ToArray());
            }
            // avuc + el ustu (bilege dogru daralir)
            g.Boru(new[] { new Vector3(0.030f, 0.004f, -0.012f), new Vector3(0.040f, 0.000f, -0.036f), new Vector3(0.046f, -0.008f, -0.062f), new Vector3(0.048f, -0.016f, -0.086f) },
                   new[] { 0.036f, 0.040f, 0.035f, 0.026f }, 0.50f, new Vector3(0.93f, 0f, 0.36f));
            // bas parmak: on yuzde simidin ustune uzanir
            g.Boru(new[] { new Vector3(0.030f, 0.010f, -0.046f), new Vector3(0.016f, 0.030f, -0.036f), new Vector3(0.006f, 0.050f, -0.029f), new Vector3(0.001f, 0.068f, -0.0265f) },
                   new[] { 0.0155f, 0.0125f, 0.0108f, 0.0092f });
            return g.Yap("el");
        }

        static Mesh KolYap()
        {
            Ag g = new Ag();      // birim uzunluk, +z boyunca: bilek -> dirsek
            g.Boru(new[] { new Vector3(0, 0, 0f), new Vector3(0, 0, 0.1f), new Vector3(0, 0, 0.45f), new Vector3(0, 0, 0.8f), new Vector3(0, 0, 1f) }, new[] { 0.034f, 0.038f, 0.046f, 0.054f, 0.054f });
            return g.Yap("kol");
        }

        Transform Parca(string ad, Mesh m, Material mt)
        {
            GameObject o = new GameObject(ad) { layer = City.LayerCar };
            o.transform.SetParent(transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = mt; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return o.transform;
        }

        public static Eller Kur(Transform araba)
        {
            GameObject o = new GameObject("eller") { layer = City.LayerCar };
            o.transform.SetParent(araba, false);
            Eller e = o.AddComponent<Eller>();
            if (elMesh == null) { elMesh = ElYap(); kolMesh = KolYap(); }
            e.ten = new Material(Mats.Color(Karakter.TenRengi, 0f, 0.3f));
            e.kumas = new Material(Mats.Color(Karakter.KolRengi, 0f, 0.12f));
            for (int i = 0; i < 2; i++)
            {
                e.el[i] = e.Parca(i == 0 ? "sol_el" : "sag_el", elMesh, e.ten);
                e.bilek[i] = e.Parca("bilek", kolMesh, e.ten);
                e.kol[i] = e.Parca("kol", kolMesh, e.kumas);
            }
            return e;
        }

        /// <summary>Her karede: direksiyon merkezi / ekseni / yaricapi ve donus acisi (derece); goz = surucu gozu. Hepsi araba uzayinda.</summary>
        public void Yerles(Vector3 c, Vector3 eksen, float r, float aci, Vector3 goz)
        {
            renkT -= Time.deltaTime;
            if (renkT <= 0f) { renkT = 1f; ten.color = Karakter.TenRengi; kumas.color = Karakter.KolRengi; }
            Vector3 sag = (Vector3.right - eksen * Vector3.Dot(Vector3.right, eksen)).normalized;
            Vector3 yuk = Vector3.Cross(sag, eksen).normalized; if (yuk.y < 0f) yuk = -yuk;
            float a = Mathf.Clamp(aci, -78f, 78f);           // eller bir yere kadar doner, sonra simit elin icinden kayar
            float R = Mathf.Max(0.1f, r - 0.019f);
            for (int i = 0; i < 2; i++)
            {
                float yon = i == 0 ? -1f : 1f;
                float t = ((i == 0 ? 168f : 12f) - a) * Mathf.Deg2Rad;
                Vector3 dis = sag * Mathf.Cos(t) + yuk * Mathf.Sin(t);
                Vector3 boyunca = (yuk * Mathf.Cos(t) - sag * Mathf.Sin(t)) * yon;
                el[i].localPosition = c + dis * R;
                el[i].localRotation = Quaternion.LookRotation(-eksen, boyunca);
                // LookRotation'in x ekseni iceri bakiyorsa aynala
                Vector3 x = el[i].localRotation * Vector3.right;
                el[i].localScale = new Vector3(Vector3.Dot(x, dis) >= 0f ? 1f : -1f, 1f, 1f);
                Vector3 b = el[i].localPosition + el[i].localRotation * Vector3.Scale(new Vector3(0.048f, -0.016f, -0.084f), el[i].localScale);
                Vector3 dirsek = goz + new Vector3(yon * 0.27f, -0.50f, 0.02f);
                Vector3 d = dirsek - b; float L = d.magnitude; if (L < 0.01f) continue;
                Quaternion q = Quaternion.LookRotation(d / L, Vector3.up);
                bilek[i].localPosition = b - d / L * 0.01f; bilek[i].localRotation = q; bilek[i].localScale = new Vector3(0.74f, 0.74f, L * 0.4f);
                kol[i].localPosition = b + d / L * 0.055f; kol[i].localRotation = q; kol[i].localScale = new Vector3(1f, 1f, L - 0.055f);
            }
        }

        void OnDestroy() { if (ten != null) Destroy(ten); if (kumas != null) Destroy(kumas); }
    }
}
