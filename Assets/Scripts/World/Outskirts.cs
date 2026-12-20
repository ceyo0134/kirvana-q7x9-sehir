using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Sehir disi yol: orta cizgi noktalari (y = yol yuksekligi), yari genislik.</summary>
    public class RoadPath
    {
        public string name;
        public List<Vector3> pts = new List<Vector3>();
        public float halfW;
        public bool loop, highway, track;
    }

    /// <summary>Sehir disi: cevre otobani, sehir cikislari, dag yolu (yukseltili arazi), Liman Kasabasi, yaris pisti.</summary>
    public partial class City
    {
        public const float WORLD = 1380f;          // dunya siniri (duvarlar)
        public const float HW_A = 640f, HW_R = 170f, HW_HALF = 11f;   // otoban: yuvarlak koseli kare
        public const float LINK_HALF = 7f;
        public static readonly List<RoadPath> outRoads = new List<RoadPath>();
        public static RoadPath track, mountain;
        public static readonly Vector3 townCenter = new Vector3(1010f, 0f, 71f);
        public const float TOWN_PITCH = 64f, TOWN_ROAD = 6f;
        public static Vector3 summit;
        public static readonly List<Vector3> trackGrid = new List<Vector3>();
        public static Vector3 trackDir = Vector3.right;
        public static readonly List<Vector3> trackCps = new List<Vector3>();

        // ---------------------------------------------------------------- oto pazari alani (dogu cikisinin kuzeyi): 8 park yeri
        public const int StallCount = 8;
        public const float STALL_W = 5.6f, STALL_D = 9.5f;
        public static readonly Vector3 LotCenter = new Vector3(468f, 0f, 70f);
        public static Vector3 StallCenter(int i) { return new Vector3(LotCenter.x - 3.5f * 6.4f + i * 6.4f, 0f, LotCenter.z + 4f); }
        /// <summary>Arabanin merkezi park yerinin icinde mi (pay: + genis, - dar).</summary>
        public static bool InStall(int i, Vector3 p, float pad)
        {
            Vector3 c = StallCenter(i);
            return Mathf.Abs(p.x - c.x) < STALL_W * 0.5f + pad && Mathf.Abs(p.z - c.z) < STALL_D * 0.5f + pad;
        }
        public static int StallAt(Vector3 p, float pad) { for (int i = 0; i < StallCount; i++) if (InStall(i, p, pad)) return i; return -1; }

        void BuildMarketLot()
        {
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("oto_pazari");
            go.transform.SetParent(Static(), false);
            Vector3 c = LotCenter;
            float x0 = c.x - 30f, x1 = c.x + 30f, z0 = 46f, z1 = c.z + 12f;
            mb.Flat(3, x0, z0, x1, z1, 0.03f, 1f / 7f);
            for (int i = 0; i <= StallCount; i++)
            {
                float x = StallCenter(0).x - 3.2f + i * 6.4f;
                mb.Flat(13, x - 0.08f, c.z + 4f - STALL_D * 0.5f, x + 0.08f, c.z + 4f + STALL_D * 0.5f, 0.045f, 1f);
            }
            mb.Flat(13, StallCenter(0).x - 3.2f, c.z + 4f + STALL_D * 0.5f - 0.16f, StallCenter(StallCount - 1).x + 3.2f, c.z + 4f + STALL_D * 0.5f, 0.045f, 1f);
            // arka cit + tabela direkleri
            mb.Box(new Vector3(x0, 0f, z1 - 0.3f), new Vector3(x1, 1.2f, z1), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(c.x - 10.2f, 0f, z1 - 1.2f), new Vector3(c.x - 9.8f, 7f, z1 - 0.8f), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(c.x + 9.8f, 0f, z1 - 1.2f), new Vector3(c.x + 10.2f, 7f, z1 - 0.8f), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(c.x - 10.6f, 5.2f, z1 - 1.25f), new Vector3(c.x + 10.6f, 7.4f, z1 - 0.75f), 16, 16, 1f, 1f, 1f);
            for (int i = 0; i < StallCount; i++)
            {
                Vector3 s = StallCenter(i);
                mb.Box(new Vector3(s.x - 0.25f, 0f, s.z + STALL_D * 0.5f + 0.2f), new Vector3(s.x + 0.25f, 0.9f, s.z + STALL_D * 0.5f + 0.5f), 1, 0, 1f, 1f, 1f);
            }
            mb.Attach(go, BlockMats());
            BoxCollider f = go.AddComponent<BoxCollider>();
            f.center = new Vector3(c.x, 0.6f, z1 - 0.15f); f.size = new Vector3(60f, 1.2f, 0.3f);
        }

        // sehir cikislari: kenar (0 +z, 1 -z, 2 +x, 3 -x) ve kenar boyunca konum
        public static readonly int[] exitSide = { 2, 3, 0, 1 };
        public static readonly float[] exitT = { 39f, -39f, -39f, 39f };
        public static bool InExit(int side, float t, float margin)
        {
            for (int i = 0; i < 4; i++) if (exitSide[i] == side && Mathf.Abs(t - exitT[i]) < LINK_HALF + margin) return true;
            return false;
        }

        // ---------------------------------------------------------------- arazi (dag) yukseklik alani
        const float TER_X0 = WORLD_W, TER_X1 = 1380f, TER_Z0 = 664f, TER_Z1 = 1380f, TER_STEP = 8f;
        static float[] ter;
        static int terW, terH;

        static float RawHeight(float x, float z)
        {
            float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(690f, 960f, z));
            if (m <= 0f) return -0.25f;
            float n = Mathf.PerlinNoise(x * 0.0021f + 13.1f, z * 0.0021f + 7.7f) * 0.65f + Mathf.PerlinNoise(x * 0.0063f + 3.3f, z * 0.0063f + 1.9f) * 0.35f;
            float back = Mathf.InverseLerp(1150f, 1380f, z) * 70f;          // arkada daha yuksek siradaglar
            return m * (35f + n * 120f + back) - 0.25f * (1f - m);
        }

        /// <summary>Zemin yuksekligi (dag arazisi disinda 0).</summary>
        public static float GroundHeight(float x, float z)
        {
            if (ter == null || z < TER_Z0 || z > TER_Z1 || x < TER_X0 || x > TER_X1) return 0f;
            float fx = (x - TER_X0) / TER_STEP, fz = (z - TER_Z0) / TER_STEP;
            int ix = Mathf.Clamp((int)fx, 0, terW - 2), iz = Mathf.Clamp((int)fz, 0, terH - 2);
            float tx = fx - ix, tz = fz - iz;
            float a = ter[iz * terW + ix], b = ter[iz * terW + ix + 1], c = ter[(iz + 1) * terW + ix], d = ter[(iz + 1) * terW + ix + 1];
            return Mathf.Max(0f, Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz));
        }

        // ---------------------------------------------------------------- yol geometrisi yardimcilari
        static List<Vector3> CatmullRom(List<Vector3> cp, bool loop, float step)
        {
            List<Vector3> o = new List<Vector3>();
            int n = cp.Count;
            int segs = loop ? n : n - 1;
            for (int s = 0; s < segs; s++)
            {
                Vector3 p0 = cp[loop ? (s - 1 + n) % n : Mathf.Max(0, s - 1)], p1 = cp[s], p2 = cp[(s + 1) % n], p3 = cp[loop ? (s + 2) % n : Mathf.Min(n - 1, s + 2)];
                int k = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / step));
                for (int i = 0; i < k; i++)
                {
                    float t = i / (float)k, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            if (!loop) o.Add(cp[n - 1]);
            return o;
        }

        static List<Vector3> Line(Vector3 a, Vector3 b, float step)
        {
            List<Vector3> o = new List<Vector3>();
            int k = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / step));
            for (int i = 0; i <= k; i++) o.Add(Vector3.Lerp(a, b, i / (float)k));
            return o;
        }

        static List<Vector3> HighwayLoop(float step)
        {
            List<Vector3> o = new List<Vector3>();
            float a = HW_A, r = HW_R, s = a - r;
            Vector3[] cen = { new Vector3(s, 0, s), new Vector3(-s, 0, s), new Vector3(-s, 0, -s), new Vector3(s, 0, -s) };
            for (int c = 0; c < 4; c++)
            {
                float a0 = c * 90f;
                // kose yayi
                int k = Mathf.CeilToInt(Mathf.PI * 0.5f * r / step);
                for (int i = 0; i < k; i++)
                {
                    float ang = (a0 + 90f * i / k) * Mathf.Deg2Rad;
                    o.Add(cen[c] + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r);
                }
                // sonraki koseye duz
                float ae = (a0 + 90f) * Mathf.Deg2Rad;
                Vector3 p0 = cen[c] + new Vector3(Mathf.Cos(ae), 0, Mathf.Sin(ae)) * r;
                Vector3 p1 = cen[(c + 1) % 4] + new Vector3(Mathf.Cos(ae), 0, Mathf.Sin(ae)) * r;
                int m = Mathf.CeilToInt(Vector3.Distance(p0, p1) / step);
                for (int i = 0; i < m; i++) o.Add(Vector3.Lerp(p0, p1, i / (float)m));
            }
            return o;
        }

        static Vector3 SideOf(List<Vector3> p, int i, bool loop)
        {
            int n = p.Count;
            Vector3 a = p[loop ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], b = p[loop ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
            Vector3 f = Util.Flat(b - a);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
            f.Normalize();
            return new Vector3(f.z, 0f, -f.x);   // sag
        }

        /// <summary>Yol boyunca serit: yanal a..b (sag pozitif), y ekstra yukseklik, kesikli ise dash/gap metre.</summary>
        static void Strip(MeshBuilder mb, int sub, List<Vector3> p, bool loop, float a, float b, float lift, float uScale, float dash = 0f, float gap = 0f)
        {
            int n = p.Count, segs = loop ? n : n - 1;
            float dist = 0f;
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n;
                float L = Util.FlatDist(p[i], p[j]);
                float d0 = dist;
                dist += L;
                if (dash > 0f && Mathf.Repeat(d0, dash + gap) > dash) continue;
                Vector3 ri = SideOf(p, i, loop), rj = SideOf(p, j, loop);
                Vector3 up = Vector3.up * lift;
                mb.Quad(sub, p[i] + ri * a + up, p[j] + rj * a + up, p[j] + rj * b + up, p[i] + ri * b + up,
                    new Vector2(d0 * uScale, 0f), new Vector2(dist * uScale, 0f), new Vector2(dist * uScale, 1f), new Vector2(d0 * uScale, 1f));
            }
        }

        /// <summary>Yol boyunca dikey duvar/korkuluk (iki yuzlu).</summary>
        static void Rail(MeshBuilder mb, int sub, List<Vector3> p, bool loop, float off, float y0, float y1)
        {
            int n = p.Count, segs = loop ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % n;
                Vector3 a = p[i] + SideOf(p, i, loop) * off, b = p[j] + SideOf(p, j, loop) * off;
                Vector3 a0 = a + Vector3.up * y0, a1 = a + Vector3.up * y1, b0 = b + Vector3.up * y0, b1 = b + Vector3.up * y1;
                mb.Quad(sub, a0, a1, b1, b0, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                mb.Quad(sub, b0, b1, a1, a0, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }
        }

        RoadPath AddRoad(string name, List<Vector3> pts, float halfW, bool loop)
        {
            RoadPath r = new RoadPath { name = name, pts = pts, halfW = halfW, loop = loop };
            outRoads.Add(r);
            return r;
        }

        // ---------------------------------------------------------------- kurulum
        void BuildOutskirts()
        {
            outRoads.Clear();
            trackGrid.Clear();
            trackCps.Clear();
            // 1) yol aglari
            RoadPath hw = AddRoad("Çevre Otobanı", HighwayLoop(6f), HW_HALF, true);
            hw.highway = true;
            float cityEdge = R(N) + ROAD_HALF, hwIn = HW_A - HW_HALF + 0.5f, hwOut = HW_A + HW_HALF - 0.5f;
            AddRoad("Doğu bağlantısı", Line(new Vector3(cityEdge, 0, 39f), new Vector3(hwIn, 0, 39f), 6f), LINK_HALF, false);
            AddRoad("Batı bağlantısı", Line(new Vector3(-cityEdge, 0, -39f), new Vector3(-hwIn, 0, -39f), 6f), LINK_HALF, false);
            AddRoad("Kuzey bağlantısı", Line(new Vector3(-39f, 0, cityEdge), new Vector3(-39f, 0, hwIn), 6f), LINK_HALF, false);
            AddRoad("Güney bağlantısı", Line(new Vector3(39f, 0, -cityEdge), new Vector3(39f, 0, -hwIn), 6f), LINK_HALF, false);
            float townW = townCenter.x - 1.5f * TOWN_PITCH - TOWN_ROAD;
            AddRoad("Liman yolu", Line(new Vector3(hwOut, 0, 39f), new Vector3(townW, 0, 39f), 6f), LINK_HALF, false);
            AddRoad("Pist yolu", Line(new Vector3(39f, 0, -hwOut), new Vector3(39f, 0, -792f), 6f), LINK_HALF, false);
            AddCoastRoads();
            AddGenisRoads(hwOut);

            // 2) dag arazisi + dag yolu
            BuildMountain(hwOut);

            // 3) yaris pisti
            List<Vector3> tcp = new List<Vector3> {
                new Vector3(-300, 0, -800), new Vector3(300, 0, -800), new Vector3(410, 0, -835), new Vector3(440, 0, -925), new Vector3(380, 0, -1000),
                new Vector3(250, 0, -1025), new Vector3(200, 0, -1105), new Vector3(300, 0, -1180), new Vector3(250, 0, -1265), new Vector3(0, 0, -1285),
                new Vector3(-210, 0, -1235), new Vector3(-255, 0, -1130), new Vector3(-150, 0, -1065), new Vector3(-260, 0, -995), new Vector3(-420, 0, -965), new Vector3(-440, 0, -860) };
            track = AddRoad("Ceyo Ring", CatmullRom(tcp, true, 4f), 9f, true);
            track.track = true;
            // baslangic izgarasi: ust duzluk, +x yonune; cizgi x = -120
            trackDir = Vector3.right;
            // izgara: yan yana iki sira (sol/sag), siralar arasi 10 m
            for (int k = 0; k < 8; k++)
                trackGrid.Add(new Vector3(-132f - 10f * (k / 2), 0.6f, -800f + (k % 2 == 0 ? 3.6f : -3.6f)));
            {
                // kontrol noktalari: cizgiden sonra pist boyunca esit aralik, son nokta bitis cizgisi
                List<Vector3> tp = track.pts;
                int start = 0; float best = 1e9f;
                for (int i = 0; i < tp.Count; i++) { float d = (tp[i] - new Vector3(-120f, 0, -800f)).sqrMagnitude; if (d < best) { best = d; start = i; } }
                int cnt = 10;
                for (int c = 1; c <= cnt; c++) trackCps.Add(tp[(start + c * tp.Count / cnt) % tp.Count]);
            }

            // 4) yol meshleri
            MeshBuilder mb = new MeshBuilder(8);  // 0 asfalt, 1 beyaz, 2 sari, 3 bordur kirmizi, 4 bordur beyaz, 5 korkuluk, 6 pist asfalt, 7 beton
            MeshBuilder col = new MeshBuilder(1);
            foreach (RoadPath r in outRoads)
            {
                bool onTer = r == mountain;
                int surf = r.track ? 6 : 0;
                Strip(mb, surf, r.pts, r.loop, -r.halfW, r.halfW, 0.02f, 1f / 14f);
                if (onTer) Strip(col, 0, r.pts, r.loop, -r.halfW - 1.5f, r.halfW + 1.5f, 0.0f, 1f);
                if (r.highway)
                {
                    Strip(mb, 2, r.pts, r.loop, -0.3f, -0.15f, 0.035f, 1f);
                    Strip(mb, 2, r.pts, r.loop, 0.15f, 0.3f, 0.035f, 1f);
                    Strip(mb, 1, r.pts, r.loop, -5.6f, -5.45f, 0.035f, 1f, 3f, 6f);
                    Strip(mb, 1, r.pts, r.loop, 5.45f, 5.6f, 0.035f, 1f, 3f, 6f);
                    Strip(mb, 1, r.pts, r.loop, -r.halfW + 0.4f, -r.halfW + 0.55f, 0.035f, 1f);
                    Strip(mb, 1, r.pts, r.loop, r.halfW - 0.55f, r.halfW - 0.4f, 0.035f, 1f);
                }
                else if (r.track)
                {
                    Strip(mb, 1, r.pts, r.loop, -r.halfW + 0.3f, -r.halfW + 0.55f, 0.035f, 1f);
                    Strip(mb, 1, r.pts, r.loop, r.halfW - 0.55f, r.halfW - 0.3f, 0.035f, 1f);
                    // kerbler (kirmizi-beyaz) her iki kenarda
                    Strip(mb, 3, r.pts, r.loop, -r.halfW - 1.4f, -r.halfW, 0.04f, 1f, 3f, 3f);
                    Strip(mb, 4, ShiftPath(r.pts, 3f), r.loop, -r.halfW - 1.4f, -r.halfW, 0.04f, 1f, 3f, 3f);
                    Strip(mb, 3, r.pts, r.loop, r.halfW, r.halfW + 1.4f, 0.04f, 1f, 3f, 3f);
                    Strip(mb, 4, ShiftPath(r.pts, 3f), r.loop, r.halfW, r.halfW + 1.4f, 0.04f, 1f, 3f, 3f);
                }
                else
                {
                    Strip(mb, 2, r.pts, r.loop, -0.25f, -0.1f, 0.035f, 1f);
                    Strip(mb, 2, r.pts, r.loop, 0.1f, 0.25f, 0.035f, 1f);
                    Strip(mb, 1, r.pts, r.loop, -r.halfW + 0.3f, -r.halfW + 0.45f, 0.035f, 1f);
                    Strip(mb, 1, r.pts, r.loop, r.halfW - 0.45f, r.halfW - 0.3f, 0.035f, 1f);
                }
                if (onTer)
                {
                    // dag yolunda iki yanda korkuluk (yokus basi/sonu haric)
                    List<Vector3> mid = r.pts.GetRange(12, r.pts.Count - 24);
                    Rail(mb, 5, mid, false, -r.halfW - 0.8f, 0.25f, 0.95f);
                    Rail(mb, 5, mid, false, r.halfW + 0.8f, 0.25f, 0.95f);
                    Rail(col, 0, mid, false, -r.halfW - 0.8f, 0f, 1.2f);
                    Rail(col, 0, mid, false, r.halfW + 0.8f, 0f, 1.2f);
                }
            }
            // pist: baslangic/bitis cizgisi (dama), izgara cizgileri
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 2; j++)
                    mb.Flat(((i + j) % 2 == 0) ? 1 : 7, -121f + j * 1f, -809f + i * 3f, -120f + j * 1f, -806f + i * 3f, 0.04f, 1f);
            foreach (Vector3 gp in trackGrid) mb.Flat(1, gp.x + 2.2f, gp.z - 1.4f, gp.x + 2.5f, gp.z + 1.4f, 0.04f, 1f);
            // otoban kavsaklarinda baglanti yolunun cizgileri otobana tasmasin diye kavsak yamasi
            foreach (Vector3 jn in new[] { new Vector3(HW_A, 0, 39f), new Vector3(-HW_A, 0, -39f), new Vector3(-39f, 0, HW_A), new Vector3(39f, 0, -HW_A) })
                mb.Flat(0, jn.x - 12f, jn.z - 12f, jn.x + 12f, jn.z + 12f, 0.045f, 1f / 14f);
            GameObject roads = mb.Make("dis_yollar", Static(), new[] {
                Mats.Tex("asphalt", new Color(0.8f, 0.8f, 0.82f), 0.3f), Mats.Color(new Color(0.93f, 0.93f, 0.9f), 0f, 0.3f), Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f),
                Mats.Color(new Color(0.85f, 0.12f, 0.1f), 0f, 0.3f), Mats.Color(new Color(0.95f, 0.95f, 0.95f), 0f, 0.3f), Mats.Color(new Color(0.7f, 0.72f, 0.74f), 0.6f, 0.5f),
                Mats.Tex("asphalt", new Color(0.55f, 0.55f, 0.58f), 0.35f), Mats.Color(new Color(0.1f, 0.1f, 0.1f), 0f, 0.3f) }, false);
            if (col.v.Count > 0)
            {
                GameObject cg = new GameObject("dag_yolu_col");
                cg.transform.SetParent(root, false);
                MeshCollider mc = cg.AddComponent<MeshCollider>();
                mc.sharedMesh = col.Build("dag_yolu_col");
            }

            // 5) kasaba, pist cevresi, otoban kenari, oto pazari
            BuildMarketLot();
            BuildTown();
            BuildTrackside();
            BuildRoadside(hw);
            BuildExtras();
        }

        static List<Vector3> ShiftPath(List<Vector3> p, float d)
        {
            // kesikli seritlerin kaydirilmis kopyasi (bordur beyazi icin): ilk d metreyi atla
            List<Vector3> o = new List<Vector3>();
            float acc = 0f;
            for (int i = 1; i < p.Count; i++)
            {
                acc += Util.FlatDist(p[i - 1], p[i]);
                if (acc >= d) { o.AddRange(p.GetRange(i, p.Count - i)); o.AddRange(p.GetRange(0, i)); return o; }
            }
            return p;
        }

        // ---------------------------------------------------------------- dag
        void BuildMountain(float hwOut)
        {
            terW = Mathf.RoundToInt((TER_X1 - TER_X0) / TER_STEP) + 1;
            terH = Mathf.RoundToInt((TER_Z1 - TER_Z0) / TER_STEP) + 1;
            ter = new float[terW * terH];
            for (int z = 0; z < terH; z++)
                for (int x = 0; x < terW; x++)
                    ter[z * terW + x] = RawHeight(TER_X0 + x * TER_STEP, TER_Z0 + z * TER_STEP);

            List<Vector3> cp = new List<Vector3> {
                new Vector3(-39, 0, hwOut), new Vector3(-39, 0, 740), new Vector3(-90, 0, 820), new Vector3(-250, 0, 860), new Vector3(-450, 0, 880),
                new Vector3(-600, 0, 950), new Vector3(-565, 0, 1045), new Vector3(-385, 0, 1025), new Vector3(-220, 0, 1065), new Vector3(-200, 0, 1155),
                new Vector3(-330, 0, 1215), new Vector3(-180, 0, 1285), new Vector3(0, 0, 1262), new Vector3(180, 0, 1292), new Vector3(350, 0, 1232),
                new Vector3(300, 0, 1140), new Vector3(150, 0, 1100), new Vector3(220, 0, 1010), new Vector3(420, 0, 1000), new Vector3(560, 0, 940),
                new Vector3(600, 0, 840), new Vector3(500, 0, 765), new Vector3(430, 0, 705), new Vector3(430, 0, hwOut) };
            List<Vector3> p = CatmullRom(cp, false, 4f);
            int n = p.Count;
            // ham yukseklik -> yumusat -> egim siniri (%11) -> uclar 0
            float[] y = new float[n];
            for (int i = 0; i < n; i++) y[i] = Mathf.Max(0f, RawHeight(p[i].x, p[i].z));
            for (int pass = 0; pass < 4; pass++)
            {
                float[] t = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float s = 0f; int c = 0;
                    for (int k = Mathf.Max(0, i - 12); k <= Mathf.Min(n - 1, i + 12); k++) { s += y[k]; c++; }
                    t[i] = s / c;
                }
                y = t;
            }
            const float grade = 0.11f;
            // uclar otoban seviyesinde (0): bastan ve sondan uzakliga gore egim zarfi
            float[] sd = new float[n];
            for (int i = 1; i < n; i++) sd[i] = sd[i - 1] + Util.FlatDist(p[i - 1], p[i]);
            for (int i = 0; i < n; i++) y[i] = Mathf.Clamp(y[i], 0f, Mathf.Min(sd[i], sd[n - 1] - sd[i]) * grade);
            for (int it = 0; it < 3; it++)
            {
                for (int i = 1; i < n; i++) { float ds = Util.FlatDist(p[i - 1], p[i]) * grade; y[i] = Mathf.Clamp(y[i], y[i - 1] - ds, y[i - 1] + ds); }
                for (int i = n - 2; i >= 0; i--) { float ds = Util.FlatDist(p[i + 1], p[i]) * grade; y[i] = Mathf.Clamp(y[i], y[i + 1] - ds, y[i + 1] + ds); }
            }
            int top = 0;
            for (int i = 0; i < n; i++) { p[i] = new Vector3(p[i].x, y[i], p[i].z); if (y[i] > y[top]) top = i; }
            summit = p[top];
            mountain = AddRoad("Dağ yolu", p, 5.5f, false);
            // dag yerleri (drift parki, kamp, golet, kulube, seyir) icin duz alanlar: yol duzlestirmesinden once
            PlanMountainSites(p);

            // araziyi yolun altinda duzlestir (izgara hucrelerine segment dagitarak hizli en yakin arama)
            const float flatR = 5.5f + 9f, blendR = 5.5f + 34f, cell = 40f;
            int cw = Mathf.CeilToInt((TER_X1 - TER_X0) / cell) + 1, ch = Mathf.CeilToInt((TER_Z1 - TER_Z0) / cell) + 1;
            List<int>[] bins = new List<int>[cw * ch];
            for (int i = 0; i < n - 1; i++)
            {
                float x0 = Mathf.Min(p[i].x, p[i + 1].x) - blendR, x1 = Mathf.Max(p[i].x, p[i + 1].x) + blendR;
                float z0 = Mathf.Min(p[i].z, p[i + 1].z) - blendR, z1 = Mathf.Max(p[i].z, p[i + 1].z) + blendR;
                for (int bz = Mathf.Max(0, (int)((z0 - TER_Z0) / cell)); bz <= Mathf.Min(ch - 1, (int)((z1 - TER_Z0) / cell)); bz++)
                    for (int bx = Mathf.Max(0, (int)((x0 - TER_X0) / cell)); bx <= Mathf.Min(cw - 1, (int)((x1 - TER_X0) / cell)); bx++)
                    {
                        int bi = bz * cw + bx;
                        if (bins[bi] == null) bins[bi] = new List<int>();
                        bins[bi].Add(i);
                    }
            }
            for (int z = 0; z < terH; z++)
                for (int x = 0; x < terW; x++)
                {
                    float wx = TER_X0 + x * TER_STEP, wz = TER_Z0 + z * TER_STEP;
                    int bx = (int)((wx - TER_X0) / cell), bz = (int)((wz - TER_Z0) / cell);
                    List<int> l = bins[Mathf.Clamp(bz, 0, ch - 1) * cw + Mathf.Clamp(bx, 0, cw - 1)];
                    if (l == null) continue;
                    float bd = 1e9f, by = 0f;
                    Vector2 q = new Vector2(wx, wz);
                    foreach (int i in l)
                    {
                        Vector2 a = new Vector2(p[i].x, p[i].z), b = new Vector2(p[i + 1].x, p[i + 1].z);
                        Vector2 ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                        float d = (a + ab * t - q).sqrMagnitude;
                        if (d < bd) { bd = d; by = Mathf.Lerp(p[i].y, p[i + 1].y, t); }
                    }
                    bd = Mathf.Sqrt(bd);
                    if (bd >= blendR) continue;
                    float want = by - 0.12f, h = ter[z * terW + x];
                    if (bd <= flatR) h = want;
                    else
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (bd - flatR) / (blendR - flatR));
                        // yolun ustundeki yamac yumusakca iner, altindaki vadi dolar
                        h = Mathf.Lerp(want, h, k);
                    }
                    ter[z * terW + x] = h;
                }

            // arazi mesh'i: yukseklige gore cim -> kaya -> kar (2 alt mesh: cim, kaya)
            MeshBuilder mb = new MeshBuilder(3);
            List<Vector3> v = mb.v; List<Vector3> nr = mb.n; List<Vector2> uv = mb.uv;
            for (int z = 0; z < terH; z++)
                for (int x = 0; x < terW; x++)
                {
                    float h = ter[z * terW + x];
                    v.Add(new Vector3(TER_X0 + x * TER_STEP, h, TER_Z0 + z * TER_STEP));
                    float hl = ter[z * terW + Mathf.Max(0, x - 1)], hr = ter[z * terW + Mathf.Min(terW - 1, x + 1)];
                    float hd = ter[Mathf.Max(0, z - 1) * terW + x], hu = ter[Mathf.Min(terH - 1, z + 1) * terW + x];
                    nr.Add(new Vector3(hl - hr, 2f * TER_STEP, hd - hu).normalized);
                    uv.Add(new Vector2(x * TER_STEP / 8f, z * TER_STEP / 8f));
                }
            for (int z = 0; z < terH - 1; z++)
                for (int x = 0; x < terW - 1; x++)
                {
                    int i0 = z * terW + x, i1 = i0 + 1, i2 = i0 + terW, i3 = i2 + 1;
                    float hm = (ter[i0] + ter[i1] + ter[i2] + ter[i3]) * 0.25f;
                    float slope = Mathf.Max(Mathf.Abs(ter[i0] - ter[i3]), Mathf.Abs(ter[i1] - ter[i2])) / (TER_STEP * 1.414f);
                    int sub = hm > 175f ? 2 : (slope > 0.75f || hm > 140f ? 1 : 0);
                    List<int> t = mb.subs[sub];
                    t.Add(i0); t.Add(i2); t.Add(i1);
                    t.Add(i1); t.Add(i2); t.Add(i3);
                }
            GameObject tg = mb.Make("dag_arazi", Static(), new[] {
                Mats.Tex("grass", new Color(0.78f, 0.86f, 0.7f)), Mats.Tex("asphalt", new Color(0.62f, 0.56f, 0.5f), 0.05f), Mats.Color(new Color(0.93f, 0.94f, 0.97f), 0f, 0.2f) }, false);
            MeshCollider tc = tg.AddComponent<MeshCollider>();
            tc.sharedMesh = tg.GetComponent<MeshFilter>().sharedMesh;

            // dag agaclari (yoldan uzak, egimi az yerlere)
            MeshBuilder tb = new MeshBuilder(17);
            GameObject trees = new GameObject("dag_agaclari");
            trees.transform.SetParent(Static(), false);
            for (int k = 0; k < 520; k++)
            {
                float wx = Rf(-1350f, TER_X1 - 30f), wz = Rf(760f, 1300f);
                float h = GroundHeight(wx, wz);
                if (h < 2f || h > 150f) continue;
                if (NearPath(p, wx, wz, 16f) || InSite(wx, wz, 8f)) continue;
                Pine(tb, new Vector3(wx, h - 0.2f, wz), Rf(0.9f, 1.5f));
            }
            tb.Attach(trees, BlockMats(), false);
            // zirvede seyir terasi
            MeshBuilder sb = new MeshBuilder(17);
            GameObject sg = new GameObject("zirve");
            sg.transform.SetParent(Static(), false);
            Vector3 sp = summit + SideOf(p, top, false) * 14f;
            sb.Box(new Vector3(sp.x - 6f, sp.y - 2f, sp.z - 6f), new Vector3(sp.x + 6f, sp.y + 0.3f, sp.z + 6f), 1, 0, 0.5f, 0.5f, 0.25f);
            sb.Box(new Vector3(sp.x - 0.15f, sp.y, sp.z - 0.15f), new Vector3(sp.x + 0.15f, sp.y + 5f, sp.z + 0.15f), 14, 14, 1, 1, 1);
            sb.Box(new Vector3(sp.x - 0.05f, sp.y + 3.6f, sp.z), new Vector3(sp.x + 0.05f, sp.y + 4.9f, sp.z + 2f), 16, 16, 1, 1, 1);
            sb.Attach(sg, BlockMats());
            BoxCollider zb = sg.AddComponent<BoxCollider>();
            zb.center = new Vector3(sp.x, sp.y - 0.85f, sp.z);
            zb.size = new Vector3(12f, 2.3f, 12f);
            BuildMountainSites(p);
        }

        static bool NearPath(List<Vector3> p, float x, float z, float r)
        {
            float r2 = r * r;
            for (int i = 0; i < p.Count; i += 2)
            {
                float dx = p[i].x - x, dz = p[i].z - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        void Pine(MeshBuilder mb, Vector3 p, float s)
        {
            mb.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(p, Quaternion.identity, new Vector3(0.4f * s, 2.2f * s, 0.4f * s)), 11);
            mb.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(p + Vector3.up * 3.8f * s, Quaternion.Euler(0, Rf(0, 90), 0), new Vector3(3.4f, 4.2f, 3.4f) * s), 12);
            mb.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(p + Vector3.up * 6.6f * s, Quaternion.identity, new Vector3(2.2f, 3.2f, 2.2f) * s), 12);
        }

        // ---------------------------------------------------------------- Liman Kasabasi
        public static float TownR(int i) { return townCenter.x + (i - 1.5f) * TOWN_PITCH; }
        public static float TownZ(int j) { return townCenter.z + (j - 1.5f) * TOWN_PITCH; }

        void BuildTown()
        {
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("liman_kasabasi");
            go.transform.SetParent(Static(), false);
            MeshBuilder rd = new MeshBuilder(3);
            float x0 = TownR(0), x1 = TownR(3), z0 = TownZ(0), z1 = TownZ(3);
            for (int i = 0; i < 4; i++)
            {
                float x = TownR(i), z = TownZ(i);
                rd.Flat(0, x - TOWN_ROAD, z0 - TOWN_ROAD, x + TOWN_ROAD, z1 + TOWN_ROAD, 0.02f, 1f / 12f);
                rd.Flat(0, x0 - TOWN_ROAD, z - TOWN_ROAD, x1 + TOWN_ROAD, z + TOWN_ROAD, 0.021f, 1f / 12f);
                rd.Flat(2, x - 0.08f, z0, x + 0.08f, z1, 0.03f, 1f);
                rd.Flat(2, x0, z - 0.08f, x1, z + 0.08f, 0.031f, 1f);
            }
            rd.Make("kasaba_yollari", Static(), new[] { Mats.Tex("asphalt", new Color(0.8f, 0.8f, 0.82f), 0.3f), Mats.Color(Color.white), Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f) }, false);
            for (int bx = 0; bx < 3; bx++)
                for (int bz = 0; bz < 3; bz++)
                {
                    float cx = (TownR(bx) + TownR(bx + 1)) / 2f, cz = (TownZ(bz) + TownZ(bz + 1)) / 2f;
                    float sh = TOWN_PITCH / 2f - TOWN_ROAD;
                    mb.Box(new Vector3(cx - sh, -0.1f, cz - sh), new Vector3(cx + sh, CURB, cz + sh), 1, 0, 1f, 1f, 0.25f);
                    BoxCollider slab = go.AddComponent<BoxCollider>();
                    slab.center = new Vector3(cx, (CURB - 0.1f) / 2f, cz);
                    slab.size = new Vector3(sh * 2, CURB + 0.1f, sh * 2);
                    bool plaza = bx == 1 && bz == 1;
                    if (plaza)
                    {
                        mb.Flat(2, cx - sh + 4f, cz - sh + 4f, cx + sh - 4f, cz + sh - 4f, CURB + 0.01f, 0.125f);
                        Tree(mb, new Vector3(cx - 8f, CURB, cz - 8f), 1.2f); Tree(mb, new Vector3(cx + 8f, CURB, cz + 8f), 1.1f);
                        Tree(mb, new Vector3(cx + 8f, CURB, cz - 8f), 1f); Tree(mb, new Vector3(cx - 8f, CURB, cz + 8f), 1.3f);
                        // saat kulesi
                        mb.Box(new Vector3(cx - 2f, CURB, cz - 2f), new Vector3(cx + 2f, CURB + 16f, cz + 2f), 5 + 1, 4, 1f / 6f, 1f / 6.4f, 0.25f);
                        BoxCollider tw = go.AddComponent<BoxCollider>();
                        tw.center = new Vector3(cx, CURB + 8f, cz); tw.size = new Vector3(4f, 16f, 4f);
                        continue;
                    }
                    // 2x2 ev
                    for (int hx = 0; hx < 2; hx++)
                        for (int hz = 0; hz < 2; hz++)
                        {
                            float qx = cx + (hx - 0.5f) * sh, qz = cz + (hz - 0.5f) * sh;
                            float w = Rf(7f, 10f), d = Rf(7f, 10f), h = Rf(5f, 13f);
                            int fac = Ri(0, 6);
                            mb.Box(new Vector3(qx - w, CURB, qz - d), new Vector3(qx + w, CURB + h, qz + d), 5 + fac, 4, 1f / 6f, 1f / 6.4f, 0.1f);
                            mb.Box(new Vector3(qx - w - 0.3f, CURB + h, qz - d - 0.3f), new Vector3(qx + w + 0.3f, CURB + h + 0.5f, qz + d + 0.3f), 1, 4, 0.5f, 0.5f, 0.1f);
                            BoxCollider bc = go.AddComponent<BoxCollider>();
                            bc.center = new Vector3(qx, CURB + h / 2f, qz);
                            bc.size = new Vector3(2f * w, h, 2f * d);
                            buildingRects.Add(Rect.MinMaxRect(qx - w, qz - d, qx + w, qz + d));
                        }
                }
            // liman: dogu kenarinda iskele + deniz
            float sea = x1 + TOWN_ROAD + 18f;
            mb.Box(new Vector3(x1 + TOWN_ROAD, -0.3f, z0 - 20f), new Vector3(sea, CURB, z1 + 20f), 1, 0, 1f, 1f, 0.25f);
            BoxCollider pier = go.AddComponent<BoxCollider>();
            pier.center = new Vector3((x1 + TOWN_ROAD + sea) / 2f, (CURB - 0.3f) / 2f, (z0 + z1) / 2f);
            pier.size = new Vector3(sea - x1 - TOWN_ROAD, CURB + 0.3f, z1 - z0 + 40f);
            // iskele korkulugu + denize dusmeyi onleyen gorunmez duvar
            mb.Box(new Vector3(sea - 0.3f, CURB, z0 - 20f), new Vector3(sea, CURB + 1f, z1 + 20f), 14, 14, 1f, 1f, 1f);
            GameObject sw = new GameObject("deniz_duvari");
            sw.transform.SetParent(root, false);
            BoxCollider swc = sw.AddComponent<BoxCollider>();
            swc.center = new Vector3(sea + 1f, 10f, (BEACH_Z1 + TER_Z0) / 2f);
            swc.size = new Vector3(2f, 40f, TER_Z0 - BEACH_Z1);
            Col(sw, new Vector3(sea, -10f, -WORLD), new Vector3(sea + 2f, 30f, BEACH_Z0));
            Col(sw, new Vector3(BEACH_X1, -10f, BEACH_Z0), new Vector3(BEACH_X1 + 2f, 30f, BEACH_Z1));
            Col(sw, new Vector3(sea, -10f, BEACH_Z0 - 2f), new Vector3(BEACH_X1 + 2f, 30f, BEACH_Z0));
            Col(sw, new Vector3(sea, -10f, BEACH_Z1), new Vector3(BEACH_X1 + 2f, 30f, BEACH_Z1 + 2f));
            mb.Attach(go, BlockMats());
            MeshBuilder wb = new MeshBuilder(1);
            // deniz: dogu sinirina kadar, adanin alti bos
            float ix0 = IslandC.x - ISL_HX, ix1 = IslandC.x + ISL_HX, iz0 = IslandC.z - ISL_HZ, iz1 = IslandC.z + ISL_HZ;
            wb.Flat(0, sea, -WORLD, ix0, WORLD, 0.1f, 1f / 20f);
            wb.Flat(0, ix1, -WORLD, WORLD_E + 40f, WORLD, 0.1f, 1f / 20f);
            wb.Flat(0, ix0, -WORLD, ix1, iz0, 0.1f, 1f / 20f);
            wb.Flat(0, ix0, iz1, ix1, WORLD, 0.1f, 1f / 20f);
            wb.Make("deniz", Static(), new[] { Mats.Color(new Color(0.12f, 0.36f, 0.55f), 0.1f, 0.85f) }, false);
            // kasaba sokaklarinda park halindeki arabalar (eskiden sadece sehirde vardi)
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                {
                    float t = Rf(16f, TOWN_PITCH - 16f);
                    parkSpots.Add(new Vector3(TownR(i) + 4.4f, 0.07f, TownZ(j) + t)); parkYaw.Add(0f);
                    t = Rf(16f, TOWN_PITCH - 16f);
                    parkSpots.Add(new Vector3(TownR(j) + t, 0.07f, TownZ(i) + 4.4f)); parkYaw.Add(90f);
                }
        }

        // ---------------------------------------------------------------- pist cevresi
        void BuildTrackside()
        {
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("pist_cevresi");
            go.transform.SetParent(Static(), false);
            // tribun (ust duzlugun kuzeyinde)
            for (int row = 0; row < 6; row++)
            {
                float z = -770f + row * 1.6f, y = row * 0.9f;
                mb.Box(new Vector3(-260f, 0f, z), new Vector3(-20f, y + 0.9f, z + 1.6f), 1, 0, 0.5f, 0.5f, 0.25f);
            }
            mb.Box(new Vector3(-262f, 0f, -761f), new Vector3(-18f, 9f, -760f), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(-262f, 8.6f, -772f), new Vector3(-18f, 9f, -760f), 14, 4, 1f, 1f, 0.1f);
            BoxCollider tb = go.AddComponent<BoxCollider>();
            tb.center = new Vector3(-140f, 3f, -765.5f); tb.size = new Vector3(244f, 6f, 11f);
            // baslangic kopru tabelasi
            mb.Box(new Vector3(-121f, 0f, -790f), new Vector3(-120f, 7f, -789f), 14, 14, 1, 1, 1);
            mb.Box(new Vector3(-121f, 0f, -811f), new Vector3(-120f, 7f, -810f), 14, 14, 1, 1, 1);
            mb.Box(new Vector3(-121.2f, 6f, -811f), new Vector3(-119.8f, 7.4f, -789f), 16, 16, 1, 1, 1);
            BoxCollider p1 = go.AddComponent<BoxCollider>(); p1.center = new Vector3(-120.5f, 3.5f, -789.5f); p1.size = new Vector3(1f, 7f, 1f);
            BoxCollider p2 = go.AddComponent<BoxCollider>(); p2.center = new Vector3(-120.5f, 3.5f, -810.5f); p2.size = new Vector3(1f, 7f, 1f);
            mb.Attach(go, BlockMats());
            // lastik bariyer: pistin iki yaninda alcak duvar (baglanti yolunun girdigi yer acik)
            MeshBuilder bw = new MeshBuilder(1), bc2 = new MeshBuilder(1);
            List<Vector3> tp = track.pts;
            float off = track.halfW + 14f;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < tp.Count; i++)
                {
                    int j = (i + 1) % tp.Count;
                    Vector3 a = tp[i] + SideOf(tp, i, true) * side * off, b = tp[j] + SideOf(tp, j, true) * side * off;
                    if ((Mathf.Abs(a.x - 39f) < 11f || Mathf.Abs(b.x - 39f) < 11f) && a.z > -800f) continue;   // giris
                    bw.Quad(0, a, a + Vector3.up * 1.1f, b + Vector3.up * 1.1f, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    bw.Quad(0, b, b + Vector3.up * 1.1f, a + Vector3.up * 1.1f, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    bc2.Quad(0, a, a + Vector3.up * 1.4f, b + Vector3.up * 1.4f, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    bc2.Quad(0, b, b + Vector3.up * 1.4f, a + Vector3.up * 1.4f, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            GameObject bar = bw.Make("pist_bariyer", Static(), new[] { Mats.Color(new Color(0.12f, 0.12f, 0.13f), 0f, 0.2f) }, false);
            MeshCollider mc = bar.AddComponent<MeshCollider>();
            mc.sharedMesh = bc2.Build("pist_bariyer_col");
        }

        // ---------------------------------------------------------------- otoban kenari
        void BuildRoadside(RoadPath hw)
        {
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("otoban_kenari");
            go.transform.SetParent(Static(), false);
            List<Vector3> p = hw.pts;
            for (int i = 0; i < p.Count; i += 3)
            {
                Vector3 s = SideOf(p, i, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rnd.NextDouble() < 0.45) continue;
                    Vector3 q = p[i] + s * side * Rf(22f, 40f);
                    if (Mathf.Abs(q.x) < 300f && Mathf.Abs(q.z) < 300f) continue;
                    if (Reserved(q)) continue;
                    if (NearAnyRoad(q, 12f)) continue;
                    if (q.z > 690f) continue;
                    Tree(mb, q, Rf(1.1f, 1.7f));
                }
            }
            // sehir disi kirsal alana dagilmis agac ve ciftlik evleri
            for (int k = 0; k < 260; k++)
            {
                Vector3 q = new Vector3(Rf(-1300f, 1300f), 0f, Rf(-1300f, 660f));
                if (Mathf.Abs(q.x) < 380f && Mathf.Abs(q.z) < 380f) continue;
                if (q.x > townCenter.x - 130f && Mathf.Abs(q.z - townCenter.z) < 160f) continue;
                if (q.x > TownR(3) + 20f) continue;
                if (q.z < -740f && q.z > -1330f && Mathf.Abs(q.x) < 500f) continue;
                if (Util.FlatDist(q, Shops.Showroom) < 45f) continue;   // galeri vitrini
                if (Mathf.Abs(q.x - LotCenter.x) < 45f && q.z > 40f && q.z < LotCenter.z + 30f) continue;   // oto pazari
                if (NearAnyRoad(q, 16f) || Reserved(q)) continue;
                if (k % 9 == 0)
                {
                    float w = Rf(5f, 8f), d = Rf(6f, 9f), h = Rf(4f, 6f);
                    mb.Box(new Vector3(q.x - w, 0f, q.z - d), new Vector3(q.x + w, h, q.z + d), 5 + Ri(0, 6), 4, 1f / 6f, 1f / 6.4f, 0.1f);
                    BoxCollider bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(q.x, h / 2f, q.z); bc.size = new Vector3(2f * w, h, 2f * d);
                }
                else Tree(mb, q, Rf(1.0f, 1.8f));
            }
            mb.Attach(go, BlockMats(), false);
        }

        static bool NearAnyRoad(Vector3 q, float r)
        {
            foreach (RoadPath rp in outRoads)
            {
                float rr = r + rp.halfW, r2 = rr * rr;
                for (int i = 0; i < rp.pts.Count; i++)
                {
                    float dx = rp.pts[i].x - q.x, dz = rp.pts[i].z - q.z;
                    if (dx * dx + dz * dz < r2) return true;
                }
            }
            return false;
        }

        /// <summary>Harita dokusuna sehir disini ciz (arazi rengi + yollar).</summary>
        void PaintOutskirts(Color32[] px, int S, float k, float range)
        {
            // dag golgelemesi
            if (ter != null)
                for (int y = 0; y < S; y++)
                {
                    float wz = y / k - range;
                    if (wz < TER_Z0 || wz > TER_Z1) continue;
                    for (int x = 0; x < S; x++)
                    {
                        float wx = x / k - range + MAP_CX;
                        float h = GroundHeight(wx, wz);
                        if (h < 1f) continue;
                        float t = Mathf.Clamp01(h / 190f);
                        Color c = t < 0.6f ? Color.Lerp(new Color(0.24f, 0.36f, 0.21f), new Color(0.42f, 0.38f, 0.3f), t / 0.6f) : Color.Lerp(new Color(0.42f, 0.38f, 0.3f), new Color(0.9f, 0.9f, 0.93f), (t - 0.6f) / 0.4f);
                        px[y * S + x] = c;
                    }
                }
            // deniz
            float sea = TownR(3) + TOWN_ROAD + 18f;
            Color32 water = new Color32(40, 92, 140, 255);
            for (int y = 0; y < S; y++)
                for (int x = Mathf.Max(0, (int)((sea - MAP_CX + range) * k)); x < S; x++) px[y * S + x] = water;
            // yollar
            Color32 road = new Color32(60, 63, 70, 255), hwc = new Color32(230, 190, 70, 255), trk = new Color32(40, 40, 44, 255);
            foreach (RoadPath r in outRoads)
            {
                Color32 c = r.highway ? hwc : r.track ? trk : road;
                float rad = Mathf.Max(1.2f, r.halfW * k);
                int n = r.pts.Count, segs = r.loop ? n : n - 1;
                for (int i = 0; i < segs; i++)
                {
                    Vector3 a = r.pts[i], b = r.pts[(i + 1) % n];
                    float L = Util.FlatDist(a, b);
                    int st = Mathf.Max(1, Mathf.CeilToInt(L * k / Mathf.Max(1f, rad * 0.7f)));
                    for (int s = 0; s <= st; s++)
                    {
                        Vector3 q = Vector3.Lerp(a, b, s / (float)st);
                        Disc(px, S, (q.x - MAP_CX + range) * k, (q.z + range) * k, rad, c);
                    }
                }
            }
            // kasaba yollari
            for (int i = 0; i < 4; i++)
            {
                FillMap(px, S, k, range, TownR(i) - TOWN_ROAD, TownZ(0) - TOWN_ROAD, TownR(i) + TOWN_ROAD, TownZ(3) + TOWN_ROAD, road);
                FillMap(px, S, k, range, TownR(0) - TOWN_ROAD, TownZ(i) - TOWN_ROAD, TownR(3) + TOWN_ROAD, TownZ(i) + TOWN_ROAD, road);
            }
        }

        static void Disc(Color32[] px, int S, float cx, float cy, float r, Color32 c)
        {
            int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(S - 1, (int)(cx + r)), y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(S - 1, (int)(cy + r));
            float r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r2) px[y * S + x] = c;
                }
        }

        static void FillMap(Color32[] px, int S, float k, float range, float x0, float z0, float x1, float z1, Color32 c)
        {
            int a0 = Mathf.Clamp((int)((x0 - MAP_CX + range) * k), 0, S - 1), a1 = Mathf.Clamp((int)((x1 - MAP_CX + range) * k), 0, S - 1);
            int b0 = Mathf.Clamp((int)((z0 + range) * k), 0, S - 1), b1 = Mathf.Clamp((int)((z1 + range) * k), 0, S - 1);
            for (int y = b0; y <= b1; y++)
                for (int x = a0; x <= a1; x++) px[y * S + x] = c;
        }
    }
}
