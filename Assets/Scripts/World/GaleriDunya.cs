using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Galerici modunun kendi 3D dunyasi: sehirden cok uzakta duz bir arazi uzerinde galeri (8 vitrin), ofis (bilgisayar),
    /// yikama/tamir gölgeligi ve ilan arabalarinin durdugu oto pazari. Sadece Galerici girilince bir kez kurulur.
    /// </summary>
    public static class GaleriDunya
    {
        public static readonly Vector3 O = new Vector3(9000f, 0f, 9000f);
        public static Vector3 Stall(int i) { return O + new Vector3(-22.4f + i * 6.4f, 0f, 15f); }
        public static Vector3 MarketSpot(int i) { return O + new Vector3(140f + (i % 3) * 14f, 0f, -16f + (i / 3) * 26f); }
        public static readonly Vector3 Pc = O + new Vector3(41f, 0f, -4f);
        public static readonly Vector3 Gate = O + new Vector3(0f, 0f, -12f);
        public static readonly Vector3 Spawn = O + new Vector3(0f, 0.4f, -26f);
        public static readonly Vector3 Door = O + new Vector3(-62f, 0f, -34f);
        public static readonly Vector3 Wash = O + new Vector3(-44f, 0f, -12f);
        static GameObject root;
        public static Transform Root { get { return root != null ? root.transform : null; } }
        public static bool Built { get { return root != null; } }

        static GameObject P(PrimitiveType t, Vector3 pos, Vector3 sc, Material m, bool col = false)
        {
            return Prims.Part(t, root.transform, pos, sc, m, col);
        }

        public static void Build()
        {
            if (root != null) return;
            root = new GameObject("galerici_dunyasi");
            Material grass = Mats.Color(new Color(0.34f, 0.55f, 0.28f)), asph = Mats.Color(new Color(0.2f, 0.21f, 0.24f), 0f, 0.35f), conc = Mats.Color(new Color(0.72f, 0.72f, 0.7f));
            Material dark = Mats.Color(new Color(0.12f, 0.13f, 0.16f), 0.3f, 0.5f), white = Mats.Color(new Color(0.95f, 0.95f, 0.95f)), glass = Mats.Fade(new Color(0.6f, 0.8f, 1f, 0.22f));
            Material blue = Mats.Emit(new Color(0.2f, 0.65f, 1f), 1.4f), yel = Mats.Emit(new Color(1f, 0.85f, 0.15f), 1.3f), lamp = Mats.Emit(new Color(1f, 0.95f, 0.8f), 1.2f), teal = Mats.Emit(new Color(0.1f, 0.85f, 0.7f), 1.3f);
            // zemin + otoparklar + yol
            P(PrimitiveType.Cube, O + new Vector3(70f, -0.5f, 0f), new Vector3(460f, 1f, 320f), grass, true);
            P(PrimitiveType.Cube, O + new Vector3(0f, 0.03f, -2f), new Vector3(120f, 0.06f, 76f), asph);
            P(PrimitiveType.Cube, O + new Vector3(150f, 0.03f, 0f), new Vector3(70f, 0.06f, 64f), asph);
            P(PrimitiveType.Cube, O + new Vector3(80f, 0.03f, -12f), new Vector3(60f, 0.06f, 12f), asph);
            for (int i = 0; i < 12; i++) P(PrimitiveType.Cube, O + new Vector3(52f + i * 5f, 0.07f, -12f), new Vector3(2.4f, 0.02f, 0.25f), white);
            // sinir duvarlari
            float x0 = -90f, x1 = 235f, z0 = -75f, z1 = 70f;
            P(PrimitiveType.Cube, O + new Vector3((x0 + x1) / 2f, 1f, z0), new Vector3(x1 - x0, 2f, 0.6f), conc, true);
            P(PrimitiveType.Cube, O + new Vector3((x0 + x1) / 2f, 1f, z1), new Vector3(x1 - x0, 2f, 0.6f), conc, true);
            P(PrimitiveType.Cube, O + new Vector3(x0, 1f, (z0 + z1) / 2f), new Vector3(0.6f, 2f, z1 - z0), conc, true);
            P(PrimitiveType.Cube, O + new Vector3(x1, 1f, (z0 + z1) / 2f), new Vector3(0.6f, 2f, z1 - z0), conc, true);
            // vitrin binasi
            P(PrimitiveType.Cube, O + new Vector3(0f, 4f, 27f), new Vector3(58f, 8f, 0.6f), conc, true);
            P(PrimitiveType.Cube, O + new Vector3(-29f, 4f, 16f), new Vector3(0.6f, 8f, 22f), conc, true);
            P(PrimitiveType.Cube, O + new Vector3(29f, 4f, 16f), new Vector3(0.6f, 8f, 22f), conc, true);
            P(PrimitiveType.Cube, O + new Vector3(0f, 8.25f, 16f), new Vector3(59f, 0.5f, 24f), dark, true);
            P(PrimitiveType.Cube, O + new Vector3(0f, 7.7f, 4.9f), new Vector3(59f, 0.9f, 0.3f), blue);
            for (int i = 0; i < 9; i++) P(PrimitiveType.Cylinder, O + new Vector3(-25.6f + i * 6.4f, 3.9f, 4.6f), new Vector3(0.45f, 3.9f, 0.45f), white, true);
            P(PrimitiveType.Cube, O + new Vector3(0f, 4f, 4.6f), new Vector3(58f, 6f, 0.1f), glass);
            for (int i = 0; i < 8; i++)
            {
                Vector3 s = Stall(i);
                P(PrimitiveType.Cube, s + new Vector3(0f, 0.12f, 0f), new Vector3(5.6f, 0.24f, 9.4f), dark, true);
                P(PrimitiveType.Cube, s + new Vector3(0f, 0.26f, -4.6f), new Vector3(5.6f, 0.04f, 0.2f), blue);
                P(PrimitiveType.Cube, s + new Vector3(0f, 7.6f, 0f), new Vector3(3.6f, 0.1f, 6f), lamp);
            }
            // buyuk tabela
            P(PrimitiveType.Cylinder, O + new Vector3(-34f, 7f, -8f), new Vector3(0.6f, 7f, 0.6f), dark, true);
            P(PrimitiveType.Cube, O + new Vector3(-34f, 14.5f, -8f), new Vector3(11f, 4.2f, 0.5f), blue);
            P(PrimitiveType.Cube, O + new Vector3(-34f, 14.5f, -8.3f), new Vector3(9.5f, 0.6f, 0.15f), white);
            P(PrimitiveType.Cube, O + new Vector3(-34f, 13.4f, -8.3f), new Vector3(6f, 0.5f, 0.15f), yel);
            // ofis
            Vector3 pc = Pc;
            P(PrimitiveType.Cube, pc + new Vector3(0f, 0.06f, 0f), new Vector3(12f, 0.12f, 12f), conc, true);
            P(PrimitiveType.Cube, pc + new Vector3(5.8f, 1.8f, 0f), new Vector3(0.4f, 3.6f, 12f), conc, true);
            P(PrimitiveType.Cube, pc + new Vector3(0f, 1.8f, 5.8f), new Vector3(12f, 3.6f, 0.4f), conc, true);
            P(PrimitiveType.Cube, pc + new Vector3(0f, 1.8f, -5.8f), new Vector3(12f, 3.6f, 0.4f), glass);
            P(PrimitiveType.Cube, pc + new Vector3(0f, 3.8f, 0f), new Vector3(12.6f, 0.3f, 12.6f), dark, true);
            P(PrimitiveType.Cube, pc + new Vector3(3.2f, 0.5f, 0f), new Vector3(1.4f, 1f, 3.4f), Mats.Color(new Color(0.45f, 0.3f, 0.18f)), true);
            P(PrimitiveType.Cube, pc + new Vector3(3.5f, 1.35f, 0f), new Vector3(0.08f, 0.7f, 1.2f), blue);
            P(PrimitiveType.Cube, pc + new Vector3(-0.6f, 0.45f, 0f), new Vector3(0.7f, 0.9f, 0.7f), dark);
            P(PrimitiveType.Cube, pc + new Vector3(0f, 3.3f, 0f), new Vector3(2f, 0.15f, 0.15f), lamp);
            // yikama / tamir golgeligi
            Vector3 w = Wash;
            P(PrimitiveType.Cube, w + new Vector3(0f, 0.06f, 0f), new Vector3(12f, 0.12f, 9f), conc, true);
            P(PrimitiveType.Cube, w + new Vector3(0f, 4.6f, 0f), new Vector3(12.6f, 0.3f, 9.6f), dark, true);
            foreach (Vector3 q in new[] { new Vector3(-5.8f, 2.2f, -4.4f), new Vector3(5.8f, 2.2f, -4.4f), new Vector3(-5.8f, 2.2f, 4.4f), new Vector3(5.8f, 2.2f, 4.4f) })
                P(PrimitiveType.Cylinder, w + q, new Vector3(0.4f, 2.2f, 0.4f), white, true);
            P(PrimitiveType.Cube, w + new Vector3(0f, 4.2f, -4.7f), new Vector3(7f, 0.9f, 0.15f), teal);
            P(PrimitiveType.Cube, w + new Vector3(-5.2f, 1.1f, 0f), new Vector3(0.5f, 1.4f, 0.5f), Mats.Color(new Color(0.15f, 0.45f, 0.95f)));
            P(PrimitiveType.Cube, w + new Vector3(5.2f, 0.5f, 3f), new Vector3(1f, 1f, 1.6f), Mats.Color(new Color(0.8f, 0.15f, 0.12f)), true);
            // oto pazari: giris takı + her ilan icin park cizgisi ve fiyat tabelasi
            P(PrimitiveType.Cube, O + new Vector3(108f, 6f, -12f), new Vector3(0.6f, 12f, 0.6f), dark, true);
            P(PrimitiveType.Cube, O + new Vector3(108f, 6f, -26f), new Vector3(0.6f, 12f, 0.6f), dark, true);
            P(PrimitiveType.Cube, O + new Vector3(108f, 12f, -19f), new Vector3(0.6f, 1.6f, 15f), yel);
            for (int i = 0; i < 6; i++)
            {
                Vector3 m = MarketSpot(i);
                P(PrimitiveType.Cube, m + new Vector3(-2.7f, 0.07f, 0f), new Vector3(0.15f, 0.02f, 6.2f), white);
                P(PrimitiveType.Cube, m + new Vector3(2.7f, 0.07f, 0f), new Vector3(0.15f, 0.02f, 6.2f), white);
                P(PrimitiveType.Cube, m + new Vector3(0f, 0.07f, 3.1f), new Vector3(5.4f, 0.02f, 0.15f), white);
                P(PrimitiveType.Cylinder, m + new Vector3(-3.4f, 0.9f, -3f), new Vector3(0.1f, 0.9f, 0.1f), dark);
                P(PrimitiveType.Cube, m + new Vector3(-3.4f, 1.9f, -3f), new Vector3(1.4f, 0.8f, 0.08f), yel);
            }
            // direkler (isik)
            for (int i = 0; i < 8; i++)
            {
                Vector3 l = O + new Vector3(-50f + i * 14f, 0f, -34f);
                P(PrimitiveType.Cylinder, l + new Vector3(0, 3.5f, 0), new Vector3(0.18f, 3.5f, 0.18f), dark);
                P(PrimitiveType.Sphere, l + new Vector3(0, 7.2f, 0), new Vector3(0.7f, 0.5f, 0.7f), lamp);
            }
            for (int i = 0; i < 6; i++)
            {
                Vector3 l = O + new Vector3(112f + i * 24f, 0f, 34f);
                P(PrimitiveType.Cylinder, l + new Vector3(0, 3.5f, 0), new Vector3(0.18f, 3.5f, 0.18f), dark);
                P(PrimitiveType.Sphere, l + new Vector3(0, 7.2f, 0), new Vector3(0.7f, 0.5f, 0.7f), lamp);
            }
        }
    }
}
