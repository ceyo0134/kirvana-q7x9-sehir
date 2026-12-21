using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Batiya genisleme: otobanin disinda x -660..-4140 arasi, 8 x 6 parcalik (chunk) bolge.
    /// Parcalar oyuncu yaklastikca uretilir, uzaklasinca gizlenir/silinir (telefon yuku sabit kalsin diye).
    /// Dagilim: yakin = banliyo, orta = sanayi/carsi, uzak = ciftlik/orman. Hepsi tohumdan uretilir (her seferinde ayni).</summary>
    public partial class City
    {
        public const float WORLD_W = -12000f;                       // yeni bati siniri
        const float G_X0 = -660f, G_CW = 435f;                      // parca ekseni: otoban dis kenarindan batiya
        const float G_Z0 = -1359f, G_CZ = 330f;                     // z cizgileri: -1359 + 330 j (j=4 -> z=-39: ana bati yolu)
        const int G_COLS = 26, G_ROWS = 8, G_MTN = 8;               // G_MTN: bati dag seridi (x>-4140, z>621) bos birakilir
        static bool GMtn(int i, int j) { return i < G_MTN && j >= 6; }
        const float G_ART = 7f, G_COL = 5f;                         // anayol / ara yol yari genisligi
        public const float WMAP_X0 = -12000f, WMAP_X1 = -651f, WMAP_Z0 = -1380f, WMAP_Z1 = 1380f;
        public Texture2D mapTexW;

        class GBox { public float x0, z0, x1, z1, h; public int facade; }
        struct GFlat { public float x0, z0, x1, z1; public int kind; }   // 0 altin tarla, 1 sürülmüş, 2 yesil, 3 otopark, 4 patika
        class GChunk
        {
            public int i, j; public bool dead;
            public float x0, x1, z0, z1;
            public List<GBox> boxes = new List<GBox>();
            public List<Vector4> trees = new List<Vector4>();      // x, z, olcek, cam(1)/agac(0)
            public List<GFlat> flats = new List<GFlat>();
            public GameObject go;
            public bool active;
            public float cx { get { return (x0 + x1) * 0.5f; } }
            public float cz { get { return (z0 + z1) * 0.5f; } }
        }

        static GChunk[,] gChunks;
        Transform gRoot;
        GenisAkis gMgr;

        static float GArtZ(int j) { return G_Z0 + G_CZ * j; }
        static float GArtX(int i) { return G_X0 - G_CW * i; }

        // ---------------------------------------------------------------- ana yollar (otoban yolu agina eklenir)
        void AddGenisRoads(float hwOut)
        {
            float xEnd = WORLD_W + 60f;
            for (int j = 0; j <= 8; j++)
            {
                float z = GArtZ(j);
                float xs = j == 4 ? -hwOut : (j >= 7 ? GArtX(G_MTN) : G_X0 - 8f);
                AddRoad(j == 4 ? "Batı ana yolu" : "Batı caddesi " + (j + 1), Line(new Vector3(xs, 0, z), new Vector3(xEnd, 0, z), 6f), G_ART, false);
            }
            for (int i = 1; i < G_COLS; i++)
            {
                float x = GArtX(i);
                AddRoad("Batı bulvarı " + i, Line(new Vector3(x, 0, GArtZ(0)), new Vector3(x, 0, GArtZ(i < G_MTN ? 6 : 8)), 6f), G_ART, false);
            }
        }

        // ---------------------------------------------------------------- kurulum
        void BuildGenis()
        {
            gChunks = new GChunk[G_COLS, G_ROWS];
            GameObject r = new GameObject("batı_bölge");
            r.transform.SetParent(root, false);
            gRoot = r.transform;
            for (int i = 0; i < G_COLS; i++)
                for (int j = 0; j < G_ROWS; j++)
                {
                    GChunk c = new GChunk { i = i, j = j };
                    c.x1 = G_X0 - G_CW * i; c.x0 = c.x1 - G_CW;
                    c.z0 = G_Z0 + G_CZ * j; c.z1 = c.z0 + G_CZ;
                    c.dead = GMtn(i, j);
                    gChunks[i, j] = c;
                }
            // dag arazisi bati ucunda dag agaclari
            MeshBuilder tb = new MeshBuilder(17);
            GameObject trees = new GameObject("bati_dag_agaclari");
            trees.transform.SetParent(gRoot, false);
            System.Random tr = new System.Random(31337);
            for (int k = 0; k < 900; k++)
            {
                float wx = (float)(tr.NextDouble() * (-1400f + 4100f) - 4100f), wz = (float)(760f + tr.NextDouble() * 540f);
                float h = GroundHeight(wx, wz);
                if (h < 2f || h > 150f) continue;
                Pine(tb, new Vector3(wx, h - 0.2f, wz), 0.9f + (float)tr.NextDouble() * 0.6f);
            }
            tb.Attach(trees, BlockMats(), false);
            gMgr = r.AddComponent<GenisAkis>();
            MakeMapW();
        }

        public int GenisActiveCount()
        {
            int n = 0;
            if (gChunks != null) foreach (GChunk c in gChunks) if (c.go != null && c.active) n++;
            return n;
        }

        /// <summary>Oyuncuya gore parcalari uret / goster / gizle / sil.</summary>
        public void GenisTick(Vector3 p, int maxBuild)
        {
            if (gChunks == null) return;
            int built = 0;
            for (int i = 0; i < G_COLS; i++)
                for (int j = 0; j < G_ROWS; j++)
                {
                    GChunk c = gChunks[i, j];
                    if (c.dead) continue;
                    float dx = Mathf.Max(0f, Mathf.Max(c.x0 - p.x, p.x - c.x1)), dz = Mathf.Max(0f, Mathf.Max(c.z0 - p.z, p.z - c.z1));
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < 520f)
                    {
                        if (c.go == null)
                        {
                            if (built >= maxBuild) continue;
                            Generate(c);
                            c.go = BuildGChunk(c);
                            c.active = true;
                            built++;
                        }
                        else if (!c.active) { c.go.SetActive(true); c.active = true; }
                    }
                    else if (c.go != null)
                    {
                        if (d > 2000f) { Destroy(c.go); c.go = null; c.active = false; }
                        else if (d > 680f && c.active) { c.go.SetActive(false); c.active = false; }
                    }
                }
        }

        // ---------------------------------------------------------------- yerlesim (veri)
        static float Gr(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        static bool GBlocked(float x, float z, float pad)
        {
            Vector3 q = new Vector3(x, 0f, z);
            if (Reserved(q)) return true;
            if (YeniHarita.I != null)
                foreach (YeniHarita.Poi o in YeniHarita.I.pois)
                    if (Util.FlatDist(o.pos, q) < o.radius + pad + 6f) return true;
            return false;
        }

        void Generate(GChunk c)
        {
            c.boxes.Clear(); c.trees.Clear(); c.flats.Clear();
            System.Random r = new System.Random(7919 * c.i + 104729 * c.j + 13);
            int baseZone = c.i <= 1 ? 0 : (c.i <= 4 ? 1 : 2);
            float cx = c.cx, cz = c.cz;
            // sokak agaclari (anayolun iki yaninda)
            float step = baseZone == 2 ? 46f : 24f;
            for (float z = c.z0 + 14f; z < c.z1 - 8f; z += step)
            {
                if (c.i < G_COLS - 1) AddGTree(c, c.x0 + G_ART + 3f, z + Gr(r, -4, 4), Gr(r, 0.9f, 1.3f), false);
                if (c.i > 0) AddGTree(c, c.x1 - G_ART - 3f, z + Gr(r, -4, 4), Gr(r, 0.9f, 1.3f), false);
            }
            for (float x = c.x0 + 14f; x < c.x1 - 8f; x += step)
            {
                AddGTree(c, x + Gr(r, -4, 4), c.z0 + G_ART + 3f, Gr(r, 0.9f, 1.3f), false);
                AddGTree(c, x + Gr(r, -4, 4), c.z1 - G_ART - 3f, Gr(r, 0.9f, 1.3f), false);
            }
            // dort bolme
            float sa = G_ART + 5f, sc = G_COL + 5f;
            float[] xs = { c.x0 + sa, cx - sc, cx + sc, c.x1 - sa };
            float[] zs = { c.z0 + sa, cz - sc, cz + sc, c.z1 - sa };
            // bati kenarindaki parcada duvar tarafi: dis kenar bos birakilmasin diye normal uretilir
            for (int a = 0; a < 2; a++)
                for (int b = 0; b < 2; b++)
                {
                    float qx0 = xs[a * 2], qx1 = xs[a * 2 + 1], qz0 = zs[b * 2], qz1 = zs[b * 2 + 1];
                    if (c.i == 0 && a == 1) { qx1 = c.x1 - 20f; }
                    int zone = baseZone;
                    double u = r.NextDouble();
                    if (u < 0.12 && zone > 0) zone--; else if (u > 0.88 && zone < 2) zone++;
                    if (c.j >= 4 && zone < 2 && r.NextDouble() < 0.5) zone = 2;
                    if (zone == 0) GSuburb(c, r, qx0, qz0, qx1, qz1);
                    else if (zone == 1) GCommercial(c, r, qx0, qz0, qx1, qz1);
                    else GRural(c, r, qx0, qz0, qx1, qz1);
                }
        }

        void AddGTree(GChunk c, float x, float z, float s, bool pine)
        {
            if (GBlocked(x, z, 4f)) return;
            c.trees.Add(new Vector4(x, z, s, pine ? 1f : 0f));
        }

        void AddGBox(GChunk c, float x0, float z0, float x1, float z1, float h, int facade)
        {
            if (GBlocked((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, Mathf.Max(x1 - x0, z1 - z0) * 0.5f)) return;
            c.boxes.Add(new GBox { x0 = x0, z0 = z0, x1 = x1, z1 = z1, h = h, facade = facade });
        }

        void AddGFlat(GChunk c, float x0, float z0, float x1, float z1, int kind)
        {
            if (GBlocked((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, Mathf.Max(x1 - x0, z1 - z0) * 0.5f)) return;
            c.flats.Add(new GFlat { x0 = x0, z0 = z0, x1 = x1, z1 = z1, kind = kind });
        }

        void GSuburb(GChunk c, System.Random r, float qx0, float qz0, float qx1, float qz1)
        {
            if (r.NextDouble() < 0.12)
            {
                // park: cok agac, patika, gazebo
                float mx = (qx0 + qx1) * 0.5f, mz = (qz0 + qz1) * 0.5f;
                AddGFlat(c, qx0 + 4f, mz - 1.5f, qx1 - 4f, mz + 1.5f, 4);
                AddGFlat(c, mx - 1.5f, qz0 + 4f, mx + 1.5f, qz1 - 4f, 4);
                for (int k = 0; k < 46; k++) AddGTree(c, Gr(r, qx0 + 3f, qx1 - 3f), Gr(r, qz0 + 3f, qz1 - 3f), Gr(r, 1f, 1.7f), false);
                AddGBox(c, mx - 4f, mz - 4f, mx + 4f, mz + 4f, 3.4f, r.Next(0, 6));
                return;
            }
            for (float lx = qx0; lx + 30f <= qx1; lx += 30f)
                for (float lz = qz0; lz + 26f <= qz1; lz += 26f)
                {
                    float px = lx + 15f, pz = lz + 13f;
                    if (r.NextDouble() < 0.1)
                    {
                        for (int k = 0; k < 3; k++) AddGTree(c, px + Gr(r, -11f, 11f), pz + Gr(r, -9f, 9f), Gr(r, 1f, 1.6f), false);
                        continue;
                    }
                    float hw = Gr(r, 4.5f, 6.5f), hd = Gr(r, 4f, 5.5f), h = Gr(r, 4.5f, 7.5f);
                    float jx = Gr(r, -3f, 3f), jz = Gr(r, -2f, 2f);
                    AddGBox(c, px + jx - hw, pz + jz - hd, px + jx + hw, pz + jz + hd, h, r.Next(0, 6));
                    if (r.NextDouble() < 0.75) AddGTree(c, px + (r.NextDouble() < 0.5 ? -1 : 1) * (hw + 5f), pz + Gr(r, -hd, hd), Gr(r, 0.9f, 1.4f), false);
                    if (r.NextDouble() < 0.4) AddGTree(c, px + Gr(r, -10f, 10f), pz + (r.NextDouble() < 0.5 ? -1 : 1) * (hd + 4.5f), Gr(r, 0.8f, 1.2f), false);
                }
        }

        void GCommercial(GChunk c, System.Random r, float qx0, float qz0, float qx1, float qz1)
        {
            for (float lx = qx0; lx + 56f <= qx1; lx += 56f)
                for (float lz = qz0; lz + 44f <= qz1; lz += 44f)
                {
                    float px = lx + 28f, pz = lz + 22f;
                    double u = r.NextDouble();
                    if (u < 0.35)
                    {
                        float w = Gr(r, 19f, 23f), d = Gr(r, 14f, 17f), h = Gr(r, 7f, 11f);
                        AddGBox(c, px - w, pz - d, px + w, pz + d, h, r.Next(0, 6));
                    }
                    else if (u < 0.75)
                    {
                        float w = Gr(r, 11f, 17f), d = Gr(r, 10f, 15f), h = Gr(r, 14f, 42f);
                        AddGBox(c, px - w, pz - d, px + w, pz + d, h, r.Next(0, 6));
                    }
                    else if (u < 0.92)
                    {
                        AddGFlat(c, lx + 4f, lz + 4f, lx + 52f, lz + 40f, 3);
                        AddGTree(c, lx + 6f, lz + 6f, 1f, false); AddGTree(c, lx + 50f, lz + 6f, 1f, false);
                        AddGTree(c, lx + 6f, lz + 38f, 1f, false); AddGTree(c, lx + 50f, lz + 38f, 1f, false);
                    }
                    else for (int k = 0; k < 4; k++) AddGTree(c, px + Gr(r, -22f, 22f), pz + Gr(r, -17f, 17f), Gr(r, 1f, 1.6f), false);
                    if (u < 0.75) { AddGTree(c, lx + 4f, lz + 4f, 1f, false); AddGTree(c, lx + 52f, lz + 40f, 1.1f, false); }
                }
        }

        void GRural(GChunk c, System.Random r, float qx0, float qz0, float qx1, float qz1)
        {
            double u = r.NextDouble();
            float mx = (qx0 + qx1) * 0.5f, mz = (qz0 + qz1) * 0.5f;
            if (u < 0.45)
            {
                int n = r.Next(70, 130);
                for (int k = 0; k < n; k++) AddGTree(c, Gr(r, qx0 + 2f, qx1 - 2f), Gr(r, qz0 + 2f, qz1 - 2f), Gr(r, 0.9f, 1.6f), true);
            }
            else if (u < 0.8)
            {
                AddGFlat(c, qx0 + 4f, qz0 + 4f, qx1 - 4f, qz1 - 4f, r.Next(0, 3));
                for (float x = qx0 + 6f; x < qx1 - 4f; x += 20f) { AddGTree(c, x, qz0 + 1.5f, 1.1f, false); AddGTree(c, x, qz1 - 1.5f, 1.1f, false); }
            }
            else
            {
                AddGFlat(c, mx + 6f, qz0 + 6f, qx1 - 4f, qz1 - 6f, r.Next(0, 3));
                AddGBox(c, qx0 + 14f, mz - 12f, qx0 + 30f, mz - 3f, 7f, r.Next(0, 6));            // ahir
                AddGBox(c, qx0 + 36f, mz + 4f, qx0 + 40f, mz + 8f, 11f, 1);                        // silo
                AddGBox(c, qx0 + 14f, mz + 8f, qx0 + 24f, mz + 15f, 4.8f, r.Next(0, 6));           // ciftlik evi
                for (int k = 0; k < 14; k++) AddGTree(c, Gr(r, qx0 + 2f, mx), Gr(r, qz0 + 2f, qz1 - 2f), Gr(r, 0.9f, 1.5f), r.NextDouble() < 0.5);
            }
        }

        // ---------------------------------------------------------------- mesh
        GameObject BuildGChunk(GChunk c)
        {
            GameObject go = new GameObject("g_" + c.i + "_" + c.j);
            go.transform.SetParent(gRoot, false);
            MeshBuilder mb = new MeshBuilder(17);
            foreach (GBox b in c.boxes)
            {
                mb.Box(new Vector3(b.x0, 0f, b.z0), new Vector3(b.x1, b.h, b.z1), 5 + b.facade, 4, 1f / 6f, 1f / 6.4f, 0.1f);
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3((b.x0 + b.x1) * 0.5f, b.h * 0.5f, (b.z0 + b.z1) * 0.5f);
                bc.size = new Vector3(b.x1 - b.x0, b.h, b.z1 - b.z0);
            }
            foreach (Vector4 t in c.trees)
            {
                if (t.w > 0.5f) Pine(mb, new Vector3(t.x, 0f, t.y), t.z); else Tree(mb, new Vector3(t.x, 0f, t.y), t.z);
            }
            mb.Attach(go, BlockMats(), false);
            // zemin: ara yollar + seritler + tarlalar
            MeshBuilder fb = new MeshBuilder(8);
            float cx = c.cx, cz = c.cz;
            fb.Flat(0, cx - G_COL, c.z0, cx + G_COL, c.z1, 0.02f, 1f / 12f);
            fb.Flat(0, c.x0, cz - G_COL, c.x1, cz + G_COL, 0.021f, 1f / 12f);
            for (float z = c.z0 + 14f; z < c.z1 - 14f; z += 8f) fb.Flat(2, cx - 0.1f, z, cx + 0.1f, z + 4f, 0.03f, 1f);
            for (float x = c.x0 + 14f; x < c.x1 - 14f; x += 8f) fb.Flat(2, x, cz - 0.1f, x + 4f, cz + 0.1f, 0.031f, 1f);
            foreach (GFlat f in c.flats) fb.Flat(f.kind == 3 ? 6 : (f.kind == 4 ? 7 : 3 + f.kind), f.x0, f.z0, f.x1, f.z1, 0.035f + f.kind * 0.001f, f.kind == 3 ? 1f / 10f : 1f / 6f);
            fb.Make("zemin_ort", go.transform, new[] {
                Mats.Tex("asphalt", new Color(0.8f, 0.8f, 0.82f), 0.3f), Mats.Color(Color.white), Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f),
                Mats.Color(new Color(0.78f, 0.66f, 0.25f), 0f, 0.05f), Mats.Color(new Color(0.37f, 0.27f, 0.18f), 0f, 0.05f), Mats.Color(new Color(0.3f, 0.5f, 0.2f), 0f, 0.05f),
                Mats.Tex("asphalt", new Color(0.5f, 0.5f, 0.53f), 0.25f), Mats.Color(new Color(0.62f, 0.55f, 0.42f), 0f, 0.05f) }, false);
            return go;
        }

        // ---------------------------------------------------------------- harita (batı dokusu)
        void MakeMapW()
        {
            const float MPP = 4f;                         // 4 m / piksel
            int W = Mathf.RoundToInt((WMAP_X1 - WMAP_X0) / MPP), H = Mathf.RoundToInt((WMAP_Z1 - WMAP_Z0) / MPP);
            Color32[] px = new Color32[W * H];
            Color32 grass = new Color32(64, 96, 58, 255);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float wx = WMAP_X0 + x * MPP, wz = WMAP_Z0 + y * MPP;
                    Color32 col = grass;
                    if (wz > 664f)
                    {
                        float h = GroundHeight(wx, wz);
                        float k = Mathf.Clamp01(h / 150f);
                        col = new Color32((byte)Mathf.Lerp(64f, 150f, k), (byte)Mathf.Lerp(96f, 140f, k), (byte)Mathf.Lerp(58f, 128f, k), 255);
                        if (h > 175f) col = new Color32(235, 238, 242, 255);
                    }
                    px[y * W + x] = col;
                }
            Color32 road = new Color32(60, 63, 70, 255);
            System.Action<float, float, float, float, Color32> R = (x0, z0, x1, z1, col) =>
            {
                int a0 = Mathf.Clamp((int)((x0 - WMAP_X0) / MPP), 0, W - 1), a1 = Mathf.Clamp((int)((x1 - WMAP_X0) / MPP), 0, W - 1);
                int b0 = Mathf.Clamp((int)((z0 - WMAP_Z0) / MPP), 0, H - 1), b1 = Mathf.Clamp((int)((z1 - WMAP_Z0) / MPP), 0, H - 1);
                for (int y = b0; y <= b1; y++) for (int x = a0; x <= a1; x++) px[y * W + x] = col;
            };
            for (int i = 0; i < G_COLS; i++)
                for (int j = 0; j < G_ROWS; j++)
                {
                    GChunk c = gChunks[i, j];
                    if (c.dead) continue;
                    Generate(c);
                    R(c.x0, c.z0, c.x1, c.z1, grass);
                    R(c.cx - G_COL, c.z0, c.cx + G_COL, c.z1, road);
                    R(c.x0, c.cz - G_COL, c.x1, c.cz + G_COL, road);
                    foreach (GFlat f in c.flats)
                    {
                        Color32 fc = f.kind == 0 ? new Color32(190, 165, 70, 255) : f.kind == 1 ? new Color32(110, 82, 58, 255) : f.kind == 2 ? new Color32(88, 130, 60, 255) : f.kind == 3 ? new Color32(90, 90, 96, 255) : new Color32(160, 145, 110, 255);
                        R(f.x0, f.z0, f.x1, f.z1, fc);
                    }
                    foreach (Vector4 t in c.trees) R(t.x - 2.5f * t.z, t.y - 2.5f * t.z, t.x + 2.5f * t.z, t.y + 2.5f * t.z, t.w > 0.5f ? new Color32(30, 70, 36, 255) : new Color32(48, 100, 44, 255));
                    foreach (GBox b in c.boxes) R(b.x0, b.z0, b.x1, b.z1, new Color32(150, 148, 144, 255));
                }
            for (int i = 1; i < G_COLS; i++) R(GArtX(i) - G_ART, GArtZ(0), GArtX(i) + G_ART, GArtZ(i < G_MTN ? 6 : 8), road);
            for (int j = 0; j <= 8; j++) R(j == 4 ? -651f : (j >= 7 ? GArtX(G_MTN) : G_X0 - 8f), GArtZ(j) - G_ART, WORLD_W + 60f, GArtZ(j) + G_ART, road);
            // uretilen veriyi bellekte tutmayalim: parcalar yaklasinca yeniden uretilir
            for (int i = 0; i < G_COLS; i++) for (int j = 0; j < G_ROWS; j++) { GChunk c = gChunks[i, j]; c.boxes.Clear(); c.trees.Clear(); c.flats.Clear(); }
            City.StyleMap(px);
            mapTexW = new Texture2D(W, H, TextureFormat.RGB24, false);
            mapTexW.wrapMode = TextureWrapMode.Clamp;
            mapTexW.filterMode = FilterMode.Bilinear;
            mapTexW.SetPixels32(px);
            mapTexW.Apply(false, false);
        }

        /// <summary>Harita (ana + batı doku) cizimi: merkez (cx,cz), yari genislik "half" metre, ekran dikdortgeni r.</summary>
        public static void DrawMap(Rect r, float cx, float cz, float half)
        {
            if (I == null) return;
            DrawMapLayer(r, cx, cz, half, I.mapTex, MAP_CX - MAP_RANGE, MAP_CX + MAP_RANGE, -MAP_RANGE, MAP_RANGE);
            if (I.mapTexW != null) DrawMapLayer(r, cx, cz, half, I.mapTexW, WMAP_X0, WMAP_X1, WMAP_Z0, WMAP_Z1);
        }

        static void DrawMapLayer(Rect r, float cx, float cz, float half, Texture2D t, float tx0, float tx1, float tz0, float tz1)
        {
            if (t == null) return;
            float vx0 = cx - half, vx1 = cx + half, vz0 = cz - half, vz1 = cz + half;
            float ix0 = Mathf.Max(vx0, tx0), ix1 = Mathf.Min(vx1, tx1), iz0 = Mathf.Max(vz0, tz0), iz1 = Mathf.Min(vz1, tz1);
            if (ix1 <= ix0 || iz1 <= iz0) return;
            Rect sr = new Rect(r.x + (ix0 - vx0) / (2f * half) * r.width, r.y + (1f - (iz1 - vz0) / (2f * half)) * r.height,
                (ix1 - ix0) / (2f * half) * r.width, (iz1 - iz0) / (2f * half) * r.height);
            Rect uv = new Rect((ix0 - tx0) / (tx1 - tx0), (iz0 - tz0) / (tz1 - tz0), (ix1 - ix0) / (tx1 - tx0), (iz1 - iz0) / (tz1 - tz0));
            GUI.DrawTextureWithTexCoords(sr, t, uv);
        }
    }

    /// <summary>Bati bolgesinin parca yoneticisi: oyuncuya gore parcalari acip kapatir.</summary>
    public class GenisAkis : MonoBehaviour
    {
        float t = 10f;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t < 0.3f) return;
            t = 0f;
            if (City.I == null || Game.I == null || !Game.I.Loaded) return;
            City.I.GenisTick(Game.I.PlayerPos, 2);
        }
    }
}
