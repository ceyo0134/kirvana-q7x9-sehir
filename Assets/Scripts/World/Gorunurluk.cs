using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kirvana
{
    /// <summary>
    /// Arkada kalani cizmeme: her karede kameradan bakinca binalarin ufuk cizgisi cikarilir, tamamen onun altinda kalan
    /// bina/agac ekran kartina hic gonderilmez. Kamera nereye bakiyorsa o kareye gore hesaplanir, gec belirme olmaz.
    /// </summary>
    public class Gorunurluk : MonoBehaviour
    {
        public static bool Kapali;
        public static int SonGizli, SonAday; public static double SonMs;
        struct Engel { public float x0, x1, z0, z1, h; }
        class Nesne { public Vector3 mn, mx; public Renderer[] r; public ShadowCastingMode[] m; public int hal; }

        static readonly List<Engel> engeller = new List<Engel>();
        Nesne[] nes;
        readonly Dictionary<Vehicle, Nesne> arac = new Dictionary<Vehicle, Nesne>();
        readonly List<Nesne> din = new List<Nesne>();
        const int ENARAC = 256;
        const int S = 1024;
        const float TAU = Mathf.PI * 2f;
        readonly float[] ufuk = new float[S], cs = new float[S + 1], sn = new float[S + 1];
        float[] eK, nK; int[] eI, nI;
        bool hepsiAcik = true;
        int sonKare = -9; Vector3 sonP; Quaternion sonR;

        public static void Temizle() { engeller.Clear(); }

        public static void EngelEkle(float x0, float z0, float x1, float z1, float h)
        {
            if (x1 - x0 > 2f && z1 - z0 > 2f && h > 2f) engeller.Add(new Engel { x0 = x0, x1 = x1, z0 = z0, z1 = z1, h = h });
        }

        public static void EngelEkle(GameObject g)
        {
            BinaKutu b = g.GetComponent<BinaKutu>();
            if (b == null || b.h <= 0f) return;
            Vector3 a = g.transform.TransformPoint(new Vector3(b.k.x - b.k.z, b.h, b.k.y - b.k.w)), c = g.transform.TransformPoint(new Vector3(b.k.x + b.k.z, b.h, b.k.y + b.k.w));
            EngelEkle(Mathf.Min(a.x, c.x), Mathf.Min(a.z, c.z), Mathf.Max(a.x, c.x), Mathf.Max(a.z, c.z), a.y);
        }

        /// <summary>Sehir kurulduktan sonra cagrilir.</summary>
        public static void Kur(GameObject sehir, params Transform[] kokler)
        {
            Gorunurluk g = sehir.GetComponent<Gorunurluk>();
            if (g == null) g = sehir.AddComponent<Gorunurluk>();
            List<Nesne> l = new List<Nesne>();
            HashSet<Renderer> alinan = new HashSet<Renderer>();
            foreach (Transform k in kokler)
            {
                if (k == null) continue;
                foreach (LODGroup lg in k.GetComponentsInChildren<LODGroup>()) Ekle(l, alinan, lg.GetComponentsInChildren<Renderer>());
                foreach (Renderer r in k.GetComponentsInChildren<Renderer>()) if (r.enabled && !alinan.Contains(r)) Ekle(l, alinan, new[] { r });
            }
            g.nes = l.ToArray();
            g.eK = new float[engeller.Count]; g.eI = new int[engeller.Count];
            g.nK = new float[l.Count + ENARAC]; g.nI = new int[l.Count + ENARAC];
            for (int i = 0; i <= S; i++) { float a = i * TAU / S; g.cs[i] = Mathf.Cos(a); g.sn[i] = Mathf.Sin(a); }
            Debug.Log("Gorunurluk: " + engeller.Count + " engel, " + l.Count + " nesne");
        }

        static void Ekle(List<Nesne> l, HashSet<Renderer> alinan, Renderer[] rs)
        {
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) { b.Encapsulate(r.bounds); alinan.Add(r); }
            if (Mathf.Max(b.size.x, b.size.z) > 170f) return;
            Nesne n = new Nesne { mn = b.min, mx = b.max, r = rs, m = new ShadowCastingMode[rs.Length] };
            for (int i = 0; i < rs.Length; i++) n.m[i] = rs[i].shadowCastingMode;
            l.Add(n);
        }

        void OnEnable() { Camera.onPreCull += Kare; }
        void OnDisable() { Camera.onPreCull -= Kare; HepsiniAc(); }

        void HepsiniAc()
        {
            if (hepsiAcik || nes == null) return;
            foreach (Nesne n in nes) Hal(n, 0);
            foreach (Nesne n in arac.Values) Hal(n, 0);
            hepsiAcik = true;
        }

        /// <summary>Modifiye parcalar degisebildigi icin arabanin cizicileri her gizlenmede yeniden toplanir.</summary>
        void AracCizici(Nesne n)
        {
            foreach (KeyValuePair<Vehicle, Nesne> kv in arac)
                if (kv.Value == n)
                {
                    n.r = kv.Key.GetComponentsInChildren<Renderer>(true); n.m = new ShadowCastingMode[n.r.Length];
                    for (int i = 0; i < n.r.Length; i++) n.m[i] = n.r[i].shadowCastingMode;
                    return;
                }
        }

        // 0 gorunur, 1 sadece golgesi dusuyor, 2 hic yok
        static void Hal(Nesne n, int h)
        {
            if (n.hal == h) return;
            n.hal = h;
            if (n.r == null) return;
            for (int i = 0; i < n.r.Length; i++)
            {
                Renderer r = n.r[i];
                if (r == null) continue;
                bool golgeli = n.m[i] != ShadowCastingMode.Off;
                r.forceRenderingOff = h == 2 || (h == 1 && !golgeli);
                if (golgeli && (h == 1 || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)) r.shadowCastingMode = h == 1 ? ShadowCastingMode.ShadowsOnly : n.m[i];
            }
        }

        static float Sar(float a) { if (a > Mathf.PI) a -= TAU; else if (a < -Mathf.PI) a += TAU; return a; }

        /// <summary>Ayak izinin kameradan aci araligi (orta acisina gore) ve uc koselerinin uzakligi.</summary>
        static void Aci(float x0, float z0, float x1, float z1, out float a0, out float a1, out float uzak)
        {
            float orta = Mathf.Atan2((z0 + z1) * 0.5f, (x0 + x1) * 0.5f), lo = 9f, hi = -9f, dl = 0f, dh = 0f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? x0 : x1, z = (i & 2) == 0 ? z0 : z1, d = Sar(Mathf.Atan2(z, x) - orta), u = x * x + z * z;
                if (d < lo) { lo = d; dl = u; }
                if (d > hi) { hi = d; dh = u; }
            }
            a0 = orta + lo; a1 = orta + hi; uzak = Mathf.Sqrt(Mathf.Max(dl, dh));
        }

        static float Yakin(float x0, float z0, float x1, float z1)
        {
            float x = x0 > 0f ? x0 : (x1 < 0f ? x1 : 0f), z = z0 > 0f ? z0 : (z1 < 0f ? z1 : 0f);
            return Mathf.Sqrt(x * x + z * z);
        }

        void Kare(Camera c)
        {
            if (nes == null || Game.I == null || c != Game.I.cam) return;
            Vector3 p = c.transform.position;
            if (Kapali || c.orthographic || p.y > 160f || Mathf.Abs(p.x) > 700f || Mathf.Abs(p.z) > 700f) { HepsiniAc(); return; }
            // kamera neredeyse yerindeyse bir onceki karenin sonucu gecerli (en cok 1 kare)
            Quaternion ro = c.transform.rotation;
            if (!hepsiAcik && !TourBot.Active && Time.frameCount == sonKare + 1 && (p - sonP).sqrMagnitude < 0.8f && Quaternion.Angle(ro, sonR) < 2f) return;
            sonKare = Time.frameCount; sonP = p; sonR = ro;
            hepsiAcik = false;
            double t0 = TourBot.Active ? Time.realtimeSinceStartupAsDouble : 0;
            float far = c.farClipPlane, golge = QualitySettings.shadows == ShadowQuality.Disable ? 0f : QualitySettings.shadowDistance + 30f;
            Vector3 f = c.transform.forward;
            // bakis konisi (yatay): egik kamerada genisler
            float yari = Mathf.Atan(Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Sqrt(1f + c.aspect * c.aspect)), fy = Mathf.Abs(f.y);
            float fx = f.x, fz = f.z, fl = Mathf.Sqrt(fx * fx + fz * fz);
            bool koni = fy < 0.6f; float kc = Mathf.Cos(Mathf.Min(1.5f, yari * 1.15f + 0.05f)); if (koni) { fx /= fl; fz /= fl; }

            int ne = 0, nn = 0;
            for (int i = 0; i < engeller.Count; i++)
            {
                Engel e = engeller[i];
                float x0 = e.x0 - p.x, x1 = e.x1 - p.x, z0 = e.z0 - p.z, z1 = e.z1 - p.z, d = Yakin(x0, z0, x1, z1);
                if (d < 0.3f || d > far) continue;
                float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f, yr = (x1 - x0 + z1 - z0) * 0.5f;
                if (koni && mx * fx + mz * fz < -yr) continue;
                float a0, a1, u; Aci(x0, z0, x1, z1, out a0, out a1, out u);
                eK[ne] = u; eI[ne++] = i;
            }
            for (int i = 0; i < nes.Length; i++)
            {
                Nesne n = nes[i];
                float x0 = n.mn.x - p.x, x1 = n.mx.x - p.x, z0 = n.mn.z - p.z, z1 = n.mx.z - p.z, d = Yakin(x0, z0, x1, z1);
                if (d < 6f) { Hal(n, 0); continue; }
                if (d > far) { Hal(n, 2); continue; }
                float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f, yr = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)) * 0.5f, ml = Mathf.Sqrt(mx * mx + mz * mz);
                if (koni && ml > yr * 1.5f && mx * fx + mz * fz < ml * kc - yr) { if (d < golge || n.hal == 1) Hal(n, 0); continue; }   // zaten kadraj disi
                nK[nn] = d; nI[nn++] = i;
            }
            // arabalar: 25 m'den uzakta ve tamamen bina arkasindaysa cizilmez
            din.Clear();
            for (int i = 0; i < Vehicle.All.Count && din.Count < ENARAC; i++)
            {
                Vehicle v = Vehicle.All[i];
                if (v == null) continue;
                Vector3 o = v.transform.position; float ex = o.x - p.x, ez = o.z - p.z, d = Mathf.Sqrt(ex * ex + ez * ez), yr = v.length * 0.6f + 0.6f;
                Nesne n; arac.TryGetValue(v, out n);
                if (v.isPlayer || v.lodPinned || d < 25f || d > 330f) { if (n != null) Hal(n, 0); continue; }
                if (n == null) { n = new Nesne(); arac[v] = n; }
                n.mn = new Vector3(o.x - yr, o.y - 0.5f, o.z - yr); n.mx = new Vector3(o.x + yr, o.y + v.roofY + 1f, o.z + yr);
                nK[nn] = d - yr * 1.4f; nI[nn++] = nes.Length + din.Count; din.Add(n);
            }
            if (Time.frameCount % 600 == 0) { List<Vehicle> sil = null; foreach (Vehicle v in arac.Keys) if (v == null) { if (sil == null) sil = new List<Vehicle>(); sil.Add(v); } if (sil != null) foreach (Vehicle v in sil) arac.Remove(v); }
            System.Array.Sort(eK, eI, 0, ne);
            System.Array.Sort(nK, nI, 0, nn);
            for (int i = 0; i < S; i++) ufuk[i] = -1e9f;
            int s = 0, gizli = 0;
            const float KA = S / TAU;
            for (int j = 0; j < nn; j++)
            {
                bool ar = nI[j] >= nes.Length; Nesne n = ar ? din[nI[j] - nes.Length] : nes[nI[j]]; float d = nK[j];
                for (; s < ne && eK[s] <= d; s++)
                {
                    Engel e = engeller[eI[s]];
                    float x0 = e.x0 - p.x, x1 = e.x1 - p.x, z0 = e.z0 - p.z, z1 = e.z1 - p.z, a0, a1, u, dh = e.h - p.y;
                    Aci(x0, z0, x1, z1, out a0, out a1, out u);
                    int c0 = Mathf.CeilToInt(a0 * KA), c1 = Mathf.FloorToInt(a1 * KA);
                    float once = 0f;
                    for (int k = c0; k <= c1; k++)
                    {
                        int q = ((k % S) + S) % S;
                        float rx = cs[q], rz = sn[q];
                        // isinin kutuya giris uzakligi
                        float tx = Mathf.Abs(rx) < 1e-5f ? -1e9f : Mathf.Min(x0 / rx, x1 / rx), tz = Mathf.Abs(rz) < 1e-5f ? -1e9f : Mathf.Min(z0 / rz, z1 / rz);
                        float t = Mathf.Max(0.3f, Mathf.Max(tx, tz)), eg = dh / t;
                        if (k > c0)
                        {
                            int o = ((k - 1) % S + S) % S; float v = once < eg ? once : eg;
                            if (v > ufuk[o]) ufuk[o] = v;
                        }
                        once = eg;
                    }
                }
                float b0, b1, w, tep = n.mx.y - p.y;
                Aci(n.mn.x - p.x, n.mn.z - p.z, n.mx.x - p.x, n.mx.z - p.z, out b0, out b1, out w);
                float gerek = tep > 0f ? tep / d : tep / (w + 40f);
                int k0 = Mathf.FloorToInt(b0 * KA), k1 = Mathf.FloorToInt(b1 * KA); bool ortulu = true;
                for (int k = k0; k <= k1; k++) if (ufuk[((k % S) + S) % S] <= gerek) { ortulu = false; break; }
                if (ortulu) gizli++;
                if (ar && ortulu && n.hal == 0) AracCizici(n);
                Hal(n, ortulu ? (!ar && d < golge ? 1 : 2) : 0);
            }
            SonGizli = gizli; SonAday = nn;
            if (TourBot.Active) SonMs = (Time.realtimeSinceStartupAsDouble - t0) * 1000;
        }

        // ---------------------------------------------------------------- dev parcalari bolme
        /// <summary>Kilometrelerce uzanan tek parca yol/agac/arazi modellerini karelere boler: arkada ve uzakta kalan kareler cizilmez.</summary>
        public static void Parcala(Transform kok, float kareAz = 150f)
        {
            int bol = 0, yeni = 0;
            foreach (MeshFilter mf in kok.GetComponentsInChildren<MeshFilter>())
            {
                MeshRenderer mr = mf.GetComponent<MeshRenderer>(); Mesh m = mf.sharedMesh;
                if (mr == null || !mr.enabled || m == null || !m.isReadable) continue;
                Vector3 bs = mr.bounds.size;
                if (Mathf.Max(bs.x, bs.z) < kareAz * 1.8f) continue;
                long top = 0; for (int i = 0; i < m.subMeshCount; i++) top += m.GetIndexCount(i);
                if (top < 6000) continue;
                float kare = Mathf.Max(bs.x, bs.z) > 1200f ? kareAz * 2f : kareAz;   // sehir disi: az cizim cagrisi icin daha buyuk kareler
                Vector3[] v = m.vertices, nr = m.normals; Vector2[] uv = m.uv; Material[] ms = mr.sharedMaterials;
                Matrix4x4 w = mf.transform.localToWorldMatrix;
                Dictionary<int, List<int>[]> h = new Dictionary<int, List<int>[]>();
                int ns = Mathf.Min(m.subMeshCount, ms.Length);
                for (int si = 0; si < ns; si++)
                {
                    int[] t = m.GetTriangles(si);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 o = w.MultiplyPoint3x4((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f);
                        int key = (Mathf.FloorToInt(o.x / kare) + 500) * 1000 + Mathf.FloorToInt(o.z / kare) + 500;
                        List<int>[] l; if (!h.TryGetValue(key, out l)) { l = new List<int>[ns]; h[key] = l; }
                        if (l[si] == null) l[si] = new List<int>();
                        l[si].Add(t[i]); l[si].Add(t[i + 1]); l[si].Add(t[i + 2]);
                    }
                }
                foreach (KeyValuePair<int, List<int>[]> kv in h)
                {
                    Dictionary<int, int> es = new Dictionary<int, int>();
                    List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); List<Vector2> U = new List<Vector2>();
                    List<Material> mm = new List<Material>(); List<List<int>> T = new List<List<int>>();
                    for (int si = 0; si < ns; si++)
                    {
                        if (kv.Value[si] == null) continue;
                        List<int> t = new List<int>(kv.Value[si].Count);
                        foreach (int i in kv.Value[si])
                        {
                            int y; if (!es.TryGetValue(i, out y)) { y = V.Count; es[i] = y; V.Add(v[i]); if (nr.Length > 0) N.Add(nr[i]); if (uv.Length > 0) U.Add(uv[i]); }
                            t.Add(y);
                        }
                        T.Add(t); mm.Add(ms[si]);
                    }
                    Mesh q = new Mesh { name = m.name + "_p" };
                    if (V.Count > 65000) q.indexFormat = IndexFormat.UInt32;
                    q.SetVertices(V); if (N.Count > 0) q.SetNormals(N); if (U.Count > 0) q.SetUVs(0, U);
                    q.subMeshCount = T.Count; for (int i = 0; i < T.Count; i++) q.SetTriangles(T[i], i, false);
                    q.RecalculateBounds();
                    GameObject g = new GameObject(mf.name + "_p"); g.layer = mf.gameObject.layer;
                    g.transform.SetParent(mf.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = q;
                    MeshRenderer r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterials = mm.ToArray(); r.shadowCastingMode = mr.shadowCastingMode; r.receiveShadows = mr.receiveShadows;
                    r.reflectionProbeUsage = mr.reflectionProbeUsage; r.lightProbeUsage = mr.lightProbeUsage;
                    yeni++;
                }
                mr.enabled = false; bol++;
            }
            Debug.Log("Parcala: " + bol + " dev parca -> " + yeni + " kare");
        }
    }
}
