using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Dag yolu cevresindeki yerler: Drift Parki (rampalar, koni), Kamp Alani, Golet, Dag Kulubesi, Seyir Noktasi,
    /// saklanmis paralar ve Dag Yarisi (tirmanis) baslangic/kontrol noktalari.
    /// </summary>
    public partial class City
    {
        public const int SiteDrift = 0, SiteCamp = 1, SiteLake = 2, SiteCabin = 3, SiteView = 4;

        public struct MtnSite
        {
            public string name;
            public int kind, roadIdx;
            public Vector3 c, fwd;     // merkez, yoldan uzaklasan yon
            public float r, y;         // yaricap, zemin yuksekligi
        }

        public static readonly List<MtnSite> mtnSites = new List<MtnSite>();
        public static readonly List<Vector3> mtnGrid = new List<Vector3>();
        public static readonly List<Vector3> mtnGridDir = new List<Vector3>();
        public static readonly List<Vector3> mtnCps = new List<Vector3>();

        public static bool InSite(float x, float z, float pad)
        {
            for (int i = 0; i < mtnSites.Count; i++)
            {
                MtnSite s = mtnSites[i];
                float dx = s.c.x - x, dz = s.c.z - z, rr = s.r + pad;
                if (dx * dx + dz * dz < rr * rr) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- plan: araziyi duzlestir (yol duzlestirmesinden ONCE)
        void PlanMountainSites(List<Vector3> p)
        {
            mtnSites.Clear(); mtnGrid.Clear(); mtnGridDir.Clear(); mtnCps.Clear();
            int n = p.Count;
            float[] fr = { 0.06f, 0.27f, 0.43f, 0.6f, 0.79f };
            int[] kind = { SiteDrift, SiteCamp, SiteLake, SiteCabin, SiteView };
            float[] rad = { 38f, 22f, 19f, 16f, 13f };
            string[] nm = { "Dağ Drift Parkı", "Kamp Alanı", "Gölet", "Dağ Kulübesi", "Seyir Noktası" };
            for (int s = 0; s < fr.Length; s++)
            {
                float R = rad[s];
                bool lake = kind[s] == SiteLake;
                float off = lake ? R + 44f : R + 11f;
                float bestCost = 1e9f; MtnSite best = new MtnSite();
                for (int k = 0; k < 15; k++)
                {
                    float f = fr[s] + ((k + 1) / 2) * 0.012f * (k % 2 == 0 ? 1f : -1f);
                    int i = Mathf.Clamp(Mathf.RoundToInt(f * (n - 1)), 25, n - 26);
                    Vector3 side = SideOf(p, i, false);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 fwd = side * sd;
                        Vector3 c = p[i] + fwd * off;
                        if (c.x < TER_X0 + R + 30f || c.x > TER_X1 - R - 30f || c.z < 760f || c.z > TER_Z1 - R - 30f) continue;
                        // yolun baska kisimlarina ve diger yerlere carpmasin
                        bool bad = false;
                        for (int j = 0; j < n && !bad; j += 2)
                        {
                            float d = Util.FlatDist(p[j], c);
                            if (Mathf.Abs(j - i) > 45 ? d < R + 48f : d < off - 2f) bad = true;
                        }
                        if (bad) continue;
                        foreach (MtnSite o in mtnSites) if (Util.FlatDist(o.c, c) < o.r + R + 40f) { bad = true; break; }
                        if (bad) continue;
                        // arazi farki (dev duvar olusmasin)
                        float cost = 0f, minH = 1e9f;
                        for (int a = 0; a < 8; a++)
                        {
                            float ang = a * Mathf.PI / 4f;
                            Vector3 q = c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (R + 8f);
                            float h = RawGround(q.x, q.z);
                            minH = Mathf.Min(minH, h);
                            cost = Mathf.Max(cost, Mathf.Abs(h - p[i].y));
                        }
                        if (lake) cost = Mathf.Abs(minH - p[i].y) * 0.3f + (minH < 8f ? 100f : 0f);
                        if (cost < bestCost)
                        {
                            bestCost = cost;
                            best = new MtnSite { name = nm[s], kind = kind[s], roadIdx = i, c = c, fwd = fwd, r = R, y = lake ? minH - 2.4f : p[i].y - 0.12f };
                        }
                    }
                }
                if (bestCost > (kind[s] == SiteDrift ? 40f : 30f)) continue;
                mtnSites.Add(best);
                Pad(best.c, best.r, 26f, best.y);
            }

            // Dag Yarisi: baslangic izgarasi (yolun basi), kontrol noktalari, bitis (yolun sonu)
            float[] sd2 = new float[n];
            for (int i = 1; i < n; i++) sd2[i] = sd2[i - 1] + Util.FlatDist(p[i - 1], p[i]);
            float[] rows = { 52f, 42f, 32f, 22f };
            for (int r = 0; r < rows.Length; r++)
            {
                int i = 0; while (i < n - 1 && sd2[i] < rows[r]) i++;
                Vector3 f = Util.Flat(p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized;
                Vector3 rt = new Vector3(f.z, 0f, -f.x);
                for (int c = 0; c < 2; c++)
                {
                    mtnGrid.Add(p[i] + rt * (c == 0 ? -2.5f : 2.5f) + Vector3.up * 0.6f);
                    mtnGridDir.Add(f);
                }
            }
            int cnt = 12;
            for (int c = 1; c <= cnt; c++)
            {
                float want = sd2[n - 1] * c / cnt;
                int i = 0; while (i < n - 1 && sd2[i] < want) i++;
                mtnCps.Add(c == cnt ? p[n - 6] : p[i]);
            }
        }

        static float RawGround(float x, float z)
        {
            if (ter == null) return 0f;
            return GroundHeight(x, z);
        }

        /// <summary>Arazi izgarasinda daire bicimli duz alan (kenarlari yumusak).</summary>
        static void Pad(Vector3 c, float R, float blend, float y)
        {
            float rr = R + blend;
            int x0 = Mathf.Max(0, (int)((c.x - rr - TER_X0) / TER_STEP)), x1 = Mathf.Min(terW - 1, (int)((c.x + rr - TER_X0) / TER_STEP) + 1);
            int z0 = Mathf.Max(0, (int)((c.z - rr - TER_Z0) / TER_STEP)), z1 = Mathf.Min(terH - 1, (int)((c.z + rr - TER_Z0) / TER_STEP) + 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float wx = TER_X0 + x * TER_STEP, wz = TER_Z0 + z * TER_STEP;
                    float d = Mathf.Sqrt((wx - c.x) * (wx - c.x) + (wz - c.z) * (wz - c.z));
                    if (d >= rr) continue;
                    int k = z * terW + x;
                    if (d <= R) ter[k] = y;
                    else ter[k] = Mathf.Lerp(y, ter[k], Mathf.SmoothStep(0f, 1f, (d - R) / blend));
                }
        }

        // ---------------------------------------------------------------- yapilar (arazi mesh'i kurulduktan SONRA)
        static void Tri(MeshBuilder mb, int sub, Vector3 a, Vector3 b, Vector3 c)
        {
            int s = mb.v.Count;
            Vector3 nn = Vector3.Cross(b - a, c - a).normalized;
            mb.v.Add(a); mb.v.Add(b); mb.v.Add(c);
            mb.n.Add(nn); mb.n.Add(nn); mb.n.Add(nn);
            mb.uv.Add(new Vector2(0, 0)); mb.uv.Add(new Vector2(1, 0)); mb.uv.Add(new Vector2(1, 1));
            List<int> t = mb.subs[sub];
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
        }

        /// <summary>Kama rampa: o baslangic (zemin), f ileri, L uzunluk, H yukseklik, W genislik.</summary>
        static void Wedge(MeshBuilder mb, int sub, int sideSub, Vector3 o, Vector3 f, float L, float H, float W)
        {
            Vector3 rt = new Vector3(f.z, 0f, -f.x) * (W * 0.5f), up = Vector3.up * H, e = f * L;
            Vector3 a0 = o - rt, a1 = o + rt, b0 = o + e - rt, b1 = o + e + rt, t0 = b0 + up, t1 = b1 + up;
            float u = L / 4f;
            mb.Quad(sub, a0, t0, t1, a1, new Vector2(0, 0), new Vector2(0, u), new Vector2(1, u), new Vector2(1, 0));
            mb.Quad(sideSub, b1, t1, t0, b0, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            Tri(mb, sideSub, a0, b0, t0);
            Tri(mb, sideSub, a1, t1, b1);
        }

        /// <summary>Ucgen prizma (cadir / cati): merkez taban, f uzun eksen.</summary>
        static void Prism(MeshBuilder mb, int sub, int endSub, Vector3 c, Vector3 f, float L, float W, float H)
        {
            Vector3 rt = new Vector3(f.z, 0f, -f.x) * (W * 0.5f), e = f * (L * 0.5f), up = Vector3.up * H;
            Vector3 l0 = c - e - rt, l1 = c + e - rt, r0 = c - e + rt, r1 = c + e + rt, k0 = c - e + up, k1 = c + e + up;
            mb.Quad(sub, l0, k0, k1, l1, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            mb.Quad(sub, r1, k1, k0, r0, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            Tri(mb, endSub, r0, k0, l0);
            Tri(mb, endSub, l1, k1, r1);
        }

        float G(float x, float z) { return GroundHeight(x, z); }
        Vector3 OnG(Vector3 p) { p.y = GroundHeight(p.x, p.z); return p; }

        void BuildMountainSites(List<Vector3> p)
        {
            if (mtnSites.Count == 0) return;
            Transform st = Static();
            Material[] bm = BlockMats();
            MeshBuilder mb = new MeshBuilder(17);       // gorsel
            MeshBuilder col = new MeshBuilder(1);       // rampa carpisma
            GameObject go = new GameObject("dag_yerleri");
            go.transform.SetParent(st, false);
            GameObject conePrefab = Resources.Load<GameObject>("Cars/yol_konisi");
            GameObject cones = new GameObject("dag_konileri");
            cones.transform.SetParent(root, false);
            Material wood = Mats.Color(new Color(0.45f, 0.3f, 0.18f));
            Material darkWood = Mats.Color(new Color(0.3f, 0.2f, 0.12f));
            Material tentA = Mats.Color(new Color(0.85f, 0.35f, 0.15f));
            Material tentB = Mats.Color(new Color(0.2f, 0.55f, 0.35f));
            Material fire = Mats.Emit(new Color(1f, 0.55f, 0.15f), 2.2f);
            Material water = Mats.Color(new Color(0.14f, 0.4f, 0.55f), 0.1f, 0.9f);
            Material sign = Mats.Color(new Color(0.95f, 0.75f, 0.15f));
            MeshBuilder ex = new MeshBuilder(7);        // 0 tahta, 1 koyu tahta, 2 cadir A, 3 cadir B, 4 ates, 5 su, 6 tabela
            Material[] exm = { wood, darkWood, tentA, tentB, fire, water, sign };

            foreach (MtnSite s in mtnSites)
            {
                Vector3 c = s.c, f = s.fwd, rt = new Vector3(f.z, 0f, -f.x);
                // yol tarafinda tabela (iki direk + pano)
                Vector3 sp = OnG(c - f * (s.r - 2f) + rt * (s.r * 0.45f));
                if (s.kind == SiteLake) sp = OnG(p[s.roadIdx] + f * 9f);
                mb.Box(sp - rt * 1.6f + new Vector3(-0.08f, 0f, -0.08f), sp - rt * 1.6f + new Vector3(0.08f, 3.2f, 0.08f), 14, 14, 1, 1, 1);
                mb.Box(sp + rt * 1.6f + new Vector3(-0.08f, 0f, -0.08f), sp + rt * 1.6f + new Vector3(0.08f, 3.2f, 0.08f), 14, 14, 1, 1, 1);
                ex.AddMesh(MeshCube(), Matrix4x4.TRS(sp + Vector3.up * 2.7f, Quaternion.LookRotation(f), new Vector3(3.8f, 1.1f, 0.12f)), 6);

                switch (s.kind)
                {
                    case SiteDrift:
                        {
                            // asfalt zemin: arazinin duz hucrelerini takip eden mesh
                            DriftSurface(mb, c, s.r - 1f);
                            // ortada drift dairesi (koni halkasi) + slalom
                            Vector3 dc = c + f * 6f;
                            for (int k = 0; k < 18; k++)
                            {
                                float a = k * Mathf.PI * 2f / 18f;
                                Cone(cones.transform, conePrefab, OnG(dc + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 11f));
                            }
                            for (int k = 0; k < 7; k++) Cone(cones.transform, conePrefab, OnG(c - f * 18f + rt * (-18f + k * 6f)));
                            // iki rampa: kucuk ve buyuk
                            Vector3 r1 = OnG(c + rt * 24f - f * 10f), r2 = OnG(c - rt * 24f - f * 14f);
                            Wedge(mb, 3, 14, r1, f, 10f, 1.8f, 6f);
                            Wedge(col, 0, 0, r1, f, 10f, 1.8f, 6f);
                            Wedge(mb, 3, 14, r2, f, 16f, 3.8f, 7f);
                            Wedge(col, 0, 0, r2, f, 16f, 3.8f, 7f);
                            cashSpots.Add(r2 + f * 15f + Vector3.up * 4.6f);
                            cashSpots.Add(OnG(dc) + Vector3.up * 0.7f);
                            // aydinlatma direkleri
                            for (int k = 0; k < 4; k++)
                            {
                                Vector3 lp = OnG(c + (k < 2 ? rt : -rt) * (s.r - 3f) + (k % 2 == 0 ? f : -f) * (s.r * 0.5f));
                                mb.Box(lp + new Vector3(-0.12f, 0f, -0.12f), lp + new Vector3(0.12f, 8f, 0.12f), 14, 14, 1, 1, 1);
                                ex.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(lp + Vector3.up * 8.1f, Quaternion.identity, Vector3.one * 0.7f), 4);
                            }
                            AddPark(c - f * (s.r - 7f) + rt * 10f, f);
                            AddPark(c - f * (s.r - 7f) + rt * 14f, f);
                            break;
                        }
                    case SiteCamp:
                        {
                            Vector3[] tents = { c + f * 8f + rt * 7f, c + f * 10f - rt * 4f, c + f * 2f - rt * 11f };
                            for (int k = 0; k < tents.Length; k++)
                            {
                                Vector3 tp = OnG(tents[k]);
                                Vector3 tf = Quaternion.Euler(0, 25f * (k - 1), 0) * f;
                                Prism(ex, k % 2 == 0 ? 2 : 3, k % 2 == 0 ? 2 : 3, tp - Vector3.up * 0.05f, tf, 3.4f, 2.8f, 1.9f);
                            }
                            cashSpots.Add(OnG(tents[1]) + Vector3.up * 0.6f);
                            // kamp atesi: kutuklar + alev
                            Vector3 fp = OnG(c + f * 2f);
                            for (int k = 0; k < 4; k++)
                                ex.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(fp + Vector3.up * 0.15f, Quaternion.Euler(0, k * 45f, 90f), new Vector3(0.22f, 0.7f, 0.22f)), 1);
                            ex.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(fp + Vector3.up * 0.55f, Quaternion.identity, new Vector3(0.7f, 1.1f, 0.7f)), 4);
                            // kutuk oturaklar
                            for (int k = 0; k < 4; k++)
                            {
                                float a = k * Mathf.PI / 2f + 0.4f;
                                Vector3 lp = OnG(fp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.6f);
                                ex.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(lp + Vector3.up * 0.25f, Quaternion.Euler(0, a * Mathf.Rad2Deg, 90f), new Vector3(0.35f, 0.9f, 0.35f)), 0);
                            }
                            // piknik masalari
                            for (int k = 0; k < 2; k++)
                            {
                                Vector3 tp = OnG(c - f * 4f + rt * (8f + k * 6f));
                                PicnicTable(ex, tp, f);
                            }
                            AddPark(c - f * (s.r - 6f) - rt * 6f, f);
                            AddPark(c - f * (s.r - 6f) - rt * 10f, f);
                            break;
                        }
                    case SiteLake:
                        {
                            float wy = s.y + 1.6f;
                            int seg = 28;
                            for (int k = 0; k < seg; k++)
                            {
                                float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                                Vector3 q0 = c + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (s.r + 3f);
                                Vector3 q1 = c + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (s.r + 3f);
                                q0.y = q1.y = wy;
                                Tri(ex, 5, new Vector3(c.x, wy, c.z), q1, q0);
                            }
                            // iskele (yol tarafindan suya)
                            Vector3 pa = OnG(c - f * (s.r + 9f)), pb = c - f * (s.r - 8f);
                            pb.y = wy + 0.5f;
                            Vector3 pm = (pa + pb) * 0.5f;
                            ex.AddMesh(MeshCube(), Matrix4x4.TRS(new Vector3(pm.x, wy + 0.35f, pm.z), Quaternion.LookRotation(f), new Vector3(2.4f, 0.25f, Util.FlatDist(pa, pb))), 0);
                            GameObject pier = new GameObject("golet_iskele");
                            pier.transform.SetParent(go.transform, false);
                            pier.transform.SetPositionAndRotation(new Vector3(pm.x, wy + 0.35f, pm.z), Quaternion.LookRotation(f));
                            BoxCollider pbc = pier.AddComponent<BoxCollider>();
                            pbc.size = new Vector3(2.4f, 0.25f, Util.FlatDist(pa, pb));
                            cashSpots.Add(new Vector3(pb.x, wy + 1.2f, pb.z));
                            break;
                        }
                    case SiteCabin:
                        {
                            Vector3 hc = OnG(c + f * 3f);
                            float w = 7f, d = 5.5f, h = 3.2f;
                            Quaternion q = Quaternion.LookRotation(f);
                            ex.AddMesh(MeshCube(), Matrix4x4.TRS(hc + Vector3.up * (h * 0.5f - 0.3f), q, new Vector3(w, h + 0.6f, d)), 0);
                            Prism(ex, 1, 0, hc + Vector3.up * (h - 0.3f), rt, w + 1.2f, d + 1.4f, 2.2f);
                            ex.AddMesh(MeshCube(), Matrix4x4.TRS(hc + rt * 2f + Vector3.up * (h + 1.6f), q, new Vector3(0.7f, 2.2f, 0.7f)), 1);
                            ex.AddMesh(MeshCube(), Matrix4x4.TRS(hc - f * (d * 0.5f + 0.02f) + Vector3.up * 1.0f, q, new Vector3(1.1f, 2.0f, 0.06f)), 1);
                            // veranda
                            ex.AddMesh(MeshCube(), Matrix4x4.TRS(hc - f * (d * 0.5f + 1.2f) + Vector3.up * 0.1f, q, new Vector3(w, 0.2f, 2.4f)), 1);
                            GameObject cab = new GameObject("dag_kulubesi");
                            cab.transform.SetParent(go.transform, false);
                            cab.transform.SetPositionAndRotation(hc + Vector3.up * (h * 0.5f - 0.3f), q);
                            cab.AddComponent<BoxCollider>().size = new Vector3(w, h + 0.6f, d);
                            buildingRects.Add(Rect.MinMaxRect(hc.x - 4.5f, hc.z - 4.5f, hc.x + 4.5f, hc.z + 4.5f));
                            cashSpots.Add(hc - f * (d * 0.5f + 1.2f) + Vector3.up * 0.9f);
                            // odun yigini + cit
                            for (int k = 0; k < 5; k++)
                                ex.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(OnG(hc - rt * 5f + f * (k * 0.45f - 1f)) + Vector3.up * (0.25f + (k % 2) * 0.4f), Quaternion.Euler(0, 0, 90f) * Quaternion.LookRotation(rt), new Vector3(0.35f, 0.9f, 0.35f)), 0);
                            for (int k = -4; k <= 4; k++)
                            {
                                Vector3 fpst = OnG(c + f * (s.r - 2f) + rt * (k * 3f));
                                ex.AddMesh(MeshCube(), Matrix4x4.TRS(fpst + Vector3.up * 0.6f, q, new Vector3(0.15f, 1.2f, 0.15f)), 1);
                                if (k < 4) ex.AddMesh(MeshCube(), Matrix4x4.TRS(OnG(c + f * (s.r - 2f) + rt * (k * 3f + 1.5f)) + Vector3.up * 0.9f, Quaternion.LookRotation(rt), new Vector3(0.08f, 0.12f, 3f)), 0);
                            }
                            AddPark(c - f * (s.r - 5f) + rt * 5f, f);
                            break;
                        }
                    case SiteView:
                        {
                            // korkuluk (vadi tarafinda yay), banklar, durbun
                            for (int k = -5; k <= 5; k++)
                            {
                                float a = k * 0.16f;
                                Vector3 rp = OnG(c + (Quaternion.Euler(0, a * Mathf.Rad2Deg, 0) * f) * (s.r - 1.5f));
                                mb.Box(rp + new Vector3(-0.06f, 0f, -0.06f), rp + new Vector3(0.06f, 1.1f, 0.06f), 14, 14, 1, 1, 1);
                            }
                            Vector3 ra = OnG(c + (Quaternion.Euler(0, -46f, 0) * f) * (s.r - 1.5f)), rb = OnG(c + (Quaternion.Euler(0, 46f, 0) * f) * (s.r - 1.5f));
                            for (int k = -5; k < 5; k++)
                            {
                                Vector3 u0 = OnG(c + (Quaternion.Euler(0, k * 9.2f, 0) * f) * (s.r - 1.5f)), u1 = OnG(c + (Quaternion.Euler(0, (k + 1) * 9.2f, 0) * f) * (s.r - 1.5f));
                                Vector3 um = (u0 + u1) * 0.5f;
                                mb.AddMesh(MeshCube(), Matrix4x4.TRS(um + Vector3.up * 1.05f, Quaternion.LookRotation(Util.Flat(u1 - u0)), new Vector3(0.1f, 0.1f, Util.FlatDist(u0, u1))), 14);
                            }
                            GameObject rail = new GameObject("seyir_korkuluk");
                            rail.transform.SetParent(go.transform, false);
                            rail.transform.SetPositionAndRotation(OnG(c + f * (s.r - 1.5f)) + Vector3.up * 0.6f, Quaternion.LookRotation(rt));
                            rail.AddComponent<BoxCollider>().size = new Vector3(0.3f, 1.2f, Util.FlatDist(ra, rb) + 4f);
                            for (int k = 0; k < 2; k++) Bench(ex, OnG(c + f * (s.r - 5f) + rt * (k == 0 ? -4f : 4f)), -f);
                            Vector3 tp = OnG(c + f * (s.r - 3f));
                            mb.Box(tp + new Vector3(-0.07f, 0f, -0.07f), tp + new Vector3(0.07f, 1.2f, 0.07f), 14, 14, 1, 1, 1);
                            ex.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(tp + Vector3.up * 1.35f, Quaternion.LookRotation(f) * Quaternion.Euler(90f, 0, 0), new Vector3(0.18f, 0.35f, 0.18f)), 1);
                            cashSpots.Add(tp + Vector3.up * 1.9f);
                            AddPark(c - f * (s.r - 5f) - rt * 4f, f);
                            break;
                        }
                }
            }
            mb.Attach(go, bm);
            ex.Make("dag_yerleri_detay", st, exm);
            if (col.v.Count > 0)
            {
                GameObject rg = new GameObject("dag_rampalari_col");
                rg.transform.SetParent(root, false);
                rg.AddComponent<MeshCollider>().sharedMesh = col.Build("dag_rampalari_col");
            }

            // dagin her yerine saklanmis paralar (yoldan uzak, agaclarin arasinda)
            int added = 0;
            for (int k = 0; k < 200 && added < 8; k++)
            {
                float wx = Rf(TER_X0 + 80f, TER_X1 - 80f), wz = Rf(820f, 1300f);
                float h = G(wx, wz);
                if (h < 25f || h > 170f || NearPath(p, wx, wz, 30f) || InSite(wx, wz, 10f)) continue;
                cashSpots.Add(new Vector3(wx, h + 0.7f, wz));
                added++;
            }
        }

        void AddPark(Vector3 q, Vector3 f)
        {
            q = OnG(q);
            parkSpots.Add(q + Vector3.up * 0.05f);
            parkYaw.Add(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
        }

        static Mesh cube;
        static Mesh MeshCube()
        {
            if (cube != null) return cube;
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube = g.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(g);
            return cube;
        }

        void DriftSurface(MeshBuilder mb, Vector3 c, float R)
        {
            int x0 = Mathf.Max(0, (int)((c.x - R - TER_X0) / TER_STEP)), x1 = Mathf.Min(terW - 2, (int)((c.x + R - TER_X0) / TER_STEP) + 1);
            int z0 = Mathf.Max(0, (int)((c.z - R - TER_Z0) / TER_STEP)), z1 = Mathf.Min(terH - 2, (int)((c.z + R - TER_Z0) / TER_STEP) + 1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float ax = TER_X0 + x * TER_STEP, az = TER_Z0 + z * TER_STEP, bx = ax + TER_STEP, bz = az + TER_STEP;
                    bool inside = true;
                    foreach (Vector2 q in new[] { new Vector2(ax, az), new Vector2(bx, az), new Vector2(ax, bz), new Vector2(bx, bz) })
                        if ((q - new Vector2(c.x, c.z)).sqrMagnitude > R * R) { inside = false; break; }
                    if (!inside) continue;
                    float h00 = ter[z * terW + x], h10 = ter[z * terW + x + 1], h01 = ter[(z + 1) * terW + x], h11 = ter[(z + 1) * terW + x + 1];
                    const float lift = 0.12f;
                    mb.Quad(3, new Vector3(ax, h00 + lift, az), new Vector3(ax, h01 + lift, bz), new Vector3(bx, h11 + lift, bz), new Vector3(bx, h10 + lift, az),
                        new Vector2(ax / 7f, az / 7f), new Vector2(ax / 7f, bz / 7f), new Vector2(bx / 7f, bz / 7f), new Vector2(bx / 7f, az / 7f));
                }
        }

        static void PicnicTable(MeshBuilder ex, Vector3 p, Vector3 f)
        {
            Quaternion q = Quaternion.LookRotation(f);
            Vector3 rt = new Vector3(f.z, 0f, -f.x);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.75f, q, new Vector3(1.8f, 0.08f, 0.8f)), 0);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.45f + f * 0.75f, q, new Vector3(1.8f, 0.06f, 0.3f)), 0);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.45f - f * 0.75f, q, new Vector3(1.8f, 0.06f, 0.3f)), 0);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.37f + rt * 0.7f, q, new Vector3(0.08f, 0.75f, 1.6f)), 1);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.37f - rt * 0.7f, q, new Vector3(0.08f, 0.75f, 1.6f)), 1);
        }

        static void Bench(MeshBuilder ex, Vector3 p, Vector3 face)
        {
            Quaternion q = Quaternion.LookRotation(face);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.45f, q, new Vector3(1.8f, 0.08f, 0.45f)), 0);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.75f - face * 0.22f, q, new Vector3(1.8f, 0.45f, 0.06f)), 0);
            ex.AddMesh(MeshCube(), Matrix4x4.TRS(p + Vector3.up * 0.22f, q, new Vector3(1.6f, 0.45f, 0.35f)), 1);
        }
    }
}
