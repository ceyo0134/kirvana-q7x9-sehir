using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Tek bir cikartma: sekil, renk, yuz (sol/sag/ust/on/arka), konum, boyut, en/boy, aci.</summary>
    public class Decal
    {
        public int shape;
        public Color color = Color.white;
        public int side;          // 0 sol, 1 sag, 2 ust, 3 on, 4 arka
        public float u, v;        // -1..1 (yuzun yatay / dikey ekseninde)
        public float size = 0.6f; // metre (yukseklik)
        public float aspect = 1f; // genislik / yukseklik
        public float rot;         // derece
        public bool mirror;       // yatay ayna

        public Decal Clone() { return (Decal)MemberwiseClone(); }

        public string Encode()
        {
            Color32 c = color;
            return shape + "," + c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2") + "," + side + "," + Mathf.RoundToInt(u * 100f) + "," + Mathf.RoundToInt(v * 100f)
                + "," + Mathf.RoundToInt(size * 100f) + "," + Mathf.RoundToInt(aspect * 100f) + "," + Mathf.RoundToInt(rot) + "," + (mirror ? 1 : 0);
        }

        public static Decal Decode(string s)
        {
            string[] p = s.Split(',');
            if (p.Length < 8) return null;
            Decal d = new Decal();
            int.TryParse(p[0], out d.shape);
            if (p[1].Length == 6)
            {
                byte r = System.Convert.ToByte(p[1].Substring(0, 2), 16), g = System.Convert.ToByte(p[1].Substring(2, 2), 16), b = System.Convert.ToByte(p[1].Substring(4, 2), 16);
                d.color = new Color32(r, g, b, 255);
            }
            int t;
            int.TryParse(p[2], out d.side);
            int.TryParse(p[3], out t); d.u = t / 100f;
            int.TryParse(p[4], out t); d.v = t / 100f;
            int.TryParse(p[5], out t); d.size = Mathf.Max(0.05f, t / 100f);
            int.TryParse(p[6], out t); d.aspect = Mathf.Clamp(t / 100f, 0.2f, 6f);
            int.TryParse(p[7], out t); d.rot = t;
            if (p.Length > 8) d.mirror = p[8] == "1";
            d.shape = Mathf.Clamp(d.shape, 0, Decals.ShapeNames.Length - 1);
            d.side = Mathf.Clamp(d.side, 0, 4);
            return d;
        }
    }

    /// <summary>
    /// Cikartmalar: kodla cizilen sekil dokulari + govde mesh'ine izdusumle oturan (egriye uyan) cikartma mesh'leri.
    /// Veri ModData.decals icinde kisa yazi olarak tutulur ("sekil,renk,yuz,u,v,boyut,en,aci,ayna;...") -> online'da da gider.
    /// </summary>
    public static class Decals
    {
        public const int Max = 100000;   // sinir yok (pratikte)
        public const int Price = 20;
        public static readonly string[] ShapeNames = { "Yıldız", "Alev", "Şerit", "Çift şerit", "Şimşek", "Daire", "Halka", "Kalp", "Damalı", "Ok", "Üçgen", "Elmas", "Kanat", "Pençe", "Dalga", "Kare", "Hilal", "Hilal ve Yıldız", "Bayrak (oyuk)" };
        public static readonly string[] SideNames = { "SOL YAN", "SAĞ YAN", "ÜST", "ÖN", "ARKA" };

        public static List<Decal> Parse(string s)
        {
            List<Decal> l = new List<Decal>();
            if (string.IsNullOrEmpty(s)) return l;
            foreach (string part in s.Split(';'))
            {
                if (part.Length < 5) continue;
                Decal d = Decal.Decode(part);
                if (d != null) l.Add(d);
                if (l.Count >= Max) break;
            }
            return l;
        }

        public static string Join(List<Decal> l)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < l.Count && i < Max; i++) { if (i > 0) sb.Append(';'); sb.Append(l[i].Encode()); }
            return sb.ToString();
        }

        /// <summary>Sepet icin: eskide birebir bulunmayan her cikartma ucretli.</summary>
        public static int NewCount(string from, string to)
        {
            List<string> old = new List<string>(string.IsNullOrEmpty(from) ? new string[0] : from.Split(';'));
            int n = 0;
            if (string.IsNullOrEmpty(to)) return 0;
            foreach (string p in to.Split(';'))
            {
                if (p.Length < 5) continue;
                int i = old.IndexOf(p);
                if (i >= 0) old.RemoveAt(i); else n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- sekil dokulari
        static readonly Dictionary<int, Texture2D> tex = new Dictionary<int, Texture2D>();
        const int TS = 128;

        public static Texture2D Shape(int s)
        {
            Texture2D t;
            if (tex.TryGetValue(s, out t) && t != null) return t;
            t = new Texture2D(TS, TS, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            Color32[] px = new Color32[TS * TS];
            // 2x2 alt ornekleme ile yumusak kenar
            for (int y = 0; y < TS; y++)
                for (int x = 0; x < TS; x++)
                {
                    int cov = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = (x + 0.25f + sx * 0.5f) / TS * 2f - 1f, v = (y + 0.25f + sy * 0.5f) / TS * 2f - 1f;
                            if (Inside(s, u, v)) cov++;
                        }
                    // kenarda 1 piksel bos birak (clamp ile tasma olmasin)
                    if (x == 0 || y == 0 || x == TS - 1 || y == TS - 1) cov = 0;
                    px[y * TS + x] = new Color32(255, 255, 255, (byte)(cov * 255 / 4));
                }
            t.SetPixels32(px);
            t.Apply(true, false);
            tex[s] = t;
            return t;
        }

        static bool Poly(float x, float y, float[] p)
        {
            bool c = false;
            int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) c = !c;
            }
            return c;
        }

        static float[] star;
        static readonly float[] flame = { -0.95f, -0.35f, -0.2f, -0.45f, 0.15f, -0.75f, 0.35f, -0.4f, 0.75f, -0.6f, 0.6f, -0.15f, 0.95f, 0f, 0.6f, 0.15f, 0.75f, 0.6f, 0.35f, 0.4f, 0.15f, 0.75f, -0.2f, 0.45f, -0.95f, 0.35f, -0.6f, 0f };
        static readonly float[] bolt = { -0.25f, 0.95f, 0.45f, 0.95f, 0.1f, 0.2f, 0.5f, 0.2f, -0.3f, -0.95f, -0.05f, -0.1f, -0.45f, -0.1f };
        static readonly float[] arrow = { -0.95f, -0.25f, 0.25f, -0.25f, 0.25f, -0.6f, 0.95f, 0f, 0.25f, 0.6f, 0.25f, 0.25f, -0.95f, 0.25f };
        static readonly float[] wing = { -0.95f, -0.2f, 0.95f, 0.75f, 0.7f, 0.35f, 0.85f, 0.3f, 0.5f, -0.05f, 0.65f, -0.1f, 0.3f, -0.4f, 0.4f, -0.45f, -0.1f, -0.6f };

        static float[] tStar;
        // Turk bayragi olculeri: ic daire = dis dairenin 0.8'i, merkezler arasi = dis yaricapin 1/4'u; yildiz ucu hilale bakar
        static bool Crescent(float x, float y, float cx, float R)
        {
            float dx = x - cx, ix = x - (cx + R * 0.25f);
            return dx * dx + y * y < R * R && ix * ix + y * y > (R * 0.8f) * (R * 0.8f);
        }
        static bool TStar(float x, float y, float cx, float r)
        {
            if (tStar == null)
            {
                tStar = new float[20];
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI + i * Mathf.PI / 5f, rr = i % 2 == 0 ? 1f : 0.382f;
                    tStar[i * 2] = Mathf.Cos(a) * rr; tStar[i * 2 + 1] = Mathf.Sin(a) * rr;
                }
            }
            return Poly((x - cx) / r, y / r, tStar);
        }
        static bool CrescentStar(float x, float y)
        {
            // hilal + yildiz birlikte kareye sigar
            return Crescent(x, y, -0.32f, 0.62f) || TStar(x, y, 0.52f, 0.31f);
        }

        static bool Inside(int s, float x, float y)
        {
            switch (s)
            {
                case 16: return Crescent(x, y, 0f, 0.92f);
                case 17: return CrescentStar(x, y);
                case 18: return Mathf.Abs(x) < 0.97f && Mathf.Abs(y) < 0.65f && !CrescentStar(x * 1.45f + 0.36f, y * 1.45f);   // 3:2 bayrak
                case 0:
                    if (star == null)
                    {
                        star = new float[20];
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 0.95f : 0.4f;
                            star[i * 2] = Mathf.Cos(a) * r; star[i * 2 + 1] = Mathf.Sin(a) * r;
                        }
                    }
                    return Poly(x, y, star);
                case 1: return Poly(x, y, flame);
                case 2: return Mathf.Abs(y) < 0.55f;
                case 3: return Mathf.Abs(y) > 0.18f && Mathf.Abs(y) < 0.62f;
                case 4: return Poly(x, y, bolt);
                case 5: return x * x + y * y < 0.9f;
                case 6: { float r = Mathf.Sqrt(x * x + y * y); return r < 0.95f && r > 0.62f; }
                case 7:
                    {
                        float yy = -y * 1.15f + 0.25f, xx = x * 1.15f;
                        float a = xx * xx + yy * yy - 0.55f;
                        return a * a * a - xx * xx * yy * yy * yy < 0f;
                    }
                case 8: return Mathf.Abs(x) < 0.97f && Mathf.Abs(y) < 0.97f && ((Mathf.FloorToInt((x + 1f) * 4f) + Mathf.FloorToInt((y + 1f) * 4f)) % 2 == 0);
                case 9: return Poly(x, y, arrow);
                case 10: return Poly(x, y, new[] { -0.95f, -0.85f, 0.95f, -0.85f, 0f, 0.9f });
                case 11: return Mathf.Abs(x) + Mathf.Abs(y) < 0.95f;
                case 12: return Poly(x, y, wing);
                case 13:
                    {
                        if ((x * x) / 0.2f + ((y + 0.35f) * (y + 0.35f)) / 0.14f < 1f) return true;
                        float[] cx = { -0.55f, -0.2f, 0.2f, 0.55f }, cy = { 0.15f, 0.5f, 0.5f, 0.15f };
                        for (int i = 0; i < 4; i++) { float dx = x - cx[i], dy = y - cy[i]; if (dx * dx / 0.03f + dy * dy / 0.05f < 1f) return true; }
                        return false;
                    }
                case 14: { float w = Mathf.Sin(x * Mathf.PI * 2f) * 0.35f; return Mathf.Abs(y - w) < 0.22f; }
                default: return Mathf.Abs(x) < 0.95f && Mathf.Abs(y) < 0.95f;
            }
        }

        static readonly Dictionary<long, Material> mats = new Dictionary<long, Material>();
        static Material Mat(int shape, Color c)
        {
            Color32 cc = c;
            long key = ((long)shape << 24) | ((long)cc.r << 16) | ((long)cc.g << 8) | cc.b;
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            m = new Material(Mats.Fade(new Color(c.r, c.g, c.b, 1f)));
            m.mainTexture = Shape(shape);
            m.SetFloat("_Glossiness", 0.55f);
            m.renderQueue = 3010;
            mats[key] = m;
            return m;
        }

        // ---------------------------------------------------------------- govdeye izdusum
        class BodyCache { public Vector3[] v; public int[] t; }
        static readonly Dictionary<int, BodyCache> bodyCache = new Dictionary<int, BodyCache>();

        static BodyCache Body(Mesh m)
        {
            BodyCache c;
            if (bodyCache.TryGetValue(m.GetInstanceID(), out c)) return c;
            c = new BodyCache();
            try { c.v = m.vertices; c.t = m.triangles; }
            catch { c.v = new Vector3[0]; c.t = new int[0]; }
            if (bodyCache.Count > 40) bodyCache.Clear();
            bodyCache[m.GetInstanceID()] = c;
            return c;
        }

        /// <summary>Arabanin govdesine cikartmalari kur (eskileri sil). body: govde transform'u (yalpa ile birlikte doner).</summary>
        public static void Build(Vehicle v, string data)
        {
            Transform body = v.transform.Find("body");
            if (body == null) return;
            MeshFilter mf = body.GetComponent<MeshFilter>();
            Transform old = body.Find("cikartmalar");
            List<Decal> list = Parse(data);
            if (list.Count == 0 || mf == null || mf.sharedMesh == null) { if (old != null) Object.Destroy(old.gameObject); return; }
            // ayni govdede degismeyen cikartmalar yeniden hesaplanmaz (yuzlerce cikartmada da hizli)
            string bodyKey = mf.sharedMesh.GetInstanceID().ToString();
            Dictionary<string, List<GameObject>> keep = new Dictionary<string, List<GameObject>>();
            if (old != null && old.name == "cikartmalar")
            {
                if (old.childCount > 0 && old.GetChild(0).name.StartsWith(bodyKey + "|"))
                    foreach (Transform ch in old)
                    {
                        List<GameObject> l2;
                        if (!keep.TryGetValue(ch.name, out l2)) keep[ch.name] = l2 = new List<GameObject>();
                        l2.Add(ch.gameObject);
                    }
                else { Object.Destroy(old.gameObject); old = null; }
            }
            BodyCache bc = Body(mf.sharedMesh);
            if (bc.v.Length == 0) return;
            Bounds b = mf.sharedMesh.bounds;
            GameObject root = old != null ? old.gameObject : new GameObject("cikartmalar");
            if (old == null) root.transform.SetParent(body, false);
            int order = 0;
            foreach (Decal d in list)
            {
                string key = bodyKey + "|" + d.Encode();
                List<GameObject> have;
                if (keep.TryGetValue(key, out have) && have.Count > 0)
                {
                    GameObject reuse = have[have.Count - 1]; have.RemoveAt(have.Count - 1);
                    reuse.transform.SetSiblingIndex(order);
                    MeshRenderer rr = reuse.GetComponent<MeshRenderer>();
                    if (rr != null) rr.sharedMaterial.renderQueue = 3010;
                    order++;
                    continue;
                }
                Mesh dm = Project(bc, b, d);
                if (dm == null) continue;
                GameObject go = new GameObject(key);
                go.transform.SetParent(root.transform, false);
                go.transform.SetSiblingIndex(order++);
                go.AddComponent<MeshFilter>().sharedMesh = dm;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mat(d.shape, d.color);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            // artik listede olmayanlar silinir
            foreach (List<GameObject> l3 in keep.Values) foreach (GameObject go2 in l3) Object.Destroy(go2);
        }

        static void Frame(Bounds b, Decal d, out Vector3 O, out Vector3 R, out Vector3 U, out Vector3 F, out float depthStart)
        {
            Vector3 c = b.center, e = b.extents;
            switch (d.side)
            {
                case 0: F = Vector3.right; R = Vector3.forward; U = Vector3.up; O = new Vector3(c.x, c.y + d.v * e.y, c.z + d.u * e.z); depthStart = -e.x - 1f; break;   // sol yan, soldan bakis
                case 1: F = Vector3.left; R = Vector3.forward; U = Vector3.up; O = new Vector3(c.x, c.y + d.v * e.y, c.z + d.u * e.z); depthStart = -e.x - 1f; break;   // iki yanda da "ileri" ayni yon
                case 2: F = Vector3.down; R = Vector3.forward; U = Vector3.left; O = new Vector3(c.x - d.v * e.x, c.y, c.z + d.u * e.z); depthStart = -e.y - 1f; break;
                case 3: F = Vector3.back; R = Vector3.left; U = Vector3.up; O = new Vector3(c.x - d.u * e.x, c.y + d.v * e.y, c.z); depthStart = -e.z - 1f; break;
                default: F = Vector3.forward; R = Vector3.right; U = Vector3.up; O = new Vector3(c.x + d.u * e.x, c.y + d.v * e.y, c.z); depthStart = -e.z - 1f; break;
            }
            Quaternion q = Quaternion.AngleAxis(d.rot, F);
            R = q * R; U = q * U;
        }

        static Mesh Project(BodyCache bc, Bounds b, Decal d)
        {
            Vector3 O, R, U, F; float ds;
            Frame(b, d, out O, out R, out U, out F, out ds);
            float h = d.size, w = d.size * d.aspect;
            Vector3[] V = bc.v; int[] T = bc.t;
            // 1) aday ucgenler (izdusum kutusuna giren, projektore bakan)
            List<int> cand = new List<int>();
            const int G = 10;
            float[] cellMin = new float[G * G];
            for (int i = 0; i < cellMin.Length; i++) cellMin[i] = 1e9f;
            List<float> depth = new List<float>();
            List<int> cell = new List<int>();
            // ust cikartma tavandan tasarsa egik yan camlara/kapilara akmasin
            float th = d.side == 2 ? 0.62f : 0.32f;
            for (int k = 0; k + 2 < T.Length; k += 3)
            {
                Vector3 a = V[T[k]], bb = V[T[k + 1]], c = V[T[k + 2]];
                Vector3 n = Vector3.Cross(bb - a, c - a);
                float nm = n.magnitude;
                if (nm < 1e-9f) continue;
                Vector3 m = (a + bb + c) / 3f;
                // her iki yuz yonunde modellenmis govdeler icin: projektore bakan ya da ters ama ice bakan yuzleri at
                if (Mathf.Abs(Vector3.Dot(n / nm, F)) < th) continue;
                float ua = Vector3.Dot(a - O, R) / w, ub = Vector3.Dot(bb - O, R) / w, uc = Vector3.Dot(c - O, R) / w;
                float va = Vector3.Dot(a - O, U) / h, vb = Vector3.Dot(bb - O, U) / h, vc = Vector3.Dot(c - O, U) / h;
                if ((ua < -0.5f && ub < -0.5f && uc < -0.5f) || (ua > 0.5f && ub > 0.5f && uc > 0.5f)) continue;
                if ((va < -0.5f && vb < -0.5f && vc < -0.5f) || (va > 0.5f && vb > 0.5f && vc > 0.5f)) continue;
                float dm = Vector3.Dot(m - O, F);
                float um = Mathf.Clamp01((ua + ub + uc) / 3f + 0.5f), vm = Mathf.Clamp01((va + vb + vc) / 3f + 0.5f);
                int ci = Mathf.Min(G - 1, (int)(um * G)) * G + Mathf.Min(G - 1, (int)(vm * G));
                cand.Add(k); depth.Add(dm); cell.Add(ci);
                if (dm < cellMin[ci]) cellMin[ci] = dm;
            }
            if (cand.Count == 0) return null;
            // 2) her hucrede en ondeki yuzey (arka taraftaki govdeye gecmesin)
            List<Vector3> ov = new List<Vector3>();
            List<Vector3> on = new List<Vector3>();
            List<Vector2> ouv = new List<Vector2>();
            List<int> ot = new List<int>();
            float tol = Mathf.Max(0.12f, d.size * 0.25f);
            for (int i = 0; i < cand.Count; i++)
            {
                float lim = cellMin[cell[i]];
                // komsu hucrelerin en onu da hesaba kat (kenarlarda delik kalmasin)
                if (depth[i] > lim + tol) continue;
                int k = cand[i];
                Vector3 a = V[T[k]], bb = V[T[k + 1]], c = V[T[k + 2]];
                Vector3 n = Vector3.Cross(bb - a, c - a).normalized;
                if (Vector3.Dot(n, F) > 0f) n = -n;
                Vector3 off = n * 0.006f;
                int s0 = ov.Count;
                foreach (Vector3 p in new[] { a, bb, c })
                {
                    float u = Vector3.Dot(p - O, R) / w + 0.5f, vv = Vector3.Dot(p - O, U) / h + 0.5f;
                    if (d.mirror) u = 1f - u;
                    ov.Add(p + off); on.Add(n); ouv.Add(new Vector2(u, vv));
                }
                // ucgen yonu projektore bakmali
                if (Vector3.Dot(Vector3.Cross(bb - a, c - a), F) < 0f) { ot.Add(s0); ot.Add(s0 + 1); ot.Add(s0 + 2); }
                else { ot.Add(s0); ot.Add(s0 + 2); ot.Add(s0 + 1); }
                if (ov.Count > 60000) break;
            }
            if (ot.Count == 0) return null;
            Mesh dm2 = new Mesh();
            dm2.name = "cikartma";
            if (ov.Count > 65000) dm2.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            dm2.SetVertices(ov); dm2.SetNormals(on); dm2.SetUVs(0, ouv); dm2.SetTriangles(ot, 0);
            dm2.RecalculateBounds();
            return dm2;
        }
    }
}
