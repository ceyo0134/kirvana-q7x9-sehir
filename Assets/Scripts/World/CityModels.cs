using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum District { Downtown, Shops, Suburb, Industrial }

    /// <summary>Trafik isiklari: kavsak basina iki faz (dogu-bati / kuzey-guney).</summary>
    public static class Signals
    {
        public const float Cycle = 26f;

        /// <summary>0 yesil, 1 sari, 2 kirmizi. dir: City.Dir yonu (0/2 dogu-bati, 1/3 kuzey-guney).
        /// Fazlar arasinda 2.5 sn tum-kirmizi: sarida giren arac kavsagi bosaltmadan karsi yon yesil yanmasin.</summary>
        public static int State(int i, int j, int dir)
        {
            if (i <= 0 || j <= 0 || i >= City.N || j >= City.N) return 0;
            float t = Mathf.Repeat(Time.time + ((i * 7 + j * 3) % 5) * 5.2f, Cycle);
            if ((dir & 1) == 0) return t < 8.5f ? 0 : (t < 10.5f ? 1 : 2);
            return t < 13f ? 2 : (t < 21.5f ? 0 : (t < 23.5f ? 1 : 2));
        }
    }

    /// <summary>Sinyal lambalarini gunceller (paylasilan malzemeler, sadece degisince).</summary>
    public class SignalLamps : MonoBehaviour
    {
        public class Head { public int i, j, dir, last = -1; public Renderer r, y, g; }
        public readonly List<Head> heads = new List<Head>();
        public Material off, red, yellow, green;
        float t;

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 0.2f;
            foreach (Head h in heads)
            {
                int s = Signals.State(h.i, h.j, h.dir);
                if (s == h.last) continue;
                h.last = s;
                h.r.sharedMaterial = s == 2 ? red : off;
                h.y.sharedMaterial = s == 1 ? yellow : off;
                h.g.sharedMaterial = s == 0 ? green : off;
            }
        }
    }

    /// <summary>Hazir modellerle (Kenney / KayKit, CC0) mahalleler, sokak esyalari ve trafik isiklari.</summary>
    public partial class City
    {
        static Dictionary<string, GameObject> propPf;
        static Dictionary<string, List<Material>> propVar;
        static readonly Dictionary<string, Vector3> propSize = new Dictionary<string, Vector3>();

        static string[] SetShops = { "kay_a", "kay_b", "kay_c", "kay_d", "kay_e", "kay_f", "kay_g", "kay_h", "kay_a", "kay_b", "kay_e", "kc_a", "kc_b", "kc_d", "kc_f", "kc_g", "kc_h", "kc_e" };
        static string[] SetEast = { "kay_c", "kay_d", "kay_e", "kay_f", "kay_g", "kay_h", "kc_i", "kc_j", "kc_k", "kc_l", "kc_n", "kc_m" };
        static string[] SetSuburb = { "ksub_a", "ksub_b", "ksub_c", "ksub_d", "ksub_e", "ksub_f", "ksub_g", "ksub_h", "ksub_i", "ksub_j", "ksub_k", "ksub_l", "ksub_m", "ksub_n", "ksub_o", "ksub_p", "ksub_q", "ksub_r", "ksub_s", "ksub_t", "ksub_u" };
        static string[] SetInd = { "kind_a", "kind_b", "kind_c", "kind_d", "kind_e", "kind_f", "kind_g", "kind_h", "kind_i", "kind_j", "kind_k", "kind_l", "kind_m", "kind_n", "kind_o", "kind_p", "kind_q", "kind_r", "kind_s", "kind_t" };
        static string[] SetTall = { "ks_a", "ks_b", "ks_c", "ks_d", "ks_e" };
        static string[] Trees = { "p_tree_a", "p_tree_b", "p_tree_c", "p_tree_d", "p_tree_e" };

        static bool realSets;

        /// <summary>Gercekci (Sketchfab) model seti varsa onu, yoksa eski Kenney setini dondurur.</summary>
        static string[] Pick(string prefix, string[] fallback)
        {
            List<string> l = new List<string>();
            foreach (string k in propPf.Keys) if (k.StartsWith(prefix)) l.Add(k);
            l.Sort(System.StringComparer.Ordinal);
            return l.Count > 0 ? l.ToArray() : fallback;
        }

        /// <summary>Eski sokak esyasi anahtarini gercekci karsiligina cevirir (varsa).</summary>
        static string K(string key)
        {
            if (!realSets || key.StartsWith("r_")) return key;
            string r = null;
            switch (key)
            {
                case "p_bench": r = "r_bench"; break;
                case "p_trash_a": r = "r_trash_a"; break;
                case "p_trash_b": r = "r_trash_b"; break;
                case "p_firehydrant": r = "r_hydrant"; break;
                case "p_dumpster": r = "r_dumpster"; break;
                case "p_streetlight_old_double": r = "r_lamp_park"; break;
                case "p_streetlight": r = "r_lamp"; break;
                case "p_bush_a": r = "r_bush_a"; break;
                case "p_bush_b": r = "r_bush_b"; break;
                case "p_bush_c": r = "r_bush_c"; break;
                case "p_watertower": r = "r_watertower"; break;
                case "p_box_a": r = "r_box_a"; break;
                case "p_box_b": r = "r_box_b"; break;
            }
            if (r != null && propPf.ContainsKey(r)) return r;
            if (r != null && r.EndsWith("_b") && propPf.ContainsKey(r.Substring(0, r.Length - 1) + "a")) return r.Substring(0, r.Length - 1) + "a";
            return key;
        }

        public static void LoadProps()
        {
            if (propPf != null) return;
            propPf = new Dictionary<string, GameObject>();
            foreach (GameObject g in Resources.LoadAll<GameObject>("Props")) propPf[g.name] = g;
            SetShops = Pick("r_bs_", SetShops);
            SetEast = Pick("r_bs_", SetEast);
            SetSuburb = Pick("r_bh_", SetSuburb);
            SetInd = Pick("r_bi_", SetInd);
            SetTall = Pick("r_bt_", SetTall);
            Trees = Pick("r_tree_", Trees);
            realSets = SetShops.Length > 0 && SetShops[0].StartsWith("r_");
            propVar = new Dictionary<string, List<Material>>();
            foreach (Material m in Resources.LoadAll<Material>("PropMat"))
            {
                int k = m.name.LastIndexOf("_v");
                if (k <= 0) continue;
                string b = m.name.Substring(0, k);
                List<Material> l;
                if (!propVar.TryGetValue(b, out l)) { l = new List<Material>(); propVar[b] = l; }
                l.Add(m);
            }
        }

        public static bool HasProps { get { LoadProps(); return propPf.Count > 0; } }

        static Vector3 PSize(string key)
        {
            Vector3 s;
            if (propSize.TryGetValue(key, out s)) return s;
            GameObject g;
            if (!propPf.TryGetValue(key, out g)) return Vector3.zero;
            MeshFilter mf = g.GetComponent<MeshFilter>();
            s = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
            propSize[key] = s;
            return s;
        }

        /// <summary>col: 0 yok, 1 kutu (bina), 2 ince govde (agac/direk), 3 alcak kutu.</summary>
        GameObject Prop(string key, Vector3 pos, float yaw, float scale, int col, int variant, Transform parent = null)
        {
            key = K(key);
            GameObject pf;
            if (propPf == null || !propPf.TryGetValue(key, out pf)) return null;
            bool yesil = key.StartsWith("r_tree") || key.StartsWith("r_bush");   // agaclar birlestirilmez: ayni model tek cizimde cogaltilir
            GameObject g = Instantiate(pf, pos, Quaternion.Euler(0, yaw, 0), parent != null ? parent : (yesil ? Yesil() : Static()));
            g.transform.localScale = Vector3.one * scale;
            if (key.StartsWith("p_tree") || key.StartsWith("r_tree") || key.StartsWith("p_bush") || key.StartsWith("r_bush") || key == "p_planter")
            {
                foreach (Transform kt in g.GetComponentsInChildren<Transform>()) kt.gameObject.layer = LayerTree;
                if (key.StartsWith("p_bush") || key.StartsWith("r_bush")) foreach (MeshRenderer br in g.GetComponentsInChildren<MeshRenderer>()) br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (variant != -1)
            {
                MeshRenderer mr = g.GetComponent<MeshRenderer>();
                Material[] ms = mr.sharedMaterials;
                bool ch = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    List<Material> l;
                    if (ms[i] != null && propVar.TryGetValue(ms[i].name, out l) && l.Count > 0)
                    {
                        int v = variant >= 0 ? variant % (l.Count + 1) : Ri(0, l.Count + 1);
                        if (v < l.Count) { ms[i] = l[v]; ch = true; }
                    }
                }
                if (ch) mr.sharedMaterials = ms;
            }
            if (col > 0)
            {
                Bounds b = g.GetComponent<MeshFilter>().sharedMesh.bounds;
                BoxCollider bc = g.AddComponent<BoxCollider>();
                if (col == 1) { bc.center = b.center; bc.size = b.size; Gorunurluk.EngelEkle(g); }
                else if (col == 2) { bc.center = new Vector3(0, 1.4f / scale, 0); bc.size = new Vector3(0.45f / scale, 2.8f / scale, 0.45f / scale); }
                else { bc.center = b.center; bc.size = new Vector3(b.size.x, Mathf.Min(b.size.y, 1.4f / scale), b.size.z); }
            }
            return g;
        }

        Transform yesilRoot;
        Transform Yesil()
        {
            if (yesilRoot == null) { yesilRoot = new GameObject("agaclar").transform; yesilRoot.SetParent(root, false); }
            return yesilRoot;
        }

        string TreeKey() { return Trees[Ri(0, Trees.Length)]; }

        Transform furnRoot;

        /// <summary>Arac carpinca devrilen sokak esyasi (bank, cop kutusu, musluk...). Statik birlestirmeye girmez.</summary>
        GameObject Furn(string key, Vector3 pos, float yaw, float scale, float mass)
        {
            if (furnRoot == null)
            {
                furnRoot = new GameObject("sokak_esyalari").transform;
                furnRoot.SetParent(root, false);
            }
            GameObject g = Prop(key, pos, yaw, scale, 0, -1, furnRoot);
            if (g == null) return null;
            Bounds b = g.GetComponent<MeshFilter>().sharedMesh.bounds;
            BoxCollider bc = g.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = new Vector3(Mathf.Max(0.3f, b.size.x), Mathf.Max(0.3f, b.size.y), Mathf.Max(0.3f, b.size.z));
            bc.isTrigger = true;
            g.AddComponent<Breakable>().mass = mass;
            g.layer = LayerFurn;
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static District DistrictOf(int bx, int bz)
        {
            int r = Mathf.Max(Mathf.Abs(bx - 3), Mathf.Abs(bz - 3));
            if (r <= 1) return District.Downtown;
            if (r == 2) return District.Shops;
            if (bz == 0) return District.Industrial;
            if (bx == 0 || bz == N - 1) return District.Suburb;
            return District.Shops;
        }

        /// <summary>Blok cevresine sokaga bakan bina siralari dizer; ic avluyu doner.</summary>
        Rect ModelRows(float cx, float cz, string[] set, float setback, float gapMin, float gapMax, float smin, float smax, bool yard)
        {
            float L = LOT_HALF;
            float[] depth = new float[4];
            for (int side = 0; side < 4; side++)
            {
                bool ns = side < 2;
                Vector3 nrm = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left;
                Vector3 tan = ns ? Vector3.right : Vector3.forward;
                float yaw = side == 0 ? 0f : side == 1 ? 180f : side == 2 ? 90f : 270f;
                float a0 = ns ? -L : -L + depth[1];
                float a1 = ns ? L : L - depth[0];
                float pos = a0 + Rf(0f, gapMax * 0.5f);
                int guard = 0;
                while (guard++ < 24)
                {
                    string key = null;
                    Vector3 sz = Vector3.zero;
                    float sc = 1f;
                    for (int t = 0; t < 8; t++)
                    {
                        string k = set[Ri(0, set.Length)];
                        float s2 = Rf(smin, smax);
                        Vector3 z = PSize(k) * s2;
                        if (z.x < 0.5f) continue;
                        if (pos + z.x <= a1 && z.z < L * 0.95f) { key = k; sz = z; sc = s2; break; }
                    }
                    if (key == null) break;
                    float along = pos + sz.x * 0.5f;
                    float inward = L - setback - sz.z * 0.5f;
                    Vector3 c = new Vector3(cx, CURB, cz) + nrm * inward + tan * along;
                    Prop(key, c, yaw, sc, 1, -2);
                    Vector3 half = ns ? new Vector3(sz.x, 0, sz.z) * 0.5f : new Vector3(sz.z, 0, sz.x) * 0.5f;
                    buildingRects.Add(Rect.MinMaxRect(c.x - half.x, c.z - half.z, c.x + half.x, c.z + half.z));
                    depth[side] = Mathf.Max(depth[side], sz.z + setback);
                    if (yard)
                    {
                        // on bahce: agac / saksi / cit
                        Vector3 front = new Vector3(cx, CURB, cz) + nrm * (L - setback * 0.5f);
                        double q = rnd.NextDouble();
                        if (q < 0.45) Prop(TreeKey(), front + tan * (pos + Rf(0.5f, 1.5f)), Rf(0, 360), Rf(0.75f, 1.0f), 2, -1);
                        else if (q < 0.7) Furn("p_planter", front + tan * along, yaw, 0.9f, 120f);
                        if (rnd.NextDouble() < 0.5) Prop("p_bush_" + "abc"[Ri(0, 3)], front + tan * (along + sz.x * 0.35f), Rf(0, 360), Rf(0.8f, 1.2f), 0, -1);
                    }
                    pos += sz.x + Rf(gapMin, gapMax);
                }
            }
            return Rect.MinMaxRect(cx - L + depth[3], cz - L + depth[1], cx + L - depth[2], cz + L - depth[0]);
        }

        void Courtyard(Rect r, bool industrial)
        {
            if (r.width < 6f || r.height < 6f) return;
            int n = Mathf.Clamp((int)(r.width * r.height / 180f), 1, 6);
            for (int k = 0; k < n; k++)
            {
                Vector3 p = new Vector3(Rf(r.xMin + 2, r.xMax - 2), CURB, Rf(r.yMin + 2, r.yMax - 2));
                if (industrial)
                {
                    double q = rnd.NextDouble();
                    if (q < 0.35) Prop("p_watertower", p, Rf(0, 360), Rf(0.9f, 1.2f), 1, -1);
                    else if (q < 0.7) Furn("p_dumpster", p, Ri(0, 4) * 90f, 1f, 250f);
                    else Furn("p_box_" + "ab"[Ri(0, 2)], p, Rf(0, 360), Rf(1.5f, 2.5f), 40f);
                }
                else
                {
                    if (rnd.NextDouble() < 0.7) Prop(TreeKey(), p, Rf(0, 360), Rf(0.8f, 1.2f), 2, -1);
                    else Prop("p_bush_" + "abc"[Ri(0, 3)], p, Rf(0, 360), 1.2f, 0, -1);
                }
            }
        }

        /// <summary>Model tabanli blok. Model yoksa false (eski kutu binalara duser).</summary>
        bool ModelBlock(int bx, int bz, float cx, float cz)
        {
            if (!HasProps) return false;
            switch (DistrictOf(bx, bz))
            {
                case District.Shops:
                {
                    string[] set = bx == N - 1 ? SetEast : SetShops;
                    Rect r = ModelRows(cx, cz, set, 0.3f, 0.2f, 1.6f, 0.95f, 1.08f, false);
                    Courtyard(r, false);
                    return true;
                }
                case District.Suburb:
                {
                    Rect r = ModelRows(cx, cz, SetSuburb, 4.5f, 2.5f, 5f, 0.95f, 1.1f, true);
                    Courtyard(r, false);
                    return true;
                }
                case District.Industrial:
                {
                    Rect r = ModelRows(cx, cz, SetInd, 1.5f, 1.5f, 4f, 0.95f, 1.05f, false);
                    Courtyard(r, true);
                    return true;
                }
                default:
                    return false;
            }
        }

        /// <summary>Merkezde kutu kuleler arasina yer yer gokdelen modeli.</summary>
        bool DowntownTower(float cx, float cz)
        {
            if (!HasProps || rnd.NextDouble() > (realSets ? 0.8 : 0.45)) return false;
            string k = SetTall[Ri(0, SetTall.Length)];
            float sc = Rf(1.0f, 1.25f);
            Vector3 sz = PSize(k) * sc;
            if (sz.x > 40f) return false;
            Prop(k, new Vector3(cx, CURB, cz), Ri(0, 4) * 90f, sc, 1, -2);
            buildingRects.Add(Rect.MinMaxRect(cx - sz.x * 0.5f, cz - sz.z * 0.5f, cx + sz.x * 0.5f, cz + sz.z * 0.5f));
            // etrafina alcak dukkanlar
            ModelRows(cx, cz, SetShops, 0.3f, 0.5f, 2.5f, 0.95f, 1.05f, false);
            return true;
        }

        /// <summary>Kaldirim esyalari: agac, bank, cop kutusu, yangin musluk.</summary>
        void StreetFurniture(GameObject go, float cx, float cz, District d, BlockKind k)
        {
            if (!HasProps) return;
            for (int side = 0; side < 4; side++)
            {
                Vector3 nrm = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left;
                Vector3 tan = side < 2 ? Vector3.right : Vector3.forward;
                float yawOut = side == 0 ? 0f : side == 1 ? 180f : side == 2 ? 90f : 270f;
                for (float t = -SLAB_HALF + 8f; t <= SLAB_HALF - 8f; t += 8f)
                {
                    Vector3 curb = new Vector3(cx, CURB, cz) + nrm * (SLAB_HALF - 1.0f) + tan * t;
                    bool treeSlot = Mathf.Abs(Mathf.Repeat(t + SLAB_HALF - 8f, 16f)) < 0.1f;
                    double q = rnd.NextDouble();
                    if (treeSlot)
                    {
                        if (q < (d == District.Industrial ? 0.35 : 0.8)) Prop(TreeKey(), curb, Rf(0, 360), Rf(0.7f, 0.9f), 2, -1);
                        continue;
                    }
                    if (q < 0.16) Furn("p_bench", curb - nrm * 0.3f, yawOut + 180f, 1f, 60f);
                    else if (q < 0.30) Furn("p_trash_" + "ab"[Ri(0, 2)], curb + tan * 0.8f, Rf(0, 360), 1f, 15f);
                    else if (q < 0.38) Furn("p_firehydrant", curb + nrm * 0.4f, yawOut, 1f, 50f);
                }
            }
        }

        void ParkModels(float cx, float cz)
        {
            if (!HasProps) return;
            for (int i = 0; i < 22; i++)
            {
                Vector3 p = new Vector3(cx + Rf(-25, 25), CURB, cz + Rf(-25, 25));
                if (Mathf.Abs(p.x - cx) < 10 && Mathf.Abs(p.z - cz) < 14) continue;
                if (p.z < cz - 13f && Mathf.Abs(p.x - cx) < 14f) continue;
                if (rnd.NextDouble() < 0.7) Prop(TreeKey(), p, Rf(0, 360), Rf(0.9f, 1.4f), 2, -1);
                else Prop("p_bush_" + "abc"[Ri(0, 3)], p, Rf(0, 360), Rf(1f, 1.6f), 0, -1);
            }
            // yuruyus yolu kenarinda banklar ve fenerler
            for (int s = 0; s < 4; s++)
            {
                float a = s * 90f;
                Vector3 dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Vector3 side = Quaternion.Euler(0, a + 90f, 0) * Vector3.forward;
                Vector3 c = new Vector3(cx, CURB, cz) + dir * 18f;
                Furn("p_bench", c + side * 2.5f, a + 90f, 1f, 60f);
                Furn("p_streetlight_old_double", c - side * 2.5f, a, 1f, 80f);
            }
        }

        // ---------------------------------------------------------------- trafik isiklari
        void BuildSignals()
        {
            GameObject root2 = new GameObject("isiklar");
            root2.transform.SetParent(root, false);
            SignalLamps sl = root2.AddComponent<SignalLamps>();
            sl.off = Mats.Color(new Color(0.08f, 0.08f, 0.09f), 0f, 0.6f);
            sl.red = Mats.Emit(new Color(1f, 0.12f, 0.08f), 2.2f);
            sl.yellow = Mats.Emit(new Color(1f, 0.75f, 0.1f), 2.2f);
            sl.green = Mats.Emit(new Color(0.15f, 1f, 0.35f), 2.2f);
            Material pole = Mats.Color(new Color(0.18f, 0.19f, 0.2f), 0.6f, 0.45f);
            Material housing = Mats.Color(new Color(0.12f, 0.12f, 0.13f), 0.2f, 0.3f);
            MeshBuilder mb = new MeshBuilder(2);
            GameObject stat = new GameObject("isik_direkleri");
            stat.transform.SetParent(Static(), false);
            for (int i = 1; i < N; i++)
                for (int j = 1; j < N; j++)
                {
                    Vector3 node = Node(i, j);
                    for (int d = 0; d < 4; d++)
                    {
                        Vector3 f = Dir(d), r = RightOf(d);
                        // gelen trafigin sag on kosesi
                        Vector3 basePos = node - f * (ROAD_HALF + 1.2f) + r * (ROAD_HALF + 1.2f) + Vector3.up * CURB;
                        Vector3 armEnd = basePos - r * 5.2f + Vector3.up * 5.6f;
                        // direk
                        mb.Box(basePos + new Vector3(-0.11f, 0f, -0.11f), basePos + new Vector3(0.11f, 5.8f, 0.11f), 0, 0, 1, 1, 1);
                        // kol
                        Vector3 a0 = basePos + Vector3.up * 5.55f, a1 = armEnd + Vector3.up * 0.1f;
                        Vector3 mn = Vector3.Min(a0, a1) - new Vector3(0.06f, 0f, 0.06f), mx = Vector3.Max(a0, a1) + new Vector3(0.06f, 0.12f, 0.06f);
                        mb.Box(mn, mx, 0, 0, 1, 1, 1);
                        // lamba kutusu (gelen surucuye bakar)
                        Vector3 hc = armEnd - Vector3.up * 0.55f;
                        Vector3 ext = (Mathf.Abs(f.x) > 0.5f) ? new Vector3(0.18f, 0.55f, 0.2f) : new Vector3(0.2f, 0.55f, 0.18f);
                        mb.Box(hc - ext, hc + ext, 1, 1, 1, 1, 1);
                        // yaya seviyesinde ikinci kutu
                        Vector3 hc2 = basePos + Vector3.up * 2.9f - f * 0.0f + r * 0f;
                        mb.Box(hc2 - ext * 0.6f, hc2 + ext * 0.6f, 1, 1, 1, 1, 1);
                        SignalLamps.Head h = new SignalLamps.Head { i = i, j = j, dir = d };
                        h.r = Lamp(root2.transform, hc - f * 0.22f + Vector3.up * 0.33f, sl.off);
                        h.y = Lamp(root2.transform, hc - f * 0.22f, sl.off);
                        h.g = Lamp(root2.transform, hc - f * 0.22f - Vector3.up * 0.33f, sl.off);
                        sl.heads.Add(h);
                        BoxCollider bc = stat.AddComponent<BoxCollider>();
                        bc.center = basePos + Vector3.up * 2.9f;
                        bc.size = new Vector3(0.3f, 5.8f, 0.3f);
                    }
                }
            mb.Attach(stat, new[] { pole, housing });
        }

        Renderer Lamp(Transform parent, Vector3 p, Material m)
        {
            GameObject g = Prims.Part(PrimitiveType.Sphere, parent, p, Vector3.one * 0.26f, m);
            g.layer = LayerFurn;
            MeshRenderer mr = g.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }
    }
}
