using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    public enum BlockKind { Buildings, Park, Parking, Police, Hospital }

    /// <summary>Izgara sehir: N x N blok, aralarda 4 serit yol, kaldirimlar, binalar, parklar, otoparklar.</summary>
    public partial class City : MonoBehaviour
    {
        public const int N = 7;
        public const float PITCH = 78f;
        public const float ROAD_HALF = 7f;
        public const float WALK = 4f;
        public const float LOT_HALF = 28f;
        public const float SLAB_HALF = 32f;
        public const float CURB = 0.15f;
        public const float EDGE = 300f;
        /// <summary>Katmanlar: uzakta cizilmeyen kucuk nesneler icin (Camera.layerCullDistances).</summary>
        public const int LayerCar = 9, LayerFurn = 10, LayerPeople = 11, LayerTree = 12;

        public static City I;
        public BlockKind[,] kinds = new BlockKind[N, N];
        public readonly List<Vector3> parkSpots = new List<Vector3>();
        public readonly List<float> parkYaw = new List<float>();
        public readonly List<Vector3> heroSpots = new List<Vector3>();
        public readonly List<float> heroYaw = new List<float>();
        public readonly List<Vector3> cashSpots = new List<Vector3>();
        public readonly List<Rect> buildingRects = new List<Rect>();
        public Vector3 policeSpawn, hospitalSpawn, playerStart;
        public float playerStartYaw;
        public Texture2D mapTex;
        Transform root;
        System.Random rnd;

        public static float R(int i) { return (i - N / 2f) * PITCH; }
        public static float BC(int b) { return (b - (N - 1) / 2f) * PITCH; }
        public static Vector3 Node(int i, int j) { return new Vector3(R(i), 0f, R(j)); }
        public static bool ValidNode(int i, int j) { return i >= 0 && i <= N && j >= 0 && j <= N; }
        public static Vector3 Dir(int d)
        {
            switch (d & 3)
            {
                case 0: return Vector3.right;
                case 1: return Vector3.forward;
                case 2: return Vector3.left;
                default: return Vector3.back;
            }
        }
        public static Vector3 RightOf(int d) { Vector3 f = Dir(d); return new Vector3(f.z, 0f, -f.x); }
        public static void Step(int d, out int di, out int dj)
        {
            Vector3 f = Dir(d);
            di = Mathf.RoundToInt(f.x);
            dj = Mathf.RoundToInt(f.z);
        }
        public static float LaneOff(int lane) { return lane == 0 ? 1.75f : 5.25f; }
        public static int NearestIndex(float c) { return Mathf.Clamp(Mathf.RoundToInt(c / PITCH + N / 2f), 0, N); }

        /// <summary>Bir noktadan en yakin yol dugumu.</summary>
        public static void NearestNode(Vector3 p, out int i, out int j)
        {
            i = NearestIndex(p.x);
            j = NearestIndex(p.z);
        }

        float Rf(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        int Ri(int a, int b) { return rnd.Next(a, b); }

        public void Build(int seed)
        {
            I = this;
            rnd = new System.Random(seed);
            root = transform;
            Gorunurluk.Temizle();
            AssignKinds();
            LoadProps();
            BuildGround();
            BuildRoads();
            for (int bx = 0; bx < N; bx++)
                for (int bz = 0; bz < N; bz++)
                    BuildBlock(bx, bz);
            BuildOuterRing();
            BuildOutskirts();
            BuildLamps();
            if (HasProps) BuildSignals();
            PlaceCones();
            BuildWalls();
            BuildGenis();
            MakeMap();
            Gorunurluk.Parcala(root.Find("static"));
            StaticBatchingUtility.Combine(root.Find("static").gameObject);
            Gorunurluk.Kur(gameObject, root.Find("static"), yesilRoot);
        }

        /// <summary>Yukleme ekrani icin parca parca kurulum (her adimda bir kare cizilir).</summary>
        public System.Collections.IEnumerator BuildRoutine(int seed, System.Action<float> prog)
        {
            I = this;
            rnd = new System.Random(seed);
            root = transform;
            Gorunurluk.Temizle();
            AssignKinds();
            LoadProps();
            prog(0.05f);
            yield return null;
            BuildGround();
            BuildRoads();
            prog(0.12f);
            yield return null;
            for (int bx = 0; bx < N; bx++)
            {
                for (int bz = 0; bz < N; bz++)
                    BuildBlock(bx, bz);
                prog(0.12f + 0.6f * (bx + 1) / N);
                yield return null;
            }
            BuildOuterRing();
            prog(0.74f);
            yield return null;
            BuildOutskirts();
            BuildLamps();
            if (HasProps) BuildSignals();
            PlaceCones();
            BuildWalls();
            BuildGenis();
            prog(0.78f);
            yield return null;
            MakeMap();
            Gorunurluk.Parcala(root.Find("static"));
            StaticBatchingUtility.Combine(root.Find("static").gameObject);
            Gorunurluk.Kur(gameObject, root.Find("static"), yesilRoot);
            prog(0.8f);
        }

        void AssignKinds()
        {
            for (int x = 0; x < N; x++)
                for (int z = 0; z < N; z++)
                    kinds[x, z] = BlockKind.Buildings;
            kinds[3, 3] = BlockKind.Park;
            kinds[0, 6] = BlockKind.Park;
            kinds[6, 0] = BlockKind.Park;
            kinds[2, 4] = BlockKind.Parking;
            kinds[4, 2] = BlockKind.Parking;
            kinds[5, 5] = BlockKind.Parking;
            kinds[5, 4] = BlockKind.Police;
            kinds[1, 2] = BlockKind.Hospital;
        }

        Transform Static()
        {
            Transform t = root.Find("static");
            if (t == null)
            {
                t = new GameObject("static").transform;
                t.SetParent(root, false);
            }
            return t;
        }

        void BuildGround()
        {
            MeshBuilder mb = new MeshBuilder(1);
            mb.Flat(0, -1400, -1400, 1400, 1400, -0.03f, 1f / 8f);
            mb.Flat(0, 1400, -1400, WORLD_E + 20f, 1400, -0.03f, 1f / 8f);
            mb.Flat(0, WORLD_W - 20f, -1400, -1400, 1400, -0.03f, 1f / 8f);
            mb.Make("zemin", Static(), new[] { Mats.Tex("grass", new Color(0.85f, 0.9f, 0.8f)) }, false);
            GameObject col = new GameObject("zemin_col");
            col.transform.SetParent(root, false);
            BoxCollider bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3((WORLD_E + WORLD_W) * 0.5f, -0.5f, 0);
            bc.size = new Vector3(WORLD_E - WORLD_W + 40f, 1f, 2800);
        }

        void BuildRoads()
        {
            // 0 = yol (serit dokusu), 1 = kavsak asfalti, 2 = beyaz cizgi, 3 = sari cizgi
            MeshBuilder mb = new MeshBuilder(4);
            float y = 0f, ly = 0.012f;
            for (int a = 0; a <= N; a++)
            {
                for (int s = 0; s < N; s++)
                {
                    float c = R(a), s0 = R(s) + ROAD_HALF, s1 = R(s + 1) - ROAD_HALF;
                    float L = s1 - s0, u1 = L / (2f * ROAD_HALF);
                    // X boyunca yol (z = c)
                    mb.Quad(0, new Vector3(s0, y, c - ROAD_HALF), new Vector3(s0, y, c + ROAD_HALF), new Vector3(s1, y, c + ROAD_HALF), new Vector3(s1, y, c - ROAD_HALF),
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
                    // Z boyunca yol (x = c)
                    mb.Quad(0, new Vector3(c + ROAD_HALF, y, s0), new Vector3(c - ROAD_HALF, y, s0), new Vector3(c - ROAD_HALF, y, s1), new Vector3(c + ROAD_HALF, y, s1),
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
                    // cizgiler
                    for (int k = 0; k < 2; k++)
                    {
                        float sg = k == 0 ? 1f : -1f;
                        // cift sari orta cizgi
                        mb.Flat(3, s0, c + sg * 0.12f - 0.06f, s1, c + sg * 0.12f + 0.06f, ly, 1f);
                        mb.Flat(3, c + sg * 0.12f - 0.06f, s0, c + sg * 0.12f + 0.06f, s1, ly, 1f);
                        // kesikli beyaz serit cizgisi
                        for (float t = s0 + 2f; t < s1 - 3f; t += 9f)
                        {
                            mb.Flat(2, t, c + sg * 3.5f - 0.07f, t + 3f, c + sg * 3.5f + 0.07f, ly, 1f);
                            mb.Flat(2, c + sg * 3.5f - 0.07f, t, c + sg * 3.5f + 0.07f, t + 3f, ly, 1f);
                        }
                    }
                }
            }
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    Vector3 n = Node(i, j);
                    mb.Flat(1, n.x - ROAD_HALF, n.z - ROAD_HALF, n.x + ROAD_HALF, n.z + ROAD_HALF, y, 1f / 7f);
                    // yaya gecitleri (zebra)
                    for (int d = 0; d < 4; d++)
                    {
                        int di, dj;
                        Step(d, out di, out dj);
                        if (!ValidNode(i + di, j + dj)) continue;
                        Vector3 f = Dir(d), r = RightOf(d);
                        for (float w = -ROAD_HALF + 0.8f; w < ROAD_HALF - 0.6f; w += 1.3f)
                        {
                            Vector3 p0 = n + f * (ROAD_HALF + 0.6f) + r * w, p1 = n + f * (ROAD_HALF + 3.4f) + r * (w + 0.65f);
                            mb.Flat(2, Mathf.Min(p0.x, p1.x), Mathf.Min(p0.z, p1.z), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.z, p1.z), ly, 1f);
                        }
                    }
                }
            mb.Make("yollar", Static(), new[] {
                Mats.Tex("road", Color.white, 0.34f), Mats.Tex("asphalt", Color.white, 0.3f),
                Mats.Color(new Color(0.92f, 0.92f, 0.9f), 0f, 0.3f), Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f) }, false);
        }

        Material[] blockMats;
        static readonly string[] facades = { "facade_ofis", "facade_tugla", "facade_apart", "facade_modern", "facade_beyaz", "facade_yesil" };

        Material[] BlockMats()
        {
            if (blockMats != null) return blockMats;
            // 0 kaldirim ust, 1 bordur, 2 cim, 3 asfalt, 4 cati, 5..10 cepheler, 11 agac govde, 12 yaprak, 13 beyaz cizgi, 14 metal, 15 polis mavi, 16 kirmizi isik
            List<Material> l = new List<Material>();
            l.Add(Mats.Tex("sidewalk", Color.white));
            l.Add(Mats.Color(new Color(0.62f, 0.62f, 0.6f)));
            l.Add(Mats.Tex("grass", Color.white));
            l.Add(Mats.Tex("asphalt", new Color(0.85f, 0.85f, 0.85f)));
            l.Add(Mats.Tex("roof", Color.white));
            foreach (string f in facades) l.Add(Mats.Tex(f, Color.white, 0.55f));
            l.Add(Mats.Color(new Color(0.36f, 0.25f, 0.16f)));
            l.Add(Mats.Agac());
            l.Add(Mats.Color(new Color(0.92f, 0.92f, 0.9f)));
            l.Add(Mats.Color(new Color(0.25f, 0.27f, 0.3f), 0.6f, 0.5f));
            l.Add(Mats.Emit(new Color(0.15f, 0.35f, 0.95f), 1.2f));
            l.Add(Mats.Emit(new Color(0.95f, 0.12f, 0.1f), 1.3f));
            blockMats = l.ToArray();
            return blockMats;
        }

        void Tree(MeshBuilder mb, Vector3 p, float s)
        {
            mb.AgacKart(12, p, 6.6f * s, false, Rf(0, 60));
        }

        void BuildBlock(int bx, int bz)
        {
            float cx = BC(bx), cz = BC(bz);
            BlockKind k = kinds[bx, bz];
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("blok_" + bx + "_" + bz);
            go.transform.SetParent(Static(), false);
            // kaldirim plakasi
            mb.Box(new Vector3(cx - SLAB_HALF, -0.1f, cz - SLAB_HALF), new Vector3(cx + SLAB_HALF, CURB, cz + SLAB_HALF), 1, -1, 1f, 1f, 0f);
            District dist = DistrictOf(bx, bz);
            bool modelOk = HasProps;
            if ((k == BlockKind.Buildings && !(modelOk && dist == District.Suburb)) || k == BlockKind.Police || k == BlockKind.Hospital)
                mb.Flat(0, cx - SLAB_HALF, cz - SLAB_HALF, cx + SLAB_HALF, cz + SLAB_HALF, CURB, 0.25f);
            else
            {
                // kaldirim halkasi + ic alan
                mb.Flat(0, cx - SLAB_HALF, cz - SLAB_HALF, cx + SLAB_HALF, cz - LOT_HALF, CURB, 0.25f);
                mb.Flat(0, cx - SLAB_HALF, cz + LOT_HALF, cx + SLAB_HALF, cz + SLAB_HALF, CURB, 0.25f);
                mb.Flat(0, cx - SLAB_HALF, cz - LOT_HALF, cx - LOT_HALF, cz + LOT_HALF, CURB, 0.25f);
                mb.Flat(0, cx + LOT_HALF, cz - LOT_HALF, cx + SLAB_HALF, cz + LOT_HALF, CURB, 0.25f);
                bool grass = k == BlockKind.Park || k == BlockKind.Buildings;
                mb.Flat(grass ? 2 : 3, cx - LOT_HALF, cz - LOT_HALF, cx + LOT_HALF, cz + LOT_HALF, CURB, grass ? 0.125f : 1f / 7f);
            }
            BoxCollider slab = go.AddComponent<BoxCollider>();
            slab.center = new Vector3(cx, (CURB - 0.1f) / 2f, cz);
            slab.size = new Vector3(SLAB_HALF * 2, CURB + 0.1f, SLAB_HALF * 2);

            // kaldirim agaclari ve esyalari
            if (modelOk) StreetFurniture(go, cx, cz, dist, k);
            else for (int side = 0; side < 4; side++)
                for (float t = -SLAB_HALF + 8f; t <= SLAB_HALF - 8f; t += 16f)
                {
                    if (rnd.NextDouble() < 0.25) continue;
                    Vector3 p = new Vector3(cx, CURB, cz);
                    float o = SLAB_HALF - 1.1f;
                    if (side == 0) p += new Vector3(t, 0, o);
                    else if (side == 1) p += new Vector3(t, 0, -o);
                    else if (side == 2) p += new Vector3(o, 0, t);
                    else p += new Vector3(-o, 0, t);
                    Tree(mb, p, Rf(0.8f, 1.1f));
                    BoxCollider tc = go.AddComponent<BoxCollider>();
                    tc.center = p + Vector3.up * 1.5f;
                    tc.size = new Vector3(0.45f, 3f, 0.45f);
                }

            if (k == BlockKind.Buildings)
            {
                if (!ModelBlock(bx, bz, cx, cz) && !(dist == District.Downtown && DowntownTower(cx, cz)))
                    Buildings(mb, go, cx, cz, -1);
            }
            else if (k == BlockKind.Police) Special(mb, go, cx, cz, true);
            else if (k == BlockKind.Hospital) Special(mb, go, cx, cz, false);
            else if (k == BlockKind.Park) Park(mb, go, cx, cz);
            else Parking(mb, cx, cz);

            mb.Attach(go, BlockMats());

            // nakit noktalari (kaldirim koseleri)
            if (rnd.NextDouble() < 0.6) cashSpots.Add(new Vector3(cx + (rnd.NextDouble() < 0.5 ? -1 : 1) * 30f, CURB + 0.7f, cz + Rf(-20, 20)));
        }

        void Building(MeshBuilder mb, GameObject go, float x0, float z0, float x1, float z1, float h, int facade)
        {
            float su = 1f / 6f, sv = 1f / 6.4f;
            mb.Box(new Vector3(x0, CURB, z0), new Vector3(x1, CURB + h, z1), 5 + facade, 4, su, sv, 1f / 10f, Rf(0, 1));
            // cati kenari (parapet)
            mb.Box(new Vector3(x0 - 0.25f, CURB + h, z0 - 0.25f), new Vector3(x1 + 0.25f, CURB + h + 0.6f, z1 + 0.25f), 1, -1, 0.5f, 0.5f, 0);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3((x0 + x1) / 2, CURB + h / 2, (z0 + z1) / 2);
            bc.size = new Vector3(x1 - x0, h, z1 - z0);
            buildingRects.Add(Rect.MinMaxRect(x0, z0, x1, z1));
            Gorunurluk.EngelEkle(x0, z0, x1, z1, CURB + h);
            // catida klima/kule
            if (h > 20 && rnd.NextDouble() < 0.7)
            {
                float w = Mathf.Min(x1 - x0, z1 - z0) * 0.3f;
                float mx = (x0 + x1) / 2 + Rf(-2, 2), mz = (z0 + z1) / 2 + Rf(-2, 2);
                mb.Box(new Vector3(mx - w / 2, CURB + h, mz - w / 2), new Vector3(mx + w / 2, CURB + h + Rf(2, 5), mz + w / 2), 1, 4, 0.5f, 0.5f, 0.1f);
            }
        }

        void Buildings(MeshBuilder mb, GameObject go, float cx, float cz, int forceFacade)
        {
            float dist = new Vector2(cx, cz).magnitude;
            float baseH = Mathf.Lerp(70f, 14f, Mathf.Clamp01(dist / 260f));
            int pattern = Ri(0, 4);
            List<Rect> parcels = new List<Rect>();
            float L = LOT_HALF;
            if (pattern == 0) parcels.Add(Rect.MinMaxRect(cx - L + 4, cz - L + 4, cx + L - 4, cz + L - 4));
            else if (pattern == 1)
            {
                parcels.Add(Rect.MinMaxRect(cx - L, cz - L, cx - 1.5f, cz + L));
                parcels.Add(Rect.MinMaxRect(cx + 1.5f, cz - L, cx + L, cz + L));
            }
            else if (pattern == 2)
            {
                parcels.Add(Rect.MinMaxRect(cx - L, cz - L, cx + L, cz - 1.5f));
                parcels.Add(Rect.MinMaxRect(cx - L, cz + 1.5f, cx - 1.5f, cz + L));
                parcels.Add(Rect.MinMaxRect(cx + 1.5f, cz + 1.5f, cx + L, cz + L));
            }
            else
            {
                for (int a = 0; a < 2; a++)
                    for (int b = 0; b < 2; b++)
                        parcels.Add(Rect.MinMaxRect(cx - L + a * (L + 1.5f), cz - L + b * (L + 1.5f), cx - 1.5f + a * (L + 1.5f), cz - 1.5f + b * (L + 1.5f)));
            }
            foreach (Rect r in parcels)
            {
                float m = 1.5f;
                float h = Mathf.Clamp(baseH * Rf(0.55f, 1.35f) * (pattern == 0 ? 1.3f : 1f), 9f, 95f);
                h = Mathf.Round(h / 3.2f) * 3.2f;
                int f = forceFacade >= 0 ? forceFacade : Ri(0, facades.Length);
                Building(mb, go, r.xMin + m, r.yMin + m, r.xMax - m, r.yMax - m, h, f);
            }
        }

        void Special(MeshBuilder mb, GameObject go, float cx, float cz, bool police)
        {
            // ana bina
            Building(mb, go, cx - 18, cz - 10, cx + 18, cz + 22, police ? 16f : 22.4f, 4);
            // tabela / isaret
            if (police)
            {
                mb.Box(new Vector3(cx - 8, CURB + 10, cz - 10.6f), new Vector3(cx + 8, CURB + 12.5f, cz - 10f), 15, 15, 0.1f, 0.1f, 0.1f);
                policeSpawn = new Vector3(cx, CURB + 0.1f, cz - 26f);
            }
            else
            {
                mb.Box(new Vector3(cx - 1, CURB + 14, cz - 10.6f), new Vector3(cx + 1, CURB + 20, cz - 10f), 16, 16, 0.1f, 0.1f, 0.1f);
                mb.Box(new Vector3(cx - 3, CURB + 16, cz - 10.6f), new Vector3(cx + 3, CURB + 18, cz - 10f), 16, 16, 0.1f, 0.1f, 0.1f);
                hospitalSpawn = new Vector3(cx, CURB + 0.1f, cz - 26f);
            }
            // on avlu otopark cizgileri
            for (int s = -4; s <= 4; s++)
            {
                float x = cx + s * 3.2f;
                mb.Flat(13, x - 0.06f, cz - 26, x + 0.06f, cz - 20, CURB + 0.01f, 1f);
                if (s < 4 && (s + 4) % 3 == 1)
                {
                    parkSpots.Add(new Vector3(x + 1.6f, CURB + 0.05f, cz - 23));
                    parkYaw.Add(0f);
                }
            }
        }

        void Park(MeshBuilder mb, GameObject go, float cx, float cz)
        {
            if (HasProps) ParkModels(cx, cz);
            else for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3(cx + Rf(-24, 24), CURB, cz + Rf(-24, 24));
                if (Mathf.Abs(p.x - cx) < 10 && Mathf.Abs(p.z - cz) < 14) continue;
                Tree(mb, p, Rf(0.9f, 1.4f));
                BoxCollider tc = go.AddComponent<BoxCollider>();
                tc.center = p + Vector3.up * 1.5f;
                tc.size = new Vector3(0.5f, 3f, 0.5f);
            }
            // atlama rampasi
            float yaw = Ri(0, 4) * 90f;
            Ramp(go.transform, new Vector3(cx, CURB, cz), yaw);
            heroSpots.Add(new Vector3(cx + 6f, CURB + 0.05f, cz - 18f));
            heroYaw.Add(yaw);
            cashSpots.Add(new Vector3(cx, CURB + 3.2f, cz));
        }

        void Ramp(Transform parent, Vector3 c, float yaw)
        {
            MeshBuilder mb = new MeshBuilder(1);
            float w = 3.5f, l = 11f, h = 2.6f;
            Vector3 a = new Vector3(-w, 0, -l / 2), b = new Vector3(w, 0, -l / 2), tA = new Vector3(-w, h, l / 2), tB = new Vector3(w, h, l / 2);
            Vector3 eA = new Vector3(-w, 0, l / 2), eB = new Vector3(w, 0, l / 2);
            mb.Quad(0, a, tA, tB, b, new Vector2(0, 0), new Vector2(0, 2), new Vector2(1, 2), new Vector2(1, 0));
            mb.Quad(0, eB, tB, tA, eA, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(0, b, tB, eB, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(0, eA, tA, a, eA, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            GameObject go = mb.Make("rampa", parent, new[] { Mats.Tex("asphalt", new Color(0.75f, 0.7f, 0.2f)) });
            go.transform.position = c;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        }

        void Parking(MeshBuilder mb, float cx, float cz)
        {
            for (int row = 0; row < 2; row++)
            {
                float rz = cz + (row == 0 ? -14f : 14f);
                for (int s = 0; s <= 14; s++)
                {
                    float x = cx - 24f + s * 3.4f;
                    mb.Flat(13, x - 0.06f, rz - 6f, x + 0.06f, rz + 6f, CURB + 0.01f, 1f);
                    if (s < 14)
                    {
                        parkSpots.Add(new Vector3(x + 1.7f, CURB + 0.05f, rz));
                        parkYaw.Add(row == 0 ? 0f : 180f);
                    }
                }
            }
            heroSpots.Add(new Vector3(cx, CURB + 0.05f, cz));
            heroYaw.Add(90f);
        }

        void BuildOuterRing()
        {
            MeshBuilder mb = new MeshBuilder(17);
            GameObject go = new GameObject("dis_halka");
            go.transform.SetParent(Static(), false);
            float inner = R(N) + ROAD_HALF, outer = inner + WALK;
            for (int s = 0; s < 4; s++)
            {
                // kenar boyunca parcalar: sehir cikislarinda bosluk
                float lo = s < 2 ? -outer : -inner, hi = s < 2 ? outer : inner;
                List<float> cuts = new List<float> { lo };
                for (int e = 0; e < 4; e++) if (exitSide[e] == s) { cuts.Add(exitT[e] - ROAD_HALF); cuts.Add(exitT[e] + ROAD_HALF); }
                cuts.Add(hi);
                for (int c = 0; c + 1 < cuts.Count; c += 2)
                {
                    float t0 = cuts[c], t1 = cuts[c + 1];
                    Vector3 min, max;
                    if (s == 0) { min = new Vector3(t0, -0.1f, inner); max = new Vector3(t1, CURB, outer); }
                    else if (s == 1) { min = new Vector3(t0, -0.1f, -outer); max = new Vector3(t1, CURB, -inner); }
                    else if (s == 2) { min = new Vector3(inner, -0.1f, t0); max = new Vector3(outer, CURB, t1); }
                    else { min = new Vector3(-outer, -0.1f, t0); max = new Vector3(-inner, CURB, t1); }
                    mb.Box(min, max, 1, 0, 1, 1, 0.25f);
                    BoxCollider bc = go.AddComponent<BoxCollider>();
                    bc.center = (min + max) / 2;
                    bc.size = max - min;
                }
            }
            // disarida agac siralari ve alcak binalar
            for (float t = -outer; t <= outer; t += 14f)
            {
                for (int s = 0; s < 4; s++)
                {
                    float o = outer + 7f + Rf(-1, 3);
                    Vector3 p = s == 0 ? new Vector3(t, 0, o) : s == 1 ? new Vector3(t, 0, -o) : s == 2 ? new Vector3(o, 0, t) : new Vector3(-o, 0, t);
                    if (InExit(s, t, 5f)) continue;
                    Tree(mb, p, Rf(1.1f, 1.6f));
                }
            }
            for (int k = 0; k < 40; k++)
            {
                float t = Rf(-outer, outer), o = outer + Rf(26, 70);
                int s = k % 4;
                Vector3 p = s == 0 ? new Vector3(t, 0, o) : s == 1 ? new Vector3(t, 0, -o) : s == 2 ? new Vector3(o, 0, t) : new Vector3(-o, 0, t);
                float w = Rf(10, 22), d = Rf(10, 22), h = Rf(8, 30);
                if (InExit(s, t, 16f)) continue;
                mb.Box(new Vector3(p.x - w / 2, 0, p.z - d / 2), new Vector3(p.x + w / 2, h, p.z + d / 2), 5 + Ri(0, 6), 4, 1f / 6f, 1f / 6.4f, 0.1f);
            }
            mb.Attach(go, BlockMats());
        }

        void BuildLamps()
        {
            // sokak lambalari: kirilabilir, ortak mesh -> dinamik batching
            MeshBuilder mb = new MeshBuilder(1);
            mb.Box(new Vector3(-0.09f, 0, -0.09f), new Vector3(0.09f, 6.5f, 0.09f), 0, 0, 1, 1, 1);
            mb.Box(new Vector3(-0.06f, 6.3f, 0f), new Vector3(0.06f, 6.45f, 2.2f), 0, 0, 1, 1, 1);
            mb.Box(new Vector3(-0.22f, 6.15f, 1.9f), new Vector3(0.22f, 6.35f, 2.5f), 0, 0, 1, 1, 1);
            Mesh lamp = mb.Build("lamba");
            Material lm = Mats.Color(new Color(0.22f, 0.23f, 0.25f), 0.5f, 0.45f);
            Material[] lampMats = null;
            GameObject lamps = new GameObject("lambalar");
            lamps.transform.SetParent(root, false);
            // gercekci sokak lambasi modeli varsa onu kullan
            GameObject lampPf = null;
            if (propPf != null) propPf.TryGetValue("r_lamp", out lampPf);
            if (lampPf != null)
            {
                MeshFilter lmf = lampPf.GetComponent<MeshFilter>();
                if (lmf != null) lamp = lmf.sharedMesh;
                MeshRenderer lmr = lampPf.GetComponent<MeshRenderer>();
                if (lmr != null) lampMats = lmr.sharedMaterials;
            }
            float o = ROAD_HALF + 1.2f;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    Vector3 n = Node(i, j);
                    for (int c = 0; c < 2; c++)
                    {
                        Vector3 p = n + (c == 0 ? new Vector3(o, CURB, o) : new Vector3(-o, CURB, -o));
                        float yaw = c == 0 ? 225f : 45f;
                        LambaKoy(lamps.transform, lamp, lampMats, lm, p, yaw);
                    }
                }
            // cadde boyunca karsilikli kaydirmali lambalar: gece yol aydinlik gorunur (isiklar tek mesh, bkz. Gece)
            float kn = ROAD_HALF + 0.75f;
            for (int a = 0; a <= N; a++)
                for (int b = 0; b < N; b++)
                    for (int c = 0; c < 2; c++)
                    {
                        float yan = a == 0 ? 1f : (a == N ? -1f : (c == 0 ? 1f : -1f));
                        float bo = BC(b) + (c == 0 ? -12f : 12f);
                        LambaKoy(lamps.transform, lamp, lampMats, lm, new Vector3(bo, CURB, R(a) + yan * kn), yan > 0f ? 180f : 0f);
                        LambaKoy(lamps.transform, lamp, lampMats, lm, new Vector3(R(a) + yan * kn, CURB, bo), yan > 0f ? 270f : 90f);
                    }
        }

        void LambaKoy(Transform ust, Mesh lamp, Material[] lampMats, Material lm, Vector3 p, float yaw)
        {
            GameObject g = new GameObject("lamba");
            g.transform.SetParent(ust, false);
            g.transform.position = p;
            g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            g.AddComponent<MeshFilter>().sharedMesh = lamp;
            MeshRenderer gmr = g.AddComponent<MeshRenderer>();
            if (lampMats != null) gmr.sharedMaterials = lampMats; else gmr.sharedMaterial = lm;
            BoxCollider bc = g.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 3.2f, 0);
            bc.size = new Vector3(0.3f, 6.4f, 0.3f);
            bc.isTrigger = true;
            g.AddComponent<Breakable>().mass = 60f;
            g.layer = LayerFurn;
        }

        void Cone(Transform parent, GameObject prefab, Vector3 p)
        {
            if (prefab == null) return;
            GameObject g = Instantiate(prefab, p, Quaternion.Euler(0, Rf(0, 360), 0), parent);
            BoxCollider bc = g.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.3f, 0);
            bc.size = new Vector3(0.45f, 0.6f, 0.45f);
            bc.isTrigger = true;
            g.AddComponent<Breakable>().mass = 4f;
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerFurn;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void PlaceCones()
        {
            GameObject prefab = Resources.Load<GameObject>("Cars/yol_konisi");
            GameObject parent = new GameObject("koniler");
            parent.transform.SetParent(root, false);
            // yol calismasi: dis seritte koni siralari
            for (int k = 0; k < 6; k++)
            {
                int a = Ri(0, N + 1), s = Ri(0, N);
                bool alongX = rnd.NextDouble() < 0.5;
                float side = rnd.NextDouble() < 0.5 ? 1f : -1f;
                float c = R(a), s0 = R(s) + ROAD_HALF + 12f;
                for (int i = 0; i < 7; i++)
                {
                    float t = s0 + i * 3.5f;
                    float off = side * (5.6f - Mathf.Clamp01(i / 3f) * 1.2f);
                    Vector3 p = alongX ? new Vector3(t, 0f, c + off) : new Vector3(c + off, 0f, t);
                    Cone(parent.transform, prefab, p);
                }
            }
            // otopark girislerinde
            for (int bx = 0; bx < N; bx++)
                for (int bz = 0; bz < N; bz++)
                    if (kinds[bx, bz] == BlockKind.Parking || kinds[bx, bz] == BlockKind.Park)
                        for (int i = 0; i < 4; i++)
                            Cone(parent.transform, prefab, new Vector3(BC(bx) + Rf(-20, 20), CURB, BC(bz) + (i % 2 == 0 ? -5f : 5f) + Rf(-1, 1)));
        }

        void BuildWalls()
        {
            float e = WORLD, xm = (WORLD_E + WORLD_W) * 0.5f, xw = WORLD_E - WORLD_W + 4f;
            for (int s = 0; s < 4; s++)
            {
                GameObject w = new GameObject("duvar");
                w.transform.SetParent(root, false);
                BoxCollider bc = w.AddComponent<BoxCollider>();
                bool alongX = s < 2;
                float sg = s % 2 == 0 ? 1 : -1;
                // dag arazisi kenarda 250 m'ye kadar yukseliyor: duvar onu da kapatmali (eskiden 30 m'de bitiyor, dagdan disari dusuluyordu)
                // dogu siniri denizde (ada icin) daha uzakta
                bc.center = alongX ? new Vector3(xm, 190, sg * e) : new Vector3(sg > 0 ? WORLD_E : WORLD_W, 190, 0);
                bc.size = alongX ? new Vector3(xw, 420, 2) : new Vector3(2, 420, 2 * e + 4);
            }
        }

        // ---------------- harita dokusu ----------------
        public const float MAP_RANGE = 1850f, MAP_CX = 460f;   // harita dokusu: x -1390..2310, z -1850..1850

        public static Vector2 MapUV(Vector3 p)
        {
            return new Vector2((p.x - MAP_CX + MAP_RANGE) / (2 * MAP_RANGE), (p.z + MAP_RANGE) / (2 * MAP_RANGE));
        }

        /// <summary>Harita dokusunu GTA tarzi (acik gri-mavi, beyaz yollar) boyar.</summary>
        public static void StyleMap(Color32[] px)
        {
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                int r = c.r, g = c.g, b = c.b;
                Color32 o;
                if (r == 60 && g == 63 && b == 70) o = new Color32(252, 252, 247, 255);                 // yol
                else if (r == 150 && g == 150 && b == 146) o = new Color32(212, 210, 202, 255);         // kaldirim
                else if (r == 118 && g == 122 && b == 130) o = new Color32(194, 197, 204, 255);         // arsa
                else if (r == 82 && g == 86 && b == 100) o = new Color32(148, 154, 172, 255);           // bina
                else if (r == 96 && g == 100 && b == 108) o = new Color32(174, 176, 184, 255);          // otopark
                else if ((r == 78 && g == 138 && b == 62) || (r == 88 && g == 130 && b == 60) || (r == 96 && g == 140 && b == 78)) o = new Color32(150, 192, 128, 255);   // park
                else if ((r == 56 && g == 84 && b == 52) || (r == 64 && g == 96 && b == 58)) o = new Color32(134, 162, 122, 255);       // cevre cimi
                else if (b > r + 30 && b > g + 5) o = new Color32(98, 152, 212, 255);                   // su
                else if (r > 225 && g > 225 && b > 225) o = c;                                           // kar
                else
                {
                    float gr = (r + g + b) / 3f;
                    o = new Color32((byte)Mathf.Min(255, (r * 0.65f + gr * 0.35f) * 1.2f + 14f), (byte)Mathf.Min(255, (g * 0.65f + gr * 0.35f) * 1.2f + 14f), (byte)Mathf.Min(255, (b * 0.65f + gr * 0.35f) * 1.2f + 14f), 255);
                }
                px[i] = o;
            }
        }

        void MakeMap()
        {
            int S = 2560;
            float k = S / (2 * MAP_RANGE);
            Color32[] px = new Color32[S * S];
            Color32 outside = new Color32(56, 84, 52, 255), road = new Color32(60, 63, 70, 255), walk = new Color32(150, 150, 146, 255),
                lot = new Color32(118, 122, 130, 255), bld = new Color32(82, 86, 100, 255), park = new Color32(78, 138, 62, 255), parking = new Color32(96, 100, 108, 255),
                pol = new Color32(60, 90, 200, 255), hos = new Color32(220, 80, 80, 255);
            for (int i = 0; i < px.Length; i++) px[i] = outside;
            PaintOutskirts(px, S, k, MAP_RANGE);
            PaintExtras(px, S, k, MAP_RANGE);
            System.Action<float, float, float, float, Color32> fill = (x0, z0, x1, z1, c) =>
            {
                int a0 = Mathf.Clamp((int)((x0 - MAP_CX + MAP_RANGE) * k), 0, S - 1), a1 = Mathf.Clamp((int)((x1 - MAP_CX + MAP_RANGE) * k), 0, S - 1);
                int b0 = Mathf.Clamp((int)((z0 + MAP_RANGE) * k), 0, S - 1), b1 = Mathf.Clamp((int)((z1 + MAP_RANGE) * k), 0, S - 1);
                for (int y = b0; y <= b1; y++)
                    for (int x = a0; x <= a1; x++) px[y * S + x] = c;
            };
            float outer = R(N) + ROAD_HALF + WALK;
            fill(-outer, -outer, outer, outer, walk);
            float rr = R(N) + ROAD_HALF;
            fill(-rr, -rr, rr, rr, road);
            for (int bx = 0; bx < N; bx++)
                for (int bz = 0; bz < N; bz++)
                {
                    float cx = BC(bx), cz = BC(bz);
                    fill(cx - SLAB_HALF, cz - SLAB_HALF, cx + SLAB_HALF, cz + SLAB_HALF, walk);
                    BlockKind kd = kinds[bx, bz];
                    Color32 c = kd == BlockKind.Park ? park : kd == BlockKind.Parking ? parking : lot;
                    if (kd == BlockKind.Buildings && HasProps)
                    {
                        District dd = DistrictOf(bx, bz);
                        if (dd == District.Suburb) c = new Color32(96, 140, 78, 255);
                        else if (dd == District.Industrial) c = new Color32(110, 106, 96, 255);
                    }
                    fill(cx - LOT_HALF, cz - LOT_HALF, cx + LOT_HALF, cz + LOT_HALF, c);
                }
            foreach (Rect r in buildingRects) fill(r.xMin, r.yMin, r.xMax, r.yMax, bld);
            for (int bx = 0; bx < N; bx++)
                for (int bz = 0; bz < N; bz++)
                {
                    if (kinds[bx, bz] == BlockKind.Police) fill(BC(bx) - 6, BC(bz) - 2, BC(bx) + 6, BC(bz) + 10, pol);
                    if (kinds[bx, bz] == BlockKind.Hospital) fill(BC(bx) - 6, BC(bz) - 2, BC(bx) + 6, BC(bz) + 10, hos);
                }
            StyleMap(px);
            mapTex = new Texture2D(S, S, TextureFormat.RGB24, false);
            mapTex.wrapMode = TextureWrapMode.Clamp;
            mapTex.filterMode = FilterMode.Bilinear;
            mapTex.SetPixels32(px);
            mapTex.Apply(false, true);
        }

        // ---------------- yardimcilar ----------------
        public static bool OnRoad(Vector3 p)
        {
            float rr = R(N) + ROAD_HALF;
            if (Mathf.Abs(p.x) > rr || Mathf.Abs(p.z) > rr) return false;
            float fx = Mathf.Abs(Mathf.Repeat(p.x - R(0) + PITCH / 2, PITCH) - PITCH / 2);
            float fz = Mathf.Abs(Mathf.Repeat(p.z - R(0) + PITCH / 2, PITCH) - PITCH / 2);
            return fx < ROAD_HALF || fz < ROAD_HALF;
        }

        /// <summary>Rastgele bir serit noktasi: segment (a ekseni, s segment), yon, serit.</summary>
        public static void RandomLane(System.Random r, out int ti, out int tj, out int dir, out int lane, out Vector3 pos)
        {
            dir = r.Next(0, 4);
            lane = r.Next(0, 2);
            int a = r.Next(0, N + 1), s = r.Next(0, N);
            Vector3 f = Dir(dir);
            // segment: eksen dir'e gore
            int si, sj, ei, ej;
            if (dir == 0 || dir == 2) { si = s; sj = a; ei = s + 1; ej = a; }
            else { si = a; sj = s; ei = a; ej = s + 1; }
            if (dir == 2 || dir == 3) { int t = si; si = ei; ei = t; t = sj; sj = ej; ej = t; }
            ti = ei; tj = ej;
            Vector3 p0 = Node(si, sj) + f * (ROAD_HALF + 4f), p1 = Node(ei, ej) - f * (ROAD_HALF + 10f);
            pos = Vector3.Lerp(p0, p1, (float)r.NextDouble()) + RightOf(dir) * LaneOff(lane);
        }
    }
}
