using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Buyuyen harita: dogu denizinde ada (feribotla), sahil yolu ve plaj, cok katli otopark, araba bulusma alani,
    /// arabali sinema, arabali fast food (drive-thru), oto yikama.
    /// </summary>
    public partial class City
    {
        public const float WORLD_E = 2300f;                           // dogu siniri (deniz + ada)
        public static readonly Vector3 IslandC = new Vector3(1840f, 0f, -480f);
        public const float ISL_HX = 210f, ISL_HZ = 170f, ISL_Y = 0.14f;
        public static readonly Vector3 GarageC = new Vector3(-470f, 0f, -112f);
        public static readonly Vector3 MeetC = new Vector3(-470f, 0f, 48f);
        public static readonly Vector3 CinemaC = new Vector3(150f, 0f, -470f);
        public static readonly Vector3 ThruC = new Vector3(-95f, 0f, -470f);
        public static readonly Vector3 WashC = new Vector3(62f, 0f, 455f);
        public static Vector3 FerryMain = new Vector3(1122f, 0.2f, -24f), FerryIsland;
        public static Vector3 BeachC = new Vector3(1120f, 0f, -440f);
        public const float BEACH_Z0 = -700f, BEACH_Z1 = -180f, BEACH_X1 = 1162f;
        public static Vector3 ThruWindow, WashIn, WashOut, CinemaScreen;
        public static readonly List<Rect> reserved = new List<Rect>();

        public static bool InWorld(Vector3 p, float pad = 4f)
        {
            return p.x > WORLD_W - pad && p.x < WORLD_E + pad && Mathf.Abs(p.z) < WORLD + pad;
        }

        public static bool OnIsland(Vector3 p)
        {
            return Mathf.Abs(p.x - IslandC.x) < ISL_HX && Mathf.Abs(p.z - IslandC.z) < ISL_HZ;
        }

        static bool Reserved(Vector3 q)
        {
            foreach (Rect r in reserved) if (r.Contains(new Vector2(q.x, q.z))) return true;
            return false;
        }

        static void InitReserved()
        {
            reserved.Clear();
            reserved.Add(Rect.MinMaxRect(GarageC.x - 40f, GarageC.z - 40f, GarageC.x + 40f, -32f));
            reserved.Add(Rect.MinMaxRect(MeetC.x - 85f, -32f, MeetC.x + 85f, MeetC.z + 80f));
            reserved.Add(Rect.MinMaxRect(46f, CinemaC.z - 100f, CinemaC.x + 110f, CinemaC.z + 100f));
            reserved.Add(Rect.MinMaxRect(ThruC.x - 60f, ThruC.z - 50f, 32f, ThruC.z + 50f));
            reserved.Add(Rect.MinMaxRect(-32f, WashC.z - 40f, WashC.x + 50f, WashC.z + 40f));
            reserved.Add(Rect.MinMaxRect(40f, 525f, 85f, 572f));   // dyno
            reserved.Add(Rect.MinMaxRect(Akrobasi.C.x - 110f, Akrobasi.C.z - 120f, Akrobasi.C.x + 110f, Akrobasi.C.z + 120f));
            reserved.Add(Rect.MinMaxRect(1000f, BEACH_Z0 - 20f, 1400f, BEACH_Z1 + 20f));
        }

        /// <summary>Yeni yollar (yol meshlerinden once eklenir).</summary>
        void AddCoastRoads()
        {
            InitReserved();
            List<Vector3> cp = new List<Vector3> {
                new Vector3(TownR(2), 0, TownZ(0) - TOWN_ROAD), new Vector3(1048, 0, -150), new Vector3(1072, 0, -340), new Vector3(1078, 0, -540),
                new Vector3(1062, 0, -740), new Vector3(985, 0, -860), new Vector3(830, 0, -870), new Vector3(700, 0, -770), new Vector3(604, 0, -606) };
            AddRoad("Sahil yolu", CatmullRom(cp, false, 6f), LINK_HALF, false);
            // ada cevre yolu
            List<Vector3> ip = new List<Vector3>();
            float ax = ISL_HX - 40f, az = ISL_HZ - 40f;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                // yuvarlatilmis dikdortgen
                float k = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 4f) + Mathf.Pow(Mathf.Abs(s), 4f), 0.25f);
                ip.Add(new Vector3(IslandC.x + c * ax * k, ISL_Y, IslandC.z + s * az * k));
            }
            RoadPath isl = AddRoad("Ada yolu", CatmullRom(ip, true, 6f), LINK_HALF, true);
            List<Vector3> link = Line(new Vector3(IslandC.x - ISL_HX + 14f, ISL_Y, IslandC.z), new Vector3(IslandC.x - ax, ISL_Y, IslandC.z), 6f);
            AddRoad("Feribot iskelesi yolu", link, LINK_HALF, false);
            FerryIsland = new Vector3(IslandC.x - ISL_HX + 6f, ISL_Y + 0.2f, IslandC.z);
            AddRoad("Akrobasi yolu", Line(new Vector3(-HW_A - HW_HALF + 0.5f, 0, Akrobasi.C.z), new Vector3(Akrobasi.C.x + 100f, 0, Akrobasi.C.z), 6f), LINK_HALF, false);
        }

        /// <summary>Tum yeni mekanlar (yol meshlerinden sonra).</summary>
        void BuildExtras()
        {
            Material[] bm = BlockMats();
            BuildIsland(bm);
            BuildBeach(bm);
            BuildGarage(bm);
            BuildMeet(bm);
            BuildCinema(bm);
            BuildThru(bm);
            BuildWash(bm);
            Akrobasi.Build(Static());
        }

        static BoxCollider Col(GameObject go, Vector3 min, Vector3 max)
        {
            BoxCollider b = go.AddComponent<BoxCollider>();
            b.center = (min + max) * 0.5f;
            b.size = max - min;
            return b;
        }

        static void ColRot(Transform parent, Vector3 center, Vector3 size, Quaternion rot)
        {
            GameObject g = new GameObject("rampa_col");
            g.transform.SetParent(parent, false);
            g.transform.position = center;
            g.transform.rotation = rot;
            g.AddComponent<BoxCollider>().size = size;
        }

        // ---------------------------------------------------------------- ada
        void BuildIsland(Material[] bm)
        {
            GameObject go = new GameObject("ada");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float x0 = IslandC.x - ISL_HX, x1 = IslandC.x + ISL_HX, z0 = IslandC.z - ISL_HZ, z1 = IslandC.z + ISL_HZ;
            // kum kenar + cim ic
            mb.Box(new Vector3(x0, -2f, z0), new Vector3(x1, ISL_Y - 0.01f, z1), 1, 0, 0.2f, 0.2f, 1f / 6f);
            mb.Flat(2, x0 + 22f, z0 + 22f, x1 - 22f, z1 - 22f, ISL_Y, 1f / 8f);
            Col(go, new Vector3(x0, -2f, z0), new Vector3(x1, ISL_Y, z1));
            // gorunmez kiyi duvari (denize dusmeyi onler), iskele tarafinda feribot icin aralik yok: feribot zaten bolgeden alir
            Col(go, new Vector3(x0 - 2f, 0f, z0), new Vector3(x0, 30f, IslandC.z - 9f));
            Col(go, new Vector3(x0 - 2f, 0f, IslandC.z + 9f), new Vector3(x0, 30f, z1));
            Col(go, new Vector3(x1, 0f, z0), new Vector3(x1 + 2f, 30f, z1));
            Col(go, new Vector3(x0, 0f, z0 - 2f), new Vector3(x1, 30f, z0));
            Col(go, new Vector3(x0, 0f, z1), new Vector3(x1, 30f, z1 + 2f));
            // iskele
            mb.Box(new Vector3(x0 - 34f, -0.4f, IslandC.z - 9f), new Vector3(x0 + 2f, ISL_Y + 0.05f, IslandC.z + 9f), 1, 0, 1f, 1f, 0.25f);
            Col(go, new Vector3(x0 - 34f, -0.4f, IslandC.z - 9f), new Vector3(x0 + 2f, ISL_Y + 0.05f, IslandC.z + 9f));
            Col(go, new Vector3(x0 - 36f, 0f, IslandC.z - 9f), new Vector3(x0 - 34f, 6f, IslandC.z + 9f));
            Col(go, new Vector3(x0 - 34f, 0f, IslandC.z - 11f), new Vector3(x0, 6f, IslandC.z - 9f));
            Col(go, new Vector3(x0 - 34f, 0f, IslandC.z + 9f), new Vector3(x0, 6f, IslandC.z + 11f));
            FerryIsland = new Vector3(x0 - 22f, ISL_Y + 0.25f, IslandC.z);
            // deniz feneri (kirmizi-beyaz)
            Vector3 lh = new Vector3(x1 - 34f, ISL_Y, z1 - 34f);
            for (int i = 0; i < 6; i++)
            {
                float r = 3.2f - i * 0.25f;
                mb.Box(new Vector3(lh.x - r, ISL_Y + i * 4f, lh.z - r), new Vector3(lh.x + r, ISL_Y + i * 4f + 4f, lh.z + r), i % 2 == 0 ? 13 : 16, 13, 0.5f, 0.5f, 0.5f);
            }
            mb.Box(new Vector3(lh.x - 2f, ISL_Y + 24f, lh.z - 2f), new Vector3(lh.x + 2f, ISL_Y + 27f, lh.z + 2f), 14, 14, 1f, 1f, 1f);
            Col(go, new Vector3(lh.x - 3.2f, 0f, lh.z - 3.2f), new Vector3(lh.x + 3.2f, 27f, lh.z + 3.2f));
            // yazlik evler ve palmiye benzeri agaclar
            System.Random r2 = new System.Random(77);
            for (int k = 0; k < 14; k++)
            {
                float a = k / 14f * Mathf.PI * 2f;
                Vector3 q = new Vector3(IslandC.x + Mathf.Cos(a) * (ISL_HX - 90f), ISL_Y, IslandC.z + Mathf.Sin(a) * (ISL_HZ - 85f));
                if (k % 3 == 0)
                {
                    float w = 6f + (float)r2.NextDouble() * 3f, d = 6f + (float)r2.NextDouble() * 3f, h = 4.5f + (float)r2.NextDouble() * 2f;
                    mb.Box(new Vector3(q.x - w, ISL_Y, q.z - d), new Vector3(q.x + w, ISL_Y + h, q.z + d), 5 + k % 6, 4, 1f / 6f, 1f / 6.4f, 0.1f);
                    Col(go, new Vector3(q.x - w, 0f, q.z - d), new Vector3(q.x + w, ISL_Y + h, q.z + d));
                }
                else Tree(mb, q, 1.1f + (float)r2.NextDouble() * 0.6f);
            }
            for (int k = 0; k < 40; k++)
            {
                Vector3 q = new Vector3(Rf(x0 + 8f, x1 - 8f), ISL_Y, Rf(z0 + 8f, z1 - 8f));
                if (NearAnyRoad(q, 10f) || Util.FlatDist(q, lh) < 12f) continue;
                Tree(mb, q, Rf(0.9f, 1.5f));
            }
            mb.Attach(go, bm);
        }

        // ---------------------------------------------------------------- plaj
        void BuildBeach(Material[] bm)
        {
            GameObject go = new GameObject("plaj");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(3);
            // kum (denizin uzerine tasar, araba kiyiya kadar gider)
            mb.Flat(0, 1088f, BEACH_Z0, BEACH_X1, BEACH_Z1, 0.12f, 1f / 6f);
            Col(go, new Vector3(1088f, -1f, BEACH_Z0), new Vector3(BEACH_X1, 0.12f, BEACH_Z1));
            // semsiyeler ve sezlonglar
            for (int i = 0; i < 12; i++)
            {
                Vector3 q = new Vector3(1120f + (i % 2) * 18f, 0.12f, BEACH_Z0 + 40f + i * 38f);
                mb.Box(new Vector3(q.x - 0.06f, 0.12f, q.z - 0.06f), new Vector3(q.x + 0.06f, 2.6f, q.z + 0.06f), 1, 1, 1f, 1f, 1f);
                mb.Box(new Vector3(q.x - 1.6f, 2.5f, q.z - 1.6f), new Vector3(q.x + 1.6f, 2.7f, q.z + 1.6f), 2, 2, 1f, 1f, 1f);
                mb.Box(new Vector3(q.x + 1f, 0.12f, q.z - 0.4f), new Vector3(q.x + 2.8f, 0.5f, q.z + 0.4f), 1, 1, 1f, 1f, 1f);
            }
            mb.Attach(go, new[] { Mats.Tex("sidewalk", new Color(0.95f, 0.85f, 0.6f)), Mats.Color(new Color(0.9f, 0.9f, 0.88f)), Mats.Color(new Color(0.95f, 0.35f, 0.25f)) });
            BeachC = new Vector3(1125f, 0.12f, (BEACH_Z0 + BEACH_Z1) * 0.5f);
        }

        // ---------------------------------------------------------------- cok katli otopark
        void BuildGarage(Material[] bm)
        {
            GameObject go = new GameObject("cok_katli_otopark");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float cx = GarageC.x, cz = GarageC.z, H = 28f;
            const float T = 0.3f, rampLen = 40f;
            // zemin kat betonu + giris yolu
            mb.Flat(3, cx - H, cz - H, cx + H, cz + H, 0.03f, 1f / 10f);
            mb.Flat(3, cx - 8f, cz + H, cx + 8f, -46f, 0.03f, 1f / 10f);
            float ang = Mathf.Atan2(4f, rampLen) * Mathf.Rad2Deg;
            for (int k = 1; k <= 3; k++)
            {
                float h = 4f * k, h0 = h - 4f;
                bool odd = k % 2 == 1;
                float hx0 = odd ? cx + 20f : cx - H, hx1 = odd ? cx + H : cx - 20f;
                float hz0 = cz - 20f, hz1 = cz + 20f;
                // kat dosemesi (kendi rampasinin ustu bos)
                List<Vector4> rects = new List<Vector4> {
                    new Vector4(cx - H, cz - H, hx0, cz + H), new Vector4(hx1, cz - H, cx + H, cz + H),
                    new Vector4(hx0, cz - H, hx1, hz0), new Vector4(hx0, hz1, hx1, cz + H) };
                foreach (Vector4 r in rects)
                {
                    if (r.z - r.x < 0.5f || r.w - r.y < 0.5f) continue;
                    mb.Box(new Vector3(r.x, h - T, r.y), new Vector3(r.z, h, r.w), 1, 3, 1f / 4f, 1f / 4f, 1f / 10f);
                    Col(go, new Vector3(r.x, h - T, r.y), new Vector3(r.z, h, r.w));
                }
                // rampa: tek yonde 40 m'de 4 m yukselir
                float rx0 = hx0, rx1 = hx1;
                float zA = odd ? hz0 : hz1, zB = odd ? hz1 : hz0;
                Vector3 a0 = new Vector3(rx0, h0 + 0.02f, zA), a1 = new Vector3(rx1, h0 + 0.02f, zA), b0 = new Vector3(rx0, h, zB), b1 = new Vector3(rx1, h, zB);
                if (odd) mb.Quad(3, a0, b0, b1, a1, new Vector2(0, 0), new Vector2(0, 4), new Vector2(1, 4), new Vector2(1, 0));
                else mb.Quad(3, a1, b1, b0, a0, new Vector2(0, 0), new Vector2(0, 4), new Vector2(1, 4), new Vector2(1, 0));
                Vector3 mid = new Vector3((rx0 + rx1) * 0.5f, (h0 + h) * 0.5f - T * 0.5f, cz);
                ColRot(go.transform, mid, new Vector3(rx1 - rx0, T, Mathf.Sqrt(rampLen * rampLen + 16f) + 0.6f), Quaternion.Euler(odd ? -ang : ang, 0f, 0f));
                // rampanin ic kenarinda korkuluk
                float railX = odd ? rx0 : rx1;
                ColRot(go.transform, new Vector3(railX, (h0 + h) * 0.5f + 0.6f, cz), new Vector3(0.3f, 1.2f, rampLen), Quaternion.Euler(odd ? -ang : ang, 0f, 0f));
                mb.Quad(14, new Vector3(railX, h0 + 0.02f, zA), new Vector3(railX, h0 + 1.1f, zA), new Vector3(railX, h + 1.1f, zB), new Vector3(railX, h, zB), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                mb.Quad(14, new Vector3(railX, h, zB), new Vector3(railX, h + 1.1f, zB), new Vector3(railX, h0 + 1.1f, zA), new Vector3(railX, h0 + 0.02f, zA), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                // kat kenari korkulugu
                mb.Box(new Vector3(cx - H, h, cz - H), new Vector3(cx + H, h + 1.1f, cz - H + 0.3f), 1, 1, 1f / 4f, 1f / 4f, 1f);
                mb.Box(new Vector3(cx - H, h, cz + H - 0.3f), new Vector3(cx + H, h + 1.1f, cz + H), 1, 1, 1f / 4f, 1f / 4f, 1f);
                mb.Box(new Vector3(cx - H, h, cz - H), new Vector3(cx - H + 0.3f, h + 1.1f, cz + H), 1, 1, 1f / 4f, 1f / 4f, 1f);
                mb.Box(new Vector3(cx + H - 0.3f, h, cz - H), new Vector3(cx + H, h + 1.1f, cz + H), 1, 1, 1f / 4f, 1f / 4f, 1f);
                Col(go, new Vector3(cx - H, h, cz - H), new Vector3(cx + H, h + 1.2f, cz - H + 0.3f));
                Col(go, new Vector3(cx - H, h, cz + H - 0.3f), new Vector3(cx + H, h + 1.2f, cz + H));
                Col(go, new Vector3(cx - H, h, cz - H), new Vector3(cx - H + 0.3f, h + 1.2f, cz + H));
                Col(go, new Vector3(cx + H - 0.3f, h, cz - H), new Vector3(cx + H, h + 1.2f, cz + H));
                // park cizgileri
                for (int s = 0; s < 6; s++)
                {
                    float zz = cz - 18f + s * 6.4f;
                    mb.Flat(13, cx - 18f, zz, cx - 13f, zz + 0.15f, h + 0.01f, 1f);
                    mb.Flat(13, cx + 13f, zz, cx + 18f, zz + 0.15f, h + 0.01f, 1f);
                }
            }
            // kolonlar
            for (int ix = -1; ix <= 1; ix++)
                for (int iz = -1; iz <= 1; iz++)
                {
                    if (ix == 0 && iz == 0) continue;
                    Vector3 c = new Vector3(cx + ix * 12f, 0f, cz + iz * 24f);
                    mb.Box(new Vector3(c.x - 0.4f, 0f, c.z - 0.4f), new Vector3(c.x + 0.4f, 12f, c.z + 0.4f), 1, 1, 1f / 4f, 1f / 4f, 1f);
                    Col(go, new Vector3(c.x - 0.4f, 0f, c.z - 0.4f), new Vector3(c.x + 0.4f, 12f, c.z + 0.4f));
                }
            // zemin kat yan duvarlari (kuzey giris acik)
            mb.Box(new Vector3(cx - H, 0f, cz - H), new Vector3(cx + H, 1.2f, cz - H + 0.3f), 1, 1, 1f / 4f, 1f / 4f, 1f);
            Col(go, new Vector3(cx - H, 0f, cz - H), new Vector3(cx + H, 1.2f, cz - H + 0.3f));
            // tabela
            mb.Box(new Vector3(cx - 9f, 12.4f, cz + H - 0.2f), new Vector3(cx + 9f, 15.4f, cz + H), 15, 15, 1f, 1f, 1f);
            mb.Attach(go, bm);
            for (int s = 0; s < 6; s++)
            {
                parkSpots.Add(new Vector3(cx - 15.5f, 0.07f, cz - 15f + s * 6.4f)); parkYaw.Add(90f);
            }
        }

        // ---------------------------------------------------------------- bulusma alani
        void BuildMeet(Material[] bm)
        {
            GameObject go = new GameObject("bulusma_alani");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float x0 = MeetC.x - 80f, x1 = MeetC.x + 80f, z0 = -32f, z1 = MeetC.z + 76f;
            mb.Flat(3, x0, z0, x1, z1, 0.03f, 1f / 10f);
            for (int i = 0; i < 26; i++)
            {
                float x = x0 + 4f + i * 6f;
                mb.Flat(13, x, z1 - 12f, x + 0.15f, z1 - 2f, 0.045f, 1f);
                mb.Flat(13, x, z0 + 30f, x + 0.15f, z0 + 40f, 0.045f, 1f);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = x0 + 12f + i * 27f;
                mb.Box(new Vector3(x - 0.1f, 0f, MeetC.z - 0.1f), new Vector3(x + 0.1f, 7f, MeetC.z + 0.1f), 14, 14, 1f, 1f, 1f);
                mb.Box(new Vector3(x - 0.5f, 6.8f, MeetC.z - 0.5f), new Vector3(x + 0.5f, 7.1f, MeetC.z + 0.5f), 16, 16, 1f, 1f, 1f);
            }
            mb.Box(new Vector3(MeetC.x - 12f, 0f, z1 + 1f), new Vector3(MeetC.x + 12f, 4f, z1 + 1.4f), 15, 15, 1f, 1f, 1f);
            mb.Attach(go, bm);
        }

        // ---------------------------------------------------------------- arabali sinema
        public static GameObject cinemaScreenGo;

        void BuildCinema(Material[] bm)
        {
            GameObject go = new GameObject("arabali_sinema");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float x0 = 46f, x1 = CinemaC.x + 95f, z0 = CinemaC.z - 85f, z1 = CinemaC.z + 85f;
            mb.Flat(3, x0, z0, x1, z1, 0.03f, 1f / 10f);
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 9; i++)
                {
                    float x = CinemaC.x - 60f + row * 22f, z = CinemaC.z - 50f + i * 12f;
                    mb.Flat(13, x, z, x + 6f, z + 0.15f, 0.045f, 1f);
                }
            float sx = x1 - 6f;
            mb.Box(new Vector3(sx, 0f, CinemaC.z - 19f), new Vector3(sx + 1f, 20f, CinemaC.z + 19f), 14, 14, 1f, 1f, 1f);
            Col(go, new Vector3(sx, 0f, CinemaC.z - 19f), new Vector3(sx + 1f, 20f, CinemaC.z + 19f));
            mb.Attach(go, bm);
            // ekran (ayri nesne: SinemaEkrani bileseni uzerine film cizer)
            GameObject scr = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(scr.GetComponent<Collider>());
            scr.name = "sinema_ekrani";
            scr.transform.SetParent(transform, false);
            scr.transform.position = new Vector3(sx - 0.05f, 11f, CinemaC.z);
            scr.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            scr.transform.localScale = new Vector3(34f, 17f, 1f);
            scr.AddComponent<SinemaEkrani>();
            cinemaScreenGo = scr;
            CinemaScreen = scr.transform.position;
        }

        // ---------------------------------------------------------------- drive-thru
        void BuildThru(Material[] bm)
        {
            GameObject go = new GameObject("ceyo_burger");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float bx0 = ThruC.x - 20f, bx1 = ThruC.x + 2f, bz0 = ThruC.z - 12f, bz1 = ThruC.z + 12f;
            mb.Flat(3, ThruC.x - 55f, ThruC.z - 45f, 32f, ThruC.z + 45f, 0.03f, 1f / 10f);
            mb.Box(new Vector3(bx0, 0f, bz0), new Vector3(bx1, 6f, bz1), 5, 4, 1f / 6f, 1f / 6.4f, 0.1f);
            mb.Box(new Vector3(bx0 - 0.4f, 6f, bz0 - 0.4f), new Vector3(bx1 + 0.4f, 7.5f, bz1 + 0.4f), 16, 16, 1f, 1f, 1f);
            Col(go, new Vector3(bx0, 0f, bz0), new Vector3(bx1, 7.5f, bz1));
            // servis penceresi dogu cephesinde, menu panosu kuzeyde
            mb.Box(new Vector3(bx1, 1.2f, ThruC.z - 2f), new Vector3(bx1 + 0.6f, 1.4f, ThruC.z + 2f), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(bx1 + 6f, 0f, ThruC.z + 26f), new Vector3(bx1 + 6.4f, 3f, ThruC.z + 30f), 15, 15, 1f, 1f, 1f);
            // tabela diregi
            mb.Box(new Vector3(24f, 0f, ThruC.z + 40f), new Vector3(24.4f, 9f, ThruC.z + 40.4f), 14, 14, 1f, 1f, 1f);
            mb.Box(new Vector3(22f, 9f, ThruC.z + 39f), new Vector3(26.4f, 12f, ThruC.z + 41.4f), 16, 16, 1f, 1f, 1f);
            mb.Attach(go, bm);
            ThruWindow = new Vector3(bx1 + 3.5f, 0.2f, ThruC.z);
        }

        // ---------------------------------------------------------------- oto yikama
        public static Transform[] washBrushes;

        void BuildWash(Material[] bm)
        {
            GameObject go = new GameObject("oto_yikama");
            go.transform.SetParent(Static(), false);
            MeshBuilder mb = new MeshBuilder(17);
            float cx = WashC.x, cz = WashC.z;
            mb.Flat(1, -32f, cz - 36f, cx + 40f, cz + 36f, 0.03f, 1f);
            mb.Flat(14, cx - 5f, cz - 12f, cx + 5f, cz + 12f, 0.05f, 1f);
            // tunel: kuzey-guney (girisi guneyde)
            mb.Box(new Vector3(cx - 5.5f, 0f, cz - 12f), new Vector3(cx - 5f, 4.6f, cz + 12f), 13, 13, 1f, 1f, 1f);
            mb.Box(new Vector3(cx + 5f, 0f, cz - 12f), new Vector3(cx + 5.5f, 4.6f, cz + 12f), 13, 13, 1f, 1f, 1f);
            mb.Box(new Vector3(cx - 5.5f, 4.6f, cz - 12f), new Vector3(cx + 5.5f, 5.2f, cz + 12f), 14, 14, 1f, 1f, 0.2f);
            Col(go, new Vector3(cx - 5.5f, 0f, cz - 12f), new Vector3(cx - 5f, 4.6f, cz + 12f));
            Col(go, new Vector3(cx + 5f, 0f, cz - 12f), new Vector3(cx + 5.5f, 4.6f, cz + 12f));
            Col(go, new Vector3(cx - 5.5f, 4.6f, cz - 12f), new Vector3(cx + 5.5f, 5.2f, cz + 12f));
            mb.Box(new Vector3(cx - 5.5f, 4.6f, cz - 12.5f), new Vector3(cx + 5.5f, 5.2f, cz - 12f), 13, 13, 1f, 1f, 1f);
            mb.Box(new Vector3(cx - 4.5f, 5.3f, cz - 12.6f), new Vector3(cx + 4.5f, 7.6f, cz - 12f), 15, 15, 1f, 1f, 1f);
            for (int li = 0; li < 4; li++) mb.Box(new Vector3(cx - 0.3f, 4.5f, cz - 8f + li * 6f), new Vector3(cx + 0.3f, 4.6f, cz - 7.4f + li * 6f), 15, 15, 1f, 1f, 1f);
            mb.Attach(go, bm);
            // donen fircalar
            washBrushes = new Transform[2];
            Material brush = Mats.Color(new Color(0.15f, 0.45f, 0.95f), 0f, 0.1f);
            for (int i = 0; i < 2; i++)
            {
                GameObject b = Prims.Part(PrimitiveType.Cylinder, transform, new Vector3(cx + (i == 0 ? -3.6f : 3.6f), 2.2f, cz), new Vector3(1.2f, 2.1f, 1.2f), brush);
                washBrushes[i] = b.transform;
            }
            WashIn = new Vector3(cx, 0.2f, cz - 4f);
            WashOut = new Vector3(cx, 0.2f, cz + 16f);
        }

        /// <summary>Harita dokusuna yeni bolgeleri ciz.</summary>
        void PaintExtras(Color32[] px, int S, float k, float range)
        {
            Color32 sand = new Color32(222, 200, 140, 255), grass = new Color32(86, 140, 66, 255), lot = new Color32(96, 100, 108, 255);
            float x0 = IslandC.x - ISL_HX, x1 = IslandC.x + ISL_HX, z0 = IslandC.z - ISL_HZ, z1 = IslandC.z + ISL_HZ;
            FillMap(px, S, k, range, x0, z0, x1, z1, sand);
            FillMap(px, S, k, range, x0 + 22f, z0 + 22f, x1 - 22f, z1 - 22f, grass);
            FillMap(px, S, k, range, x0 - 34f, IslandC.z - 9f, x0, IslandC.z + 9f, lot);
            FillMap(px, S, k, range, 1088f, BEACH_Z0, BEACH_X1, BEACH_Z1, sand);
            FillMap(px, S, k, range, GarageC.x - 28f, GarageC.z - 28f, GarageC.x + 28f, GarageC.z + 28f, new Color32(120, 120, 128, 255));
            FillMap(px, S, k, range, MeetC.x - 80f, -32f, MeetC.x + 80f, MeetC.z + 76f, lot);
            FillMap(px, S, k, range, 46f, CinemaC.z - 85f, CinemaC.x + 95f, CinemaC.z + 85f, lot);
            FillMap(px, S, k, range, ThruC.x - 55f, ThruC.z - 45f, 32f, ThruC.z + 45f, lot);
            FillMap(px, S, k, range, -32f, WashC.z - 36f, WashC.x + 40f, WashC.z + 36f, lot);
            FillMap(px, S, k, range, Akrobasi.C.x - 100f, Akrobasi.C.z - 110f, Akrobasi.C.x + 100f, Akrobasi.C.z + 110f, new Color32(150, 120, 60, 255));
            // feribot hatti (kesikli)
            Vector3 a = FerryMain, b = FerryIsland;
            for (int i = 0; i < 40; i += 2)
            {
                Vector3 q = Vector3.Lerp(a, b, i / 40f);
                Disc(px, S, (q.x - MAP_CX + range) * k, (q.z + range) * k, 2.5f, new Color32(240, 240, 240, 255));
            }
        }
    }
}

namespace Kirvana
{
    /// <summary>Akrobasi parki: rampalar, buyuk atlama, yarim boru. Taklalar sayilir.</summary>
    public static class Akrobasi
    {
        public static readonly Vector3 C = new Vector3(-905f, 0f, 120f);
        public static Vector3 Start { get { return C + new Vector3(0f, 0f, -80f); } }
        public const float Yaw = 0f;
        public static bool In(Vector3 p) { return Mathf.Abs(p.x - C.x) < 100f && Mathf.Abs(p.z - C.z) < 110f; }

        static void Ramp(Transform parent, MeshBuilder mb, Vector3 baseCenter, float width, float length, float height, float yawDeg)
        {
            // kama: arkasi yuksek, onu yerde
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 f = q * Vector3.forward, r = q * Vector3.right;
            Vector3 a = baseCenter - f * length * 0.5f, b = baseCenter + f * length * 0.5f;
            Vector3 al = a - r * width * 0.5f, ar = a + r * width * 0.5f, bl = b - r * width * 0.5f + Vector3.up * height, br = b + r * width * 0.5f + Vector3.up * height;
            mb.Quad(0, al, bl, br, ar, new Vector2(0, 0), new Vector2(0, length / 4f), new Vector2(width / 4f, length / 4f), new Vector2(width / 4f, 0));
            Vector3 bl0 = b - r * width * 0.5f, br0 = b + r * width * 0.5f;
            mb.Quad(1, br0, br, bl, bl0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);          // arka yuz
            mb.Quad(1, al, bl0, bl, al, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            mb.Quad(1, ar, br, br0, ar, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            float ang = Mathf.Atan2(height, length) * Mathf.Rad2Deg;
            GameObject g = new GameObject("rampa");
            g.transform.SetParent(parent, false);
            g.transform.position = baseCenter + Vector3.up * (height * 0.5f - 0.15f);
            g.transform.rotation = q * Quaternion.Euler(-ang, 0f, 0f);
            g.AddComponent<BoxCollider>().size = new Vector3(width, 0.3f, Mathf.Sqrt(length * length + height * height));
        }

        public static void Build(Transform parent)
        {
            GameObject go = new GameObject("akrobasi_parki");
            go.transform.SetParent(parent, false);
            MeshBuilder mb = new MeshBuilder(3);
            mb.Flat(2, C.x - 100f, C.z - 110f, C.x + 100f, C.z + 110f, 0.03f, 1f / 10f);
            // kucukten buyuge rampalar
            Ramp(go.transform, mb, C + new Vector3(-50f, 0f, -40f), 8f, 10f, 1.6f, 0f);
            Ramp(go.transform, mb, C + new Vector3(-20f, 0f, -30f), 9f, 14f, 3f, 0f);
            Ramp(go.transform, mb, C + new Vector3(15f, 0f, -20f), 10f, 18f, 5f, 0f);
            // buyuk atlama + inis rampasi
            Ramp(go.transform, mb, C + new Vector3(55f, 0f, -40f), 12f, 26f, 8f, 0f);
            Ramp(go.transform, mb, C + new Vector3(55f, 0f, 40f), 12f, 30f, 7f, 180f);
            // takla rampasi (dik ve yan yatik)
            Ramp(go.transform, mb, C + new Vector3(-55f, 0f, 40f), 9f, 9f, 5.5f, 0f);
            // yarim boru: iki karsilikli dik rampa
            Ramp(go.transform, mb, C + new Vector3(-10f, 0f, 70f), 30f, 10f, 6f, 90f);
            Ramp(go.transform, mb, C + new Vector3(30f, 0f, 70f), 30f, 10f, 6f, -90f);
            // kenar duvarlari (dusuk)
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(C.x - 100f, 0f, C.z + s * 110f - 0.5f), new Vector3(C.x + 100f, 1f, C.z + s * 110f + 0.5f), 1, 1, 1f / 4f, 1f / 4f, 1f);
                BoxCollider w = go.AddComponent<BoxCollider>();
                w.center = new Vector3(C.x, 0.5f, C.z + s * 110f); w.size = new Vector3(200f, 1f, 1f);
            }
            mb.Attach(go, new[] { Mats.Color(new Color(0.95f, 0.75f, 0.1f), 0f, 0.3f), Mats.Color(new Color(0.25f, 0.25f, 0.28f)), Mats.Tex("asphalt", new Color(0.7f, 0.7f, 0.72f), 0.3f) });
        }
    }
}
