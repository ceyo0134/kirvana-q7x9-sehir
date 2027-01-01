using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Bir arabanin modifiye kaydi (model basina PlayerPrefs'te JSON).</summary>
    [Serializable]
    public class ModData
    {
        public int ver = 1;
        public int paint = -1;       // renk (CarMods.Colors), -1 = stok
        public int finish = 0;       // 0 parlak, 1 metalik, 2 mat, 3 inci, 4 krom
        public int rim = 0;          // 0 stok, 1.. = CarMods.RimDonors
        public int rimColor = -1;
        public int caliper = -1;
        public int spoiler = 0;      // 0 yok, 1 kuyruk, 2 sokak, 3 GT, 4 yaris
        public int spoilerMat = 0;   // 0 govde rengi, 1 karbon, 2 mat siyah
        public int height = 0;       // -3..+2 (2,5 cm adim)
        public int tint = 0;         // 0..3
        public int neon = -1;
        public int head = 0;         // 0 stok, 1.. = CarMods.HeadColors
        public int smoke = 0;        // 0 beyaz, 1.. = renk+1
        public string plate = "";
        public int exhaust = 0;      // 0 stok, 1 spor, 2 yaris (alev + patlama)
        public int number = 0;       // 0 yok, 1-99 yaris numarasi
        public int engine, brakes, turbo, susp, nitro;
        public int camber = 0;       // 0..4 (0, 3, 6, 9, 12 derece)
        public string decals = "";   // cikartmalar (Decals.Join bicimi)
        public int horn = 0;         // 0 stok, 1 kalin, 2 ince, 3 cift nota, 4 hava kornasi
        public int tire = 0;         // 0 sokak, 1 yaris, 2 drift, 3 yagmur
        public int gear = 0;         // 0 stok, 1 kisa oran, 2 uzun oran, 3 yaris sanziman
        public int light = 0;        // 0..2 hafifletme
        public int kit = 0;          // 0 yok, 1 sokak (govde rengi), 2 karbon, 3 yaris (karbon + difuzor) — sadece spor arabalar

        public ModData Clone() { return (ModData)MemberwiseClone(); }
    }

    public static class CarMods
    {
        public static readonly string[] ColorNames = { "Kırmızı", "Bordo", "Turuncu", "Sarı", "Altın", "Yeşil", "Haki", "Turkuaz", "Mavi", "Lacivert", "Mor", "Pembe", "Beyaz", "Gümüş", "Gri", "Siyah" };
        public static readonly Color[] Colors =
        {
            new Color(0.78f, 0.05f, 0.05f), new Color(0.38f, 0.02f, 0.06f), new Color(0.95f, 0.38f, 0.04f), new Color(0.96f, 0.78f, 0.06f),
            new Color(0.78f, 0.6f, 0.24f), new Color(0.06f, 0.5f, 0.14f), new Color(0.32f, 0.35f, 0.19f), new Color(0.04f, 0.64f, 0.64f),
            new Color(0.05f, 0.25f, 0.82f), new Color(0.04f, 0.07f, 0.24f), new Color(0.38f, 0.09f, 0.56f), new Color(0.96f, 0.38f, 0.66f),
            new Color(0.93f, 0.93f, 0.93f), new Color(0.62f, 0.63f, 0.66f), new Color(0.28f, 0.29f, 0.31f), new Color(0.025f, 0.025f, 0.03f)
        };
        public static readonly string[] FinishNames = { "Parlak", "Metalik", "Mat", "İnci", "Krom" };
        public static readonly int[] FinishPrice = { 0, 500, 900, 1400, 6000 };
        public static readonly string[] HeadNames = { "Stok", "Beyaz Xenon", "Sarı", "Buz Mavisi", "Mor" };
        public static readonly Color[] HeadColors = { Color.white, new Color(0.92f, 0.96f, 1f), new Color(1f, 0.78f, 0.25f), new Color(0.45f, 0.75f, 1f), new Color(0.7f, 0.35f, 1f) };
        public static readonly string[] SpoilerNames = { "Yok", "Kuyruk (Ducktail)", "Spor Kanat", "GT Kanat", "Kuğu Boyun Kanat", "Yarış Kanadı", "Çift Kanat" };
        public static readonly int[] SpoilerPrice = { 0, 1800, 3200, 6500, 7500, 9500, 8500 };
        public static readonly string[] SpoilerKeys = { "", "s_lip", "s_street", "s_gt", "s_swan", "s_race", "s_double" };
        public static readonly string[] SpoilerMatNames = { "Gövde rengi", "Karbon", "Mat siyah" };
        public static readonly string[] CamberNames = { "Stok (0°)", "Hafif (-3°)", "Spor (-6°)", "Stance (-9°)", "Aşırı stance (-12°)" };
        public static readonly float[] CamberDeg = { 0f, 3f, 6f, 9f, 12f };
        public static readonly int[] CamberPrice = { 0, 800, 1200, 1600, 2000 };
        public static readonly string[] KitNames = { "Yok", "Ön lip + marşpiyel (gövde rengi)", "Ön lip + marşpiyel (karbon)", "Tam kit: lip, marşpiyel, difüzör (karbon)" };
        public static readonly int[] KitPrice = { 0, 6000, 9500, 14000, 25000 };

        /// <summary>Arabanin kendi kitli (genis kasa / aero paketli) modeli var mi?</summary>
        public static bool HasSpecialKit(string model) { return !NoKit(model) && CarLib.Prefab(model + "_kit") != null; }

        static readonly Dictionary<string, string> specialKitName = new Dictionary<string, string> {
            { "taurino_furia", "Geniş kasa kiti" }, { "arrow_strale", "Geniş kasa kiti" }, { "corvallo_rosso", "Pist paketi" },
            { "g_entity", "Pist aero paketi" }, { "nisora_kaze", "Geniş kasa kiti" }, { "bavaro_m", "Karbon geniş kasa" },
            { "g_dominator", "Geniş kasa kiti" }, { "g_alpha", "Geniş kasa kiti" }, { "t_spor", "GT yarış kiti" }, { "t_coupe", "Geniş kasa kiti" } };
        public static string SpecialKitName(string model) { string n; return "Özel: " + (specialKitName.TryGetValue(model, out n) ? n : "Fabrika kiti"); }
        public static readonly string[] HeightNames = { "Çok alçak", "Alçak", "Hafif alçak", "Stok", "Yüksek", "Arazi" };
        public static readonly string[] TintNames = { "Yok", "Açık", "Koyu", "Limuzin" };
        public static readonly int[] TintPrice = { 0, 400, 700, 1000 };
        public static readonly string[] HornNames = { "Stok korna", "Kalın korna", "İnce korna", "Çift nota", "Hava kornası" };
        public static readonly int[] HornPrice = { 0, 700, 700, 1200, 2200 };
        public static readonly float[] HornPitch = { 1f, 0.72f, 1.35f, 1f, 0.55f };
        public static readonly string[] TireNames = { "Sokak lastiği", "Yarış (slick)", "Drift lastiği", "Yağmur lastiği" };
        public static readonly int[] TirePrice = { 0, 3500, 2200, 1800 };
        public static readonly string[] TireInfo = { "Dengeli, her hava için.", "Kuruda çok tutuş, yağmurda kaygan.", "Daha az tutuş: arkayı kolay savurur.", "Yağmurda çok tutuş, kuruda biraz az." };
        public static readonly string[] GearNames = { "Stok şanzıman", "Kısa oran (ivme)", "Uzun oran (hız)", "Yarış şanzımanı (7 vites)" };
        public static readonly int[] GearPrice = { 0, 2500, 2500, 7500 };
        public static readonly int[] GearCount = { 5, 6, 4, 7 };
        public static readonly string[] GearInfo = { "Fabrika oranı.", "Daha hızlı ivmelenir, tepe hız biraz düşer.", "Tepe hız artar, ivme biraz düşer.", "Hem ivme hem tepe hız biraz artar, 7 vites sesi." };
        public static readonly string[] LightNames = { "Stok ağırlık", "Hafifletme seviye 1", "Hafifletme seviye 2" };
        public static readonly int[] LightPrice = { 0, 2800, 5200 };
        public static readonly string[] ExhaustNames = { "Stok", "Spor egzoz", "Yarış egzozu (alev)" };
        public static readonly int[] ExhaustPrice = { 0, 1800, 4500 };
        public static readonly string[] PerfNames = { "MOTOR", "FREN", "TURBO", "SÜSPANSİYON", "NİTRO" };
        public static readonly int[] PerfMax = { 3, 3, 1, 3, 3 };
        public static readonly int[][] PerfPrice =
        {
            new[] { 0, 4000, 9000, 16000 }, new[] { 0, 2500, 5000, 9000 }, new[] { 0, 15000 }, new[] { 0, 2000, 4500, 8000 }, new[] { 0, 3000, 6000, 10000 }
        };
        // jant degisimi: bu arabalarin tekerleri (oran ayarlanarak) takilir
        public static readonly string[] RimDonors = { "taurino_furia", "arrow_strale", "corvallo_rosso", "g_entity", "nisora_kaze", "bavaro_m", "g_dominator_gtx", "g_alpha", "g_baller", "t_spor" };
        public static readonly int[] RimPrice = { 6500, 6000, 5500, 5200, 4800, 4200, 3600, 3400, 3000, 2600 };

        public static string RimName(int i)
        {
            if (i <= 0) return "Stok";
            CarDef d = CarLib.Find(RimDonors[i - 1]);
            return (d != null ? d.name : RimDonors[i - 1]) + " jantı";
        }

        public static ModData Load(string model)
        {
            string js = PlayerPrefs.GetString("mod_" + model, "");
            if (string.IsNullOrEmpty(js)) return new ModData();
            try { ModData m = JsonUtility.FromJson<ModData>(js); return m ?? new ModData(); }
            catch { return new ModData(); }
        }

        public static void Save(string model, ModData m)
        {
            PlayerPrefs.SetString("mod_" + model, JsonUtility.ToJson(m));
            PlayerPrefs.Save();
        }

        public static void ApplySaved(Vehicle v)
        {
            if (v == null || v.def == null) return;
            v.owned = true;
            ModData m = Load(v.def.model);
            if (SuperAv.Is(v.def.model)) { SuperAv.Force(v.def.model, m); Apply(v, m); return; }
            if (IsStock(m) && v.GetComponent<ModRig>() == null) return;
            Apply(v, m);
        }

        public static bool IsStock(ModData m) { return Total(new ModData(), m, false) == 0 && m.paint < 0 && string.IsNullOrEmpty(m.plate) && m.number == 0 && string.IsNullOrEmpty(m.decals); }

        public static void Apply(Vehicle v, ModData m)
        {
            if (v == null) return;
            // ozel kit (arabanin kitli modeli): gorunus degisecekse once modlari sifirla, sonra modeli degistir
            string want = m != null && m.kit == 4 && HasSpecialKit(v.def.model) ? v.def.model + "_kit" : v.def.model;
            if (want != v.VisualModel)
            {
                ModRig old = v.GetComponent<ModRig>();
                if (old != null) { old.Apply(new ModData()); UnityEngine.Object.DestroyImmediate(old); }
                v.SwapVisual(CarLib.Prefab(want), want);
            }
            ModRig r = v.GetComponent<ModRig>();
            if (r == null) { r = v.gameObject.AddComponent<ModRig>(); r.Init(v); }
            r.Apply(m);
        }

        /// <summary>Performans parcalarini taban arac degerlerine uygular.</summary>
        public static CarDef Perf(CarDef b, ModData m)
        {
            CarDef d = b.Clone();
            d.accel = b.accel * (1f + 0.07f * m.engine + 0.12f * m.turbo);
            d.maxSpeed = b.maxSpeed * (1f + 0.035f * m.engine + 0.05f * m.turbo);
            d.brake = b.brake * (1f + 0.15f * m.brakes);
            d.grip = b.grip * (1f + 0.045f * m.susp);
            // lastik tipi
            // (yagmur etkisi Vehicle.TireMul'da her karede hesaplanir)
            switch (m.tire)
            {
                case 1: d.grip *= 1.12f; break;
                case 2: d.grip *= 0.9f; d.accel *= 1.02f; break;
                case 3: d.grip *= 0.97f; break;
            }
            // sanziman orani
            switch (m.gear)
            {
                case 1: d.accel *= 1.1f; d.maxSpeed *= 0.95f; break;
                case 2: d.accel *= 0.93f; d.maxSpeed *= 1.07f; break;
                case 3: d.accel *= 1.06f; d.maxSpeed *= 1.03f; break;
            }
            // hafifletme
            d.accel *= 1f + 0.035f * m.light;
            d.brake *= 1f + 0.03f * m.light;
            return d;
        }

        // ---- fiyatlar: 'from' kayitli durum, 'to' secilen. Stoga donmek ucretsiz.
        public struct Line { public string name; public int price; }

        public static List<Line> Cart(ModData from, ModData to)
        {
            List<Line> l = new List<Line>();
            if (to.paint != from.paint && to.paint >= 0) l.Add(new Line { name = "Boya: " + ColorNames[to.paint], price = 1500 });
            if (to.finish != from.finish && to.finish > 0) l.Add(new Line { name = "Kaplama: " + FinishNames[to.finish], price = FinishPrice[to.finish] });
            if (to.rim != from.rim && to.rim > 0) l.Add(new Line { name = RimName(to.rim), price = RimPrice[to.rim - 1] });
            if (to.rimColor != from.rimColor && to.rimColor >= 0) l.Add(new Line { name = "Jant rengi: " + ColorNames[to.rimColor], price = 900 });
            if (to.caliper != from.caliper && to.caliper >= 0) l.Add(new Line { name = "Kaliper: " + ColorNames[to.caliper], price = 700 });
            if ((to.spoiler != from.spoiler || to.spoilerMat != from.spoilerMat) && to.spoiler > 0) l.Add(new Line { name = "Spoyler: " + SpoilerNames[to.spoiler], price = SpoilerPrice[to.spoiler] + (to.spoilerMat == 1 ? 1200 : 0) });
            if (to.camber != from.camber && to.camber > 0) l.Add(new Line { name = "Kamber: " + CamberNames[to.camber], price = CamberPrice[to.camber] });
            if (to.kit != from.kit && to.kit > 0) l.Add(new Line { name = "Body kit: " + (to.kit == 4 ? "özel kit" : KitNames[to.kit]), price = KitPrice[Mathf.Clamp(to.kit, 0, KitPrice.Length - 1)] });
            if (to.height != from.height && to.height != 0) l.Add(new Line { name = "Yükseklik: " + HeightNames[to.height + 3], price = 1200 });
            if (to.tint != from.tint && to.tint > 0) l.Add(new Line { name = "Cam filmi: " + TintNames[to.tint], price = TintPrice[to.tint] });
            if (to.neon != from.neon && to.neon >= 0) l.Add(new Line { name = "Neon: " + ColorNames[to.neon], price = 3000 });
            if (to.head != from.head && to.head > 0) l.Add(new Line { name = "Far: " + HeadNames[to.head], price = 900 });
            if (to.smoke != from.smoke && to.smoke > 0) l.Add(new Line { name = "Lastik dumanı: " + ColorNames[to.smoke - 1], price = 1200 });
            if ((to.plate ?? "") != (from.plate ?? "") && !string.IsNullOrEmpty(to.plate)) l.Add(new Line { name = "Plaka: " + to.plate, price = 500 });
            if (to.exhaust != from.exhaust && to.exhaust > 0) l.Add(new Line { name = ExhaustNames[to.exhaust], price = ExhaustPrice[to.exhaust] });
            if (to.horn != from.horn && to.horn > 0) l.Add(new Line { name = HornNames[to.horn], price = HornPrice[to.horn] });
            if (to.tire != from.tire && to.tire > 0) l.Add(new Line { name = TireNames[to.tire], price = TirePrice[to.tire] });
            if (to.gear != from.gear && to.gear > 0) l.Add(new Line { name = GearNames[to.gear], price = GearPrice[to.gear] });
            if (to.light > from.light) l.Add(new Line { name = LightNames[to.light], price = LightPrice[to.light] - LightPrice[from.light] });
            if (to.number != from.number && to.number > 0) l.Add(new Line { name = "Yarış numarası: " + to.number, price = 600 });
            int nd = Decals.NewCount(from.decals, to.decals);
            if (nd > 0) l.Add(new Line { name = "Çıkartma x" + nd, price = nd * Decals.Price });
            int[] f = { from.engine, from.brakes, from.turbo, from.susp, from.nitro }, t = { to.engine, to.brakes, to.turbo, to.susp, to.nitro };
            for (int i = 0; i < 5; i++)
                if (t[i] > f[i])
                {
                    int p = 0;
                    for (int k = f[i] + 1; k <= t[i]; k++) p += PerfPrice[i][k];
                    l.Add(new Line { name = PerfNames[i] + " seviye " + t[i], price = p });
                }
            return l;
        }

        public static int Total(ModData from, ModData to, bool unused = true)
        {
            int s = 0;
            foreach (Line ln in Cart(from, to)) s += ln.price;
            return s;
        }

        // ---------------------------------------------------------------- piksel yazi (plaka / numara)
        static readonly string[] Glyphs =
        {
            "0E11111F111111", "1E11111E11111E", "0E11101010110E", "1E11111111111E", "1F10101E10101F", "1F10101E101010", "0E11101711110F",
            "1111111F111111", "0E04040404040E", "0702020202120C", "11121418141211", "1010101010101F", "111B1515111111",
            "11111915131111", "0E11111111110E", "1E11111E101010", "0E11111115120D", "1E11111E141211", "0F10100E01011E", "1F040404040404",
            "1111111111110E", "11111111110A04", "1111111515150A", "11110A040A1111", "11110A04040404", "1F01020408101F",
            "0E11131519110E", "040C040404040E", "0E11010204081F", "1F02040201110E", "02060A121F0202", "1F101E0101110E", "0608101E11110E",
            "1F010204080808", "0E11110E11110E", "0E11110F01020C"
        };

        static int[] Glyph(char ch)
        {
            string g = null;
            if (ch >= 'A' && ch <= 'Z') g = Glyphs[ch - 'A'];
            else if (ch >= '0' && ch <= '9') g = Glyphs[26 + ch - '0'];
            else if (ch == '-') g = "0000001F000000";
            if (g == null) return null;
            int[] rows = new int[7];
            for (int i = 0; i < 7 && i * 2 + 1 < g.Length; i++) rows[i] = Convert.ToInt32(g.Substring(i * 2, 2), 16);
            return rows;
        }

        public static string CleanPlate(string s)
        {
            if (s == null) return "";
            s = s.ToUpperInvariant().Replace('Ç', 'C').Replace('Ğ', 'G').Replace('İ', 'I').Replace('Ö', 'O').Replace('Ş', 'S').Replace('Ü', 'U');
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (char c in s)
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ' || c == '-') { if (b.Length < 8) b.Append(c); }
            string res = b.ToString();
            return Kufur.Var(res) ? "" : res;   // uygunsuz plaka kabul edilmez
        }

        static void DrawText(Color32[] px, int w, int h, string text, int x0, int y0, int sc, Color32 col)
        {
            int x = x0;
            foreach (char ch in text)
            {
                int[] g = Glyph(ch);
                if (g != null)
                    for (int r = 0; r < 7; r++)
                        for (int c = 0; c < 5; c++)
                            if ((g[r] & (1 << (4 - c))) != 0)
                                for (int yy = 0; yy < sc; yy++)
                                    for (int xx = 0; xx < sc; xx++)
                                    {
                                        int px_ = x + c * sc + xx, py = y0 + (6 - r) * sc + yy;
                                        if (px_ >= 0 && px_ < w && py >= 0 && py < h) px[py * w + px_] = col;
                                    }
                x += 6 * sc;
            }
        }

        public static Texture2D PlateTex(string text)
        {
            int w = 256, h = 64;
            Color32[] px = new Color32[w * h];
            Color32 white = new Color32(245, 245, 240, 255), black = new Color32(15, 15, 18, 255), blue = new Color32(20, 60, 170, 255);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || y < 4 || x >= w - 4 || y >= h - 4;
                    px[y * w + x] = border ? black : (x < 30 ? blue : white);
                }
            DrawText(px, w, h, "TR", 4, 8, 2, white);
            int tw = text.Length * 24 - 4;
            DrawText(px, w, h, text, 30 + (w - 30 - tw) / 2, 18, 4, black);
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.Apply(true);
            t.anisoLevel = 4;
            return t;
        }

        public static Texture2D NumberTex(int n)
        {
            int s = 96;
            Color32[] px = new Color32[s * s];
            float r = s * 0.48f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - s / 2f + 0.5f) * (x - s / 2f + 0.5f) + (y - s / 2f + 0.5f) * (y - s / 2f + 0.5f));
                    px[y * s + x] = d > r ? new Color32(0, 0, 0, 0) : (d > r - 5f ? new Color32(15, 15, 18, 255) : new Color32(245, 245, 240, 255));
                }
            string t = n.ToString();
            int sc = 5, tw = t.Length * 6 * sc - sc;
            DrawText(px, s, s, t, (s - tw) / 2, (s - 7 * sc) / 2, sc, new Color32(15, 15, 18, 255));
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Texture2D glowTex;
        public static Texture2D GlowTex()
        {
            if (glowTex != null) return glowTex;
            int n = 64;
            glowTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(dx) * 0.85f, Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
                    float a = Mathf.Clamp01(1f - d);
                    px[y * n + x] = new Color(1, 1, 1, a * a);
                }
            glowTex.SetPixels(px);
            glowTex.Apply();
            glowTex.wrapMode = TextureWrapMode.Clamp;
            return glowTex;
        }

        // ---------------------------------------------------------------- govde olculeri (model basina bir kez)
        public class Geo
        {
            public float minZ, maxZ, minY, maxY, width, length;
            public float trunkY, trunkZ, plateY, plateZ, sideX, sideY;
            public float deckZ, deckW;          // arka ust yuzeyin (bagaj / tavan arkasi) arka kenari ve genisligi
            public Vector3[] rear = new Vector3[0];
            // arka yarinin ust yuzey yukseklik haritasi (govde ucgenlerinden taranir): spoyler oturtma icin
            public float hx0, hz0, hcell = 0.03f;
            public int hnx, hnz;
            public float[] top;

            /// <summary>(x,z) hucresindeki govde ust yuzeyi; govde yoksa NegativeInfinity.</summary>
            public float Top(float x, float z)
            {
                if (top == null) return float.NegativeInfinity;
                int ix = (int)((x - hx0) / hcell), iz = (int)((z - hz0) / hcell);
                if (ix < 0 || iz < 0 || ix >= hnx || iz >= hnz) return float.NegativeInfinity;
                return top[iz * hnx + ix];
            }

            /// <summary>Govdenin (x,z) civarindaki en ust yuzey yuksekligi.</summary>
            public float SurfY(float x, float z, float r)
            {
                float best = float.MinValue;
                for (int i = 0; i < rear.Length; i++)
                {
                    Vector3 p = rear[i];
                    if (Mathf.Abs(p.x - x) < r && Mathf.Abs(p.z - z) < r && p.y > best) best = p.y;
                }
                return best > float.MinValue ? best : trunkY;
            }
        }

        static readonly Dictionary<string, Geo> geoCache = new Dictionary<string, Geo>();

        // --- fabrika kanadi: spoyler takilinca govdeden cikarilir (Resources/Wing/<model>.txt: kanat ucgenlerinin merkezleri)
        static readonly Dictionary<string, HashSet<long>> wingSets = new Dictionary<string, HashSet<long>>();
        static readonly Dictionary<string, Mesh> strippedCache = new Dictionary<string, Mesh>();
        const float WQ = 0.002f;
        static long WKey(int x, int y, int z) { return ((long)(x + 200000) * 400000L + (y + 200000)) * 400000L + (z + 200000); }

        /// <summary>Ustu acik / spoyler takilamayan araclar.</summary>
        // spoyler sadece spor arabalarda, tek model (sokak kanadi)
        static readonly HashSet<string> sportCars = new HashSet<string> {
            "taurino_furia", "arrow_strale", "corvallo_rosso", "g_entity", "nisora_kaze", "g_carbonizzare",
            "bavaro_m", "g_dominator", "g_dominator_gtx", "g_alpha", "t_spor", "t_coupe" };
        static CarMods() { foreach (string k in KCars.Sport) sportCars.Add(k); }
        public const int SpoilerOnly = 2;
        public static bool NoSpoiler(string model) { return !sportCars.Contains(model); }
        public static bool NoKit(string model) { return !sportCars.Contains(model); }

        static readonly Dictionary<string, Mesh> kitCache = new Dictionary<string, Mesh>();

        /// <summary>
        /// Govdenin alt hattini olcup ona oturan body kit mesh'i uretir (arac koordinati):
        /// on tamponun alt kenarini izleyen lip/splitter, iki yanda tekerler arasi marspiyel, (yaris kitinde) arka difuzor.
        /// </summary>
        class KitPart { public int type; public Vector3[] r; public int[] t; }
        static List<KitPart> kitParts;

        static List<KitPart> KitParts()
        {
            if (kitParts != null) return kitParts;
            kitParts = new List<KitPart>();
            TextAsset ta = Resources.Load<TextAsset>("Kit/adro");
            if (ta == null) return kitParts;
            try
            {
                using (System.IO.BinaryReader br = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
                {
                    br.ReadBytes(4);
                    int n = br.ReadInt32();
                    for (int p = 0; p < n; p++)
                    {
                        KitPart kp = new KitPart { type = br.ReadSByte() };
                        int nv = br.ReadInt32(), nt = br.ReadInt32();
                        kp.r = new Vector3[nv];
                        for (int i = 0; i < nv; i++) kp.r[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        kp.t = new int[nt * 3];
                        for (int i = 0; i < nt * 3; i++) kp.t[i] = br.ReadInt32();
                        kitParts.Add(kp);
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[CarMods] kit verisi okunamadi: " + e.Message); kitParts.Clear(); }
            return kitParts;
        }

        static float Lerp1(float[] xs, float[] v, float x)
        {
            if (x <= xs[0]) return v[0];
            if (x >= xs[xs.Length - 1]) return v[v.Length - 1];
            for (int i = 1; i < xs.Length; i++)
                if (x <= xs[i]) { float t = (x - xs[i - 1]) / Mathf.Max(1e-5f, xs[i] - xs[i - 1]); return Mathf.Lerp(v[i - 1], v[i], t); }
            return v[v.Length - 1];
        }

        /// <summary>
        /// Gercek 3D kit parcalari (ADRO tarzi karbon aero: on splitter + kanardlar, yan marspiyel, arka difuzor).
        /// Parcalar kaynak arabanin tampon/esik hattina gore goreli saklanir; burada bu arabanin hattina yeniden oturtulur.
        /// </summary>
        public static Mesh KitMesh(Vehicle v, int k)
        {
            string ck = v.VisualModel + "|" + k;
            Mesh cm;
            if (kitCache.TryGetValue(ck, out cm)) return cm;
            List<KitPart> parts = KitParts();
            if (parts.Count > 0)
            {
                Mesh dm = KitFromData(v, k, parts);
                if (dm != null) { kitCache[ck] = dm; return dm; }
            }
            return KitProcedural(v, k, ck);
        }

        static Mesh KitFromData(Vehicle v, int k, List<KitPart> parts)
        {
            Transform bt = v.transform.Find("body");
            MeshFilter mf = bt != null ? bt.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return null;
            Vector3 off = bt.localPosition;
            Vector3[] all = mf.sharedMesh.vertices;
            Bounds b = v.body;
            float yCut = b.min.y + b.size.y * 0.45f;
            List<Vector3> low = new List<Vector3>();
            int st = Mathf.Max(1, all.Length / 60000);
            for (int i = 0; i < all.Length; i += st) { Vector3 p = all[i] + off; if (p.y < yCut) low.Add(p); }
            if (low.Count < 50) return null;
            const float bin = 0.05f;
            float fz = float.MinValue, rz = float.MaxValue, R = 0.33f;
            for (int i = 0; i < 4; i++)
            {
                if (v.wheelPos[i].z > fz) fz = v.wheelPos[i].z;
                if (v.wheelPos[i].z < rz) rz = v.wheelPos[i].z;
                if (v.radius[i] > 0.1f) R = v.radius[i];
            }
            // on / arka tampon alt hatti (kaynak veriyle ayni olcum)
            System.Func<int, float[][]> endLine = sign =>
            {
                float edge = sign > 0 ? b.max.z : b.min.z;
                float minY = float.MaxValue;
                foreach (Vector3 p in low) if ((sign > 0 ? p.z > edge - 0.45f : p.z < edge + 0.45f) && p.y < minY) minY = p.y;
                float hw = 0f;
                foreach (Vector3 p in low) if ((sign > 0 ? p.z > edge - 0.3f : p.z < edge + 0.3f) && p.y < minY + 0.12f && Mathf.Abs(p.x) > hw) hw = Mathf.Abs(p.x);
                if (hw < 0.3f) hw = b.size.x * 0.4f;
                int n = Mathf.Max(4, Mathf.CeilToInt(hw * 2f / bin) + 1);
                float[] xs = new float[n], Z = new float[n], Y = new float[n];
                for (int j = 0; j < n; j++)
                {
                    float x = -hw + j * (hw * 2f / (n - 1)), ez = sign > 0 ? float.MinValue : float.MaxValue, ey = float.MaxValue;
                    foreach (Vector3 p in low)
                        if (Mathf.Abs(p.x - x) < bin && (sign > 0 ? p.z > edge - 0.6f : p.z < edge + 0.6f) && p.y < minY + 0.16f)
                        { if (sign > 0 ? p.z > ez : p.z < ez) ez = p.z; if (p.y < ey) ey = p.y; }
                    xs[j] = x; Z[j] = (ez > float.MinValue && ez < float.MaxValue) ? ez : edge - 0.1f * sign; Y[j] = ey < float.MaxValue ? ey : minY;
                }
                Smooth(Z, 2); Smooth(Y, 2);
                return new[] { xs, Z, Y, new[] { hw } };
            };
            float[][] F = endLine(1), Rr = endLine(-1);
            float zA = rz + R + 0.1f, zB = fz - R - 0.1f;
            int ns = Mathf.Max(2, Mathf.CeilToInt((zB - zA) / bin) + 1);
            float[] sz = new float[ns], SX = new float[ns], SY = new float[ns];
            for (int j = 0; j < ns; j++)
            {
                float z = zA + j * bin, my = float.MaxValue, ox = 0f;
                foreach (Vector3 p in low) if (Mathf.Abs(p.z - z) < bin && p.x > 0f && p.y < my) my = p.y;
                foreach (Vector3 p in low) if (Mathf.Abs(p.z - z) < bin && p.x > 0f && p.y < my + 0.2f && p.x > ox) ox = p.x;
                sz[j] = z; SX[j] = ox; SY[j] = my < float.MaxValue ? my : b.min.y + 0.15f;
            }
            Smooth(SX, 3); Smooth(SY, 3);
            const float srcHalfF = 0.846f, srcHalfR = 0.758f;
            List<Vector3> V = new List<Vector3>();
            List<int> T = new List<int>();
            foreach (KitPart kp in parts)
            {
                if (kp.type == 2 && k < 3) continue;
                if (kp.type == 1)
                {
                    for (int side = 1; side >= -1; side -= 2)
                    {
                        int b0 = V.Count;
                        foreach (Vector3 r in kp.r)
                        {
                            float z = zA + r.z * (zB - zA), zc = Mathf.Clamp(z, sz[0], sz[ns - 1]);
                            V.Add(new Vector3(side * (Lerp1(sz, SX, zc) + r.x), Lerp1(sz, SY, zc) + r.y - 0.004f, z));
                        }
                        AddTris(T, kp.t, b0, side < 0);
                    }
                    continue;
                }
                float[][] L = kp.type == 0 ? F : Rr;
                float hw = L[3][0], sc = Mathf.Clamp(hw / (kp.type == 0 ? srcHalfF : srcHalfR), 0.85f, 1.2f);
                int c0 = V.Count;
                foreach (Vector3 r in kp.r)
                {
                    float x = r.x * hw, xc = Mathf.Clamp(x, -hw, hw);
                    V.Add(new Vector3(x, Lerp1(L[0], L[2], xc) + r.y * sc - 0.004f, Lerp1(L[0], L[1], xc) + r.z * sc));
                }
                AddTris(T, kp.t, c0, false);
            }
            if (V.Count == 0) return null;
            // iki yuzlu: kaynak modelin yuz yonu farkli olabilir, arka yuzleri ayri noktalarla ekle
            int nv = V.Count, nt = T.Count;
            for (int i = 0; i < nv; i++) V.Add(V[i]);
            for (int i = 0; i < nt; i += 3) { T.Add(T[i] + nv); T.Add(T[i + 2] + nv); T.Add(T[i + 1] + nv); }
            Mesh mesh = new Mesh { name = "bodykit3d_" + v.def.model };
            if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(V); mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static void AddTris(List<int> T, int[] src, int b0, bool flip)
        {
            for (int i = 0; i + 2 < src.Length; i += 3)
            {
                if (!flip) { T.Add(b0 + src[i]); T.Add(b0 + src[i + 1]); T.Add(b0 + src[i + 2]); }
                else { T.Add(b0 + src[i]); T.Add(b0 + src[i + 2]); T.Add(b0 + src[i + 1]); }
            }
        }

        static Mesh KitProcedural(Vehicle v, int k, string ck)
        {
            Transform bt = v.transform.Find("body");
            MeshFilter mf = bt != null ? bt.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { kitCache[ck] = null; return null; }
            Vector3 off = bt.localPosition;
            Vector3[] all = mf.sharedMesh.vertices;
            Bounds b = v.body;
            float L = b.size.z, W = b.size.x;
            // teker konumlari ve yaricap
            float fz = float.MinValue, rz = float.MaxValue, R = 0.33f;
            for (int i = 0; i < 4; i++)
            {
                if (v.wheelPos[i].z > fz) fz = v.wheelPos[i].z;
                if (v.wheelPos[i].z < rz) rz = v.wheelPos[i].z;
                if (v.radius[i] > 0.1f) R = v.radius[i];
            }
            // alt yari noktalari
            List<Vector3> low = new List<Vector3>();
            float yCut = b.min.y + b.size.y * 0.45f;
            int st = Mathf.Max(1, all.Length / 60000);
            for (int i = 0; i < all.Length; i += st) { Vector3 p = all[i] + off; if (p.y < yCut) low.Add(p); }
            if (low.Count < 50) { kitCache[ck] = null; return null; }
            List<Vector3> V = new List<Vector3>();
            List<int> T = new List<int>();
            const float bin = 0.05f;

            // --- yan marspiyel: arka tekerin onu ile on tekerin arkasi arasi
            float zA = rz + R + 0.1f, zB = fz - R - 0.1f;
            if (zB - zA > 0.4f)
            {
                int n = Mathf.CeilToInt((zB - zA) / bin) + 1;
                for (int s = -1; s <= 1; s += 2)
                {
                    float[] sx = new float[n], sy = new float[n];
                    for (int j = 0; j < n; j++)
                    {
                        float z = zA + j * bin, minY = float.MaxValue;
                        foreach (Vector3 p in low) if (Mathf.Abs(p.z - z) < bin && p.x * s > 0f && p.y < minY) minY = p.y;
                        float ox = 0f;
                        foreach (Vector3 p in low) if (Mathf.Abs(p.z - z) < bin && p.y < minY + 0.2f && p.x * s > ox) ox = p.x * s;
                        sx[j] = ox; sy[j] = minY < float.MaxValue ? minY : b.min.y + 0.15f;
                    }
                    Smooth(sx, 3); Smooth(sy, 3);
                    // kesit: govdeye 2 cm gomulu ust, disari 3,5 cm, esigin 4 cm altina
                    Vector2[] sec = { new Vector2(-0.025f, 0.06f), new Vector2(0.03f, 0.05f), new Vector2(0.035f, -0.025f), new Vector2(0.01f, -0.04f), new Vector2(-0.04f, -0.04f) };
                    Extrude(V, T, n, j => new Vector3(0f, sy[j], zA + j * bin), j => sx[j], sec, s, true);
                }
            }
            // --- on lip / splitter: on tamponun alt kenarini izler
            {
                float minYf = float.MaxValue;
                foreach (Vector3 p in low) if (p.z > b.max.z - 0.45f && p.y < minYf) minYf = p.y;
                float halfW = 0f;
                foreach (Vector3 p in low) if (p.z > b.max.z - 0.3f && p.y < minYf + 0.12f && Mathf.Abs(p.x) > halfW) halfW = Mathf.Abs(p.x);
                halfW *= 0.94f;
                int n = Mathf.Max(4, Mathf.CeilToInt(halfW * 2f / bin) + 1);
                float[] fzs = new float[n], fys = new float[n];
                for (int j = 0; j < n; j++)
                {
                    float x = -halfW + j * (halfW * 2f / (n - 1)), mz = float.MinValue, my = float.MaxValue;
                    foreach (Vector3 p in low) if (Mathf.Abs(p.x - x) < bin && p.z > b.max.z - 0.6f && p.y < minYf + 0.16f) { if (p.z > mz) mz = p.z; if (p.y < my) my = p.y; }
                    fzs[j] = mz > float.MinValue ? mz : b.max.z - 0.1f; fys[j] = my < float.MaxValue ? my : minYf;
                }
                Smooth(fzs, 2); Smooth(fys, 2);
                float lipOut = k == 3 ? 0.09f : 0.06f;
                // kesit (y, z goreli): govdenin 12 cm icinden one lipOut kadar tasar, 2,5 cm kalin
                Vector2[] sec = { new Vector2(0.025f, -0.12f), new Vector2(0.02f, lipOut - 0.01f), new Vector2(0.0f, lipOut), new Vector2(-0.012f, lipOut - 0.005f), new Vector2(-0.012f, -0.12f) };
                int b0 = V.Count;
                for (int j = 0; j < n; j++)
                {
                    float x = -halfW + j * (halfW * 2f / (n - 1));
                    float taper = Mathf.Clamp01((halfW - Mathf.Abs(x)) / 0.12f) * 0.7f + 0.3f;
                    foreach (Vector2 q in sec) V.Add(new Vector3(x, fys[j] - 0.005f + q.x, fzs[j] + (q.y > 0f ? q.y * taper : q.y)));
                }
                Strip(T, b0, n, sec.Length, false);
                Cap(V, T, b0, sec.Length, false); Cap(V, T, b0 + (n - 1) * sec.Length, sec.Length, true);
            }
            // --- arka difuzor (yaris kiti)
            if (k == 3)
            {
                float minYr = float.MaxValue, backZ = float.MaxValue;
                foreach (Vector3 p in low) if (p.z < b.min.z + 0.45f && p.y < minYr) minYr = p.y;
                foreach (Vector3 p in low) if (p.y < minYr + 0.15f && Mathf.Abs(p.x) < W * 0.3f && p.z < backZ) backZ = p.z;
                float hw = W * 0.36f, y0 = minYr - 0.005f, z0 = backZ - 0.02f, z1 = backZ + 0.42f;
                Box(V, T, new Vector3(0f, y0, (z0 + z1) * 0.5f), new Vector3(hw * 2f, 0.015f, z1 - z0));
                for (int f = 0; f < 5; f++)
                {
                    float x = -hw * 0.8f + f * (hw * 1.6f / 4f);
                    Box(V, T, new Vector3(x, y0 + 0.05f, z0 + 0.16f), new Vector3(0.012f, 0.1f, 0.32f));
                }
            }
            Mesh mesh = new Mesh { name = "bodykit_" + v.def.model };
            if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(V); mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            kitCache[ck] = mesh;
            return mesh;
        }

        static void Smooth(float[] a, int r)
        {
            float[] c = (float[])a.Clone();
            for (int i = 0; i < a.Length; i++)
            {
                float s = 0f; int n = 0;
                for (int j = Mathf.Max(0, i - r); j <= Mathf.Min(a.Length - 1, i + r); j++) { s += c[j]; n++; }
                a[i] = s / n;
            }
        }

        // kesit boyunca z yonunde cekim (marspiyel): sec.x = disari (x), sec.y = yukari (y)
        static void Extrude(List<Vector3> V, List<int> T, int n, System.Func<int, Vector3> basePt, System.Func<int, float> outX, Vector2[] sec, int side, bool caps)
        {
            int b0 = V.Count;
            for (int j = 0; j < n; j++)
            {
                Vector3 bp = basePt(j); float ox = outX(j);
                float t = Mathf.Clamp01(Mathf.Min(j, n - 1 - j) / 3f) * 0.6f + 0.4f;   // uclarda incelir
                foreach (Vector2 q in sec) V.Add(new Vector3(side * (ox + (q.x > 0f ? q.x * t : q.x)), bp.y + q.y * (q.y < 0f ? t : 1f), bp.z));
            }
            Strip(T, b0, n, sec.Length, side < 0);
            if (caps) { Cap(V, T, b0, sec.Length, side > 0); Cap(V, T, b0 + (n - 1) * sec.Length, sec.Length, side < 0); }
        }

        static void Strip(List<int> T, int b0, int n, int m, bool flip)
        {
            for (int j = 0; j < n - 1; j++)
                for (int q = 0; q < m; q++)
                {
                    int a = b0 + j * m + q, b = b0 + j * m + (q + 1) % m, c = a + m, d = b + m;
                    if (!flip) { T.Add(a); T.Add(c); T.Add(b); T.Add(b); T.Add(c); T.Add(d); }
                    else { T.Add(a); T.Add(b); T.Add(c); T.Add(b); T.Add(d); T.Add(c); }
                }
        }

        static void Cap(List<Vector3> V, List<int> T, int b0, int m, bool flip)
        {
            for (int q = 1; q < m - 1; q++)
            {
                if (!flip) { T.Add(b0); T.Add(b0 + q); T.Add(b0 + q + 1); }
                else { T.Add(b0); T.Add(b0 + q + 1); T.Add(b0 + q); }
            }
        }

        static void Box(List<Vector3> V, List<int> T, Vector3 c, Vector3 s)
        {
            int b0 = V.Count; Vector3 h = s * 0.5f;
            for (int i = 0; i < 8; i++) V.Add(c + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
            int[] f = { 0,2,1, 1,2,3, 4,5,6, 5,7,6, 0,1,4, 1,5,4, 2,6,3, 3,6,7, 0,4,2, 2,4,6, 1,3,5, 3,7,5 };
            foreach (int i in f) T.Add(b0 + i);
        }

        public static HashSet<long> WingSet(string model)
        {
            HashSet<long> set;
            if (wingSets.TryGetValue(model, out set)) return set;
            set = null;
            TextAsset ta = Resources.Load<TextAsset>("Wing/" + model);
            if (ta != null)
            {
                set = new HashSet<long>();
                foreach (string ln in ta.text.Split('\n'))
                {
                    string[] f = ln.Trim().Split(' ');
                    if (f.Length < 3) continue;
                    float x, y, z;
                    if (!float.TryParse(f[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) continue;
                    if (!float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y)) continue;
                    if (!float.TryParse(f[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out z)) continue;
                    set.Add(WKey(Mathf.RoundToInt(x / WQ), Mathf.RoundToInt(y / WQ), Mathf.RoundToInt(z / WQ)));
                }
            }
            wingSets[model] = set;
            return set;
        }

        static bool InWing(HashSet<long> set, Vector3 c)
        {
            int x = Mathf.RoundToInt(c.x / WQ), y = Mathf.RoundToInt(c.y / WQ), z = Mathf.RoundToInt(c.z / WQ);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    for (int d = -1; d <= 1; d++)
                        if (set.Contains(WKey(x + a, y + b, z + d))) return true;
            return false;
        }

        /// <summary>Govde mesh'inin fabrika kanadi cikarilmis kopyasi (model basina bir kez).</summary>
        public static Mesh Stripped(string model, Mesh src, Vector3 off)
        {
            Mesh m;
            if (strippedCache.TryGetValue(model, out m)) return m;
            HashSet<long> set = WingSet(model);
            if (set == null || src == null || !src.isReadable) { strippedCache[model] = null; return null; }
            m = UnityEngine.Object.Instantiate(src);
            m.name = src.name + "_kanatsiz";
            Vector3[] vs = src.vertices;
            int removed = 0;
            for (int sm = 0; sm < src.subMeshCount; sm++)
            {
                int[] tri = src.GetTriangles(sm);
                List<int> keep = new List<int>(tri.Length);
                for (int k = 0; k + 2 < tri.Length; k += 3)
                {
                    Vector3 c = (vs[tri[k]] + vs[tri[k + 1]] + vs[tri[k + 2]]) / 3f + off;
                    if (InWing(set, c)) { removed++; continue; }
                    keep.Add(tri[k]); keep.Add(tri[k + 1]); keep.Add(tri[k + 2]);
                }
                m.SetTriangles(keep, sm);
            }
            Debug.Log("[CarMods] " + model + " fabrika kanadi cikarildi: " + removed + " ucgen");
            strippedCache[model] = m;
            return m;
        }

        /// <summary>Govdenin arka %55'inin ust yuzeyini 3 cm'lik hucrelere tarar (her hucrede en yuksek nokta).</summary>
        static void HeightMap(Geo g, Mesh mesh, Vector3 off, HashSet<long> wing)
        {
            float c = g.hcell;
            g.hx0 = -g.width * 0.5f - 0.05f; g.hz0 = g.minZ - 0.05f;
            float zMax = g.minZ + g.length * 0.55f;
            g.hnx = Mathf.CeilToInt((g.width + 0.1f) / c); g.hnz = Mathf.CeilToInt((zMax - g.hz0) / c);
            float[] t = new float[g.hnx * g.hnz];
            for (int i = 0; i < t.Length; i++) t[i] = float.NegativeInfinity;
            Vector3[] vs = mesh.vertices;
            int[] tri = mesh.triangles;
            for (int k = 0; k + 2 < tri.Length; k += 3)
            {
                Vector3 a = vs[tri[k]] + off, b = vs[tri[k + 1]] + off, d = vs[tri[k + 2]] + off;
                if (a.z > zMax && b.z > zMax && d.z > zMax) continue;
                if (wing != null && InWing(wing, (a + b + d) / 3f)) continue;
                float e = Mathf.Max((b - a).magnitude, Mathf.Max((d - a).magnitude, (d - b).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(e / (c * 0.6f)), 1, 80);
                Vector3 ab = (b - a) / n, ad = (d - a) / n;
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n - i; j++)
                    {
                        Vector3 p = a + ab * i + ad * j;
                        int ix = (int)((p.x - g.hx0) / c), iz = (int)((p.z - g.hz0) / c);
                        if (ix < 0 || iz < 0 || ix >= g.hnx || iz >= g.hnz) continue;
                        int id = iz * g.hnx + ix;
                        if (p.y > t[id]) t[id] = p.y;
                    }
            }
            g.top = t;
        }

        public struct Fit { public float sc, baseY, zc, zr, gapAvg, gapMax, width; public bool ok; public string note; }

        static readonly Dictionary<string, float> zoneCache = new Dictionary<string, float>();

        /// <summary>
        /// Arabanin spoyler yeri (arka kenar z): GT kanadiyla bir kez bulunur, butun spoylerler ayni bolgeye takilir
        /// (ayni arabada biri tavana biri bagaja gitmesin).
        /// </summary>
        static float CenterTop(Geo g, float z)
        {
            float t = float.NegativeInfinity;
            for (float x = -0.12f; x <= 0.121f; x += g.hcell) t = Mathf.Max(t, g.Top(x, z));
            return t;
        }

        public static float Zone(Geo g, string model)
        {
            float z;
            if (zoneCache.TryGetValue(model, out z)) return z;
            z = float.NaN;
            // tavan arkaya kadar uzaniyorsa (hatchback, SUV, van, station) ya da arkada kasa varsa (pikap):
            // spoyler tavanin arka kenarina takilir. Sedan/kupe/orta motorlu: bagaj/motor kapagina (GT kanadiyla aranir).
            if (g.top != null)
            {
                float zEndP = g.minZ + g.length * 0.55f, roofMax = float.NegativeInfinity;
                for (float zz = g.minZ; zz < zEndP; zz += g.hcell) roofMax = Mathf.Max(roofMax, CenterTop(g, zz));
                float edge = float.NaN;
                for (float zz = g.minZ; zz < zEndP; zz += g.hcell) if (CenterTop(g, zz) >= roofMax - 0.06f) { edge = zz; break; }
                if (!float.IsNaN(edge))
                {
                    bool hatch = edge - g.minZ < g.length * 0.23f;
                    float tail = float.NegativeInfinity;
                    for (float zz = g.minZ; zz < g.minZ + 0.15f; zz += g.hcell) tail = Mathf.Max(tail, CenterTop(g, zz));
                    // pikap kasasi: genis (|x|<35 cm) ve en az 60 cm boyunca kuyruktan 25 cm asagida kalan cukur
                    float deepLen = 0f;
                    for (float zz = g.minZ + 0.2f; zz < edge - 0.1f; zz += g.hcell)
                    {
                        float w = float.NegativeInfinity;
                        for (float x = -0.35f; x <= 0.351f; x += g.hcell) w = Mathf.Max(w, g.Top(x, zz));
                        if (!float.IsNegativeInfinity(w) && w < tail - 0.25f) deepLen += g.hcell;
                    }
                    bool bed = !float.IsNegativeInfinity(tail) && deepLen >= 0.6f;
                    if (hatch || bed) { zoneCache[model] = edge - 0.05f; return edge - 0.05f; }
                }
            }
            GameObject pf = Resources.Load<GameObject>("Props/s_gt");
            MeshFilter mf = pf != null ? pf.GetComponent<MeshFilter>() : null;
            if (mf != null && mf.sharedMesh != null)
            {
                Fit f = FitSpoiler(g, mf.sharedMesh, "s_gt", float.NaN);
                if (f.ok) z = f.zr;
            }
            zoneCache[model] = z;
            return z;
        }

        static readonly Dictionary<string, Vector3[]> spVertCache = new Dictionary<string, Vector3[]>();
        static readonly Dictionary<string, Mesh> fittedCache = new Dictionary<string, Mesh>();

        /// <summary>
        /// Spoyleri govdeye tam oturtur: kanat duz kalir, her ayak (ve ayak sutunu) altindaki yuzeye kadar uzatilir.
        /// Kuyruk tipi (lip) ise butun alt yuzuyle govdenin egrisini takip eder.
        /// </summary>
        public static Mesh Fitted(Geo g, Mesh src, string key, string model, float sc, float py, float pz)
        {
            string ck = model + "|" + key;
            Mesh m;
            if (fittedCache.TryGetValue(ck, out m) && m != null) return m;
            if (src == null || !src.isReadable || g.top == null) return src;
            m = UnityEngine.Object.Instantiate(src);
            m.name = src.name + "_" + model;
            Bounds pb = src.bounds;
            Vector3[] vs = src.vertices;
            bool lip = key == "s_lip";
            float H = pb.size.y;
            float bottom = py + pb.min.y * sc;            // spoylerin alt seviyesi (arac koordinati)
            // ayak kumeleri: alt %6'daki noktalar, 3 cm'lik izgarada komsuluk
            List<Vector4> feet = new List<Vector4>();     // x0,x1,z0,z1 (model birimi)
            if (!lip)
            {
                float footH = pb.min.y + H * 0.06f, cell = 0.03f / Mathf.Max(0.01f, sc);
                Dictionary<long, int> lab = new Dictionary<long, int>();
                List<Vector3> pts = new List<Vector3>();
                for (int i = 0; i < vs.Length; i++) if (vs[i].y <= footH) pts.Add(vs[i]);
                int[] id = new int[pts.Count];
                Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
                for (int i = 0; i < pts.Count; i++)
                {
                    long k = ((long)Mathf.FloorToInt(pts[i].x / cell) << 32) ^ (uint)Mathf.FloorToInt(pts[i].z / cell);
                    List<int> l; if (!grid.TryGetValue(k, out l)) { l = new List<int>(); grid[k] = l; }
                    l.Add(i); id[i] = -1;
                }
                int nc = 0;
                for (int i = 0; i < pts.Count; i++)
                {
                    if (id[i] >= 0) continue;
                    Vector4 bb = new Vector4(pts[i].x, pts[i].x, pts[i].z, pts[i].z);
                    Stack<int> st = new Stack<int>(); st.Push(i); id[i] = nc;
                    while (st.Count > 0)
                    {
                        int a = st.Pop(); Vector3 p = pts[a];
                        bb.x = Mathf.Min(bb.x, p.x); bb.y = Mathf.Max(bb.y, p.x); bb.z = Mathf.Min(bb.z, p.z); bb.w = Mathf.Max(bb.w, p.z);
                        int cx = Mathf.FloorToInt(p.x / cell), cz = Mathf.FloorToInt(p.z / cell);
                        for (int dx = -1; dx <= 1; dx++)
                            for (int dz = -1; dz <= 1; dz++)
                            {
                                List<int> l;
                                if (!grid.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cz + dz), out l)) continue;
                                foreach (int b in l) if (id[b] < 0) { id[b] = nc; st.Push(b); }
                            }
                    }
                    feet.Add(bb); nc++;
                }
            }
            float Hc = H * 0.55f, mg = 0.015f / Mathf.Max(0.01f, sc);
            float[] drop = new float[feet.Count];
            for (int f = 0; f < feet.Count; f++)
            {
                Vector4 bb = feet[f];
                float cx = (bb.x + bb.y) * 0.5f * sc, cz = pz + (bb.z + bb.w) * 0.5f * sc;
                float t = float.NegativeInfinity;
                for (float ox = -0.02f; ox <= 0.021f; ox += 0.02f)
                    for (float oz = -0.02f; oz <= 0.021f; oz += 0.02f) t = Mathf.Max(t, g.Top(cx + ox, cz + oz));
                drop[f] = float.IsNegativeInfinity(t) ? 0f : Mathf.Clamp(bottom - t + 0.006f, 0f, 0.3f);
            }
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 v = vs[i];
                float h = v.y - pb.min.y;
                if (lip)
                {
                    float t = g.Top(v.x * sc, pz + v.z * sc);
                    if (float.IsNegativeInfinity(t)) continue;
                    float d = Mathf.Clamp(bottom - t, 0f, 0.15f);
                    vs[i].y -= d / sc;
                    continue;
                }
                if (h >= Hc) continue;
                for (int f = 0; f < feet.Count; f++)
                {
                    Vector4 bb = feet[f];
                    if (v.x < bb.x - mg || v.x > bb.y + mg || v.z < bb.z - mg || v.z > bb.w + mg) continue;
                    vs[i].y -= drop[f] * (1f - h / Hc) / sc;
                    break;
                }
            }
            m.vertices = vs;
            m.RecalculateBounds();
            fittedCache[ck] = m;
            return m;
        }

        /// <summary>
        /// Spoyleri govdeye oturtur: arka kenardan one dogru 2 cm adimlarla dener; her konumda spoyler hic bir yerde
        /// govdeye girmeyecek en alcak yukseklige indirilir, ayaklarin govdeye degme boslugu olculur.
        /// Ayaklari yuzeye en iyi oturan, en arkadaki konum secilir.
        /// </summary>
        public static Fit FitSpoiler(Geo g, Mesh mesh, string key, float zone)
        {
            Fit best = new Fit { ok = false };
            if (g.top == null || mesh == null || !mesh.isReadable) return best;
            Bounds pb = mesh.bounds;
            Vector3[] sv;
            if (!spVertCache.TryGetValue(key, out sv))
            {
                Vector3[] all = mesh.vertices;
                int st = Mathf.Max(1, all.Length / 2500);
                List<Vector3> l = new List<Vector3>();
                for (int i = 0; i < all.Length; i += st) l.Add(all[i]);
                sv = l.ToArray();
                spVertCache[key] = sv;
            }
            bool lip = key == "s_lip";
            float footH = pb.min.y + pb.size.y * (lip ? 0.25f : 0.07f);
            float bestScore = float.MaxValue, bestScoreOk = float.MaxValue;
            Fit bestOk = new Fit { ok = false };
            float zStart = g.minZ, zEnd = g.minZ + g.length * 0.48f;
            if (!float.IsNaN(zone)) { zStart = Mathf.Max(g.minZ, zone - 0.12f); zEnd = Mathf.Min(zEnd, zone + 0.3f); }
            for (float zr = zStart; zr <= zEnd; zr += 0.02f)
            {
                // bu konumda yuzeyin genisligi: orta cizgi yuksekliginin 8 cm altina kadar olan kisim
                float zProbe = zr + 0.12f;
                float midTop = g.Top(0f, zProbe);
                if (float.IsNegativeInfinity(midTop)) continue;
                // kanat genisligi: bu konumdan 50 cm one kadar govdenin en genis ust yuzeyi (kuyruk daralsa da kanat dar kalmasin)
                float span = 0f;
                for (float zp = zr + 0.04f; zp <= zr + 0.5f; zp += 0.06f)
                {
                    float mt = g.Top(0f, zp);
                    if (float.IsNegativeInfinity(mt)) continue;
                    float sp = 0f;
                    for (float x = 0f; x < g.width * 0.5f; x += g.hcell)
                    {
                        float tl = g.Top(x, zp), tr = g.Top(-x, zp);
                        if (tl < mt - 0.25f || tr < mt - 0.25f) break;
                        sp = x;
                    }
                    if (sp > span) span = sp;
                }
                float width = Mathf.Clamp(Mathf.Min(span * 2f * (lip ? 0.9f : 0.94f), g.width * (lip ? 0.8f : 0.86f)), 0.8f, 2.1f);
                float sc = width / Mathf.Max(0.1f, pb.size.x);
                float zc = zr - pb.min.z * sc;            // spoylerin en arka noktasi zr'de
                // govdeye girmeyen en alcak taban
                float baseY = float.NegativeInfinity;
                for (int i = 0; i < sv.Length; i++)
                {
                    Vector3 v = sv[i];
                    float x = v.x * sc, z = zc + v.z * sc, h = (v.y - pb.min.y) * sc;
                    float t = g.Top(x, z);
                    if (!float.IsNegativeInfinity(t) && t - h > baseY) baseY = t - h;
                }
                if (float.IsNegativeInfinity(baseY)) continue;
                // ayaklarin yuzeyden boslugu
                float gs = 0f, gm = 0f, ts = 0f; int gn = 0, air = 0;
                for (int i = 0; i < sv.Length; i++)
                {
                    Vector3 v = sv[i];
                    if (v.y > footH) continue;
                    float x = v.x * sc, z = zc + v.z * sc, h = (v.y - pb.min.y) * sc;
                    float t = g.Top(x, z);
                    if (float.IsNegativeInfinity(t)) { air++; continue; }
                    float gap = baseY + h - t;
                    gs += gap; ts += t; gn++; if (gap > gm) gm = gap;
                }
                if (gn == 0) continue;
                // tampon / basamak gibi alcak yerlere takma: ayaklar govde yuksekliginin %55'inden yukarida olmali
                if (ts / gn < g.minY + (g.maxY - g.minY) * 0.55f) continue;
                float ga = gs / gn;
                float airF = air / (float)(gn + air);
                float score = ga * 5f + gm * 2f + airF * 3f + (zr - zStart) * 1.5f;
                Fit cand = new Fit { ok = true, sc = sc, baseY = baseY, zc = zc, zr = zr, gapAvg = ga, gapMax = gm, width = width, note = "hava=" + airF.ToString("0.00") };
                if (score < bestScore) { bestScore = score; best = cand; }
                // ayaklar havada kalmasin: en buyuk bosluk 5 cm'den azsa oncelik bunlarda
                if (gm <= 0.14f && airF < 0.05f && score < bestScoreOk) { bestScoreOk = score; bestOk = cand; }
            }
            return bestOk.ok ? bestOk : best;
        }

        public static Geo Measure(Vehicle v)
        {
            Geo g;
            if (geoCache.TryGetValue(v.VisualModel, out g)) return g;
            g = new Geo();
            Bounds b = v.body;
            g.minZ = b.min.z; g.maxZ = b.max.z; g.minY = b.min.y; g.maxY = b.max.y; g.width = b.size.x; g.length = b.size.z;
            g.trunkZ = b.min.z + b.size.z * 0.07f; g.trunkY = b.min.y + b.size.y * 0.72f;
            g.plateZ = b.min.z - 0.01f; g.plateY = Mathf.Clamp(b.min.y + b.size.y * 0.35f, 0.35f, 0.85f);
            g.sideX = b.max.x; g.sideY = b.min.y + b.size.y * 0.42f;
            Transform bt = v.transform.Find("body");
            MeshFilter mf = bt != null ? bt.GetComponent<MeshFilter>() : null;
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
            {
                Vector3[] vs = mf.sharedMesh.vertices;
                Vector3 off = bt.localPosition;
                float L = g.length, W = g.width;
                float tY = float.MinValue, sX = 0f;
                List<float> rearY = new List<float>();
                float zA = g.minZ + L * 0.03f, zB = g.minZ + L * 0.12f;
                float midZ = (g.minZ + g.maxZ) * 0.5f, H = g.maxY - g.minY;
                for (int i = 0; i < vs.Length; i++)
                {
                    Vector3 p = vs[i] + off;
                    float ax = Mathf.Abs(p.x);
                    if (p.z > zA && p.z < zB && ax < W * 0.35f && p.y > tY) tY = p.y;
                    if (p.z < g.minZ + L * 0.05f && ax < W * 0.3f) rearY.Add(p.y);
                    if (Mathf.Abs(p.z - midZ) < L * 0.12f && p.y > g.minY + H * 0.32f && p.y < g.minY + H * 0.5f && ax > sX) sX = ax;
                }
                if (tY > float.MinValue) g.trunkY = tY;
                if (rearY.Count > 10)
                {
                    rearY.Sort();
                    g.plateY = Mathf.Clamp(rearY[rearY.Count * 45 / 100], 0.32f, 0.95f);
                    float pz = float.MaxValue;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        Vector3 p = vs[i] + off;
                        if (Mathf.Abs(p.y - g.plateY) < 0.1f && Mathf.Abs(p.x) < W * 0.2f && p.z < pz) pz = p.z;
                    }
                    if (pz < float.MaxValue) g.plateZ = pz - 0.012f;
                }
                if (sX > 0.3f) g.sideX = sX;
                // arka bolgenin ust yuzey noktalari (spoyler oturtmak icin)
                List<Vector3> rl = new List<Vector3>();
                float rz = g.minZ + L * 0.32f;
                for (int i = 0; i < vs.Length; i++)
                {
                    Vector3 p = vs[i] + off;
                    if (p.z < rz && p.y > g.minY + H * 0.35f) rl.Add(p);
                }
                if (rl.Count > 40000) { List<Vector3> d2 = new List<Vector3>(); int st = rl.Count / 40000 + 1; for (int i = 0; i < rl.Count; i += st) d2.Add(rl[i]); rl = d2; }
                g.rear = rl.ToArray();
                // arka ust yuzeyin arka kenari: ust bolgede (bagaj seviyesine yakin) en arkadaki nokta
                float dz = float.MaxValue, dw = 0f;
                for (int i = 0; i < g.rear.Length; i++)
                {
                    Vector3 p = g.rear[i];
                    if (p.y > g.trunkY - 0.07f && Mathf.Abs(p.x) < W * 0.3f && p.z < dz) dz = p.z;
                }
                if (dz < float.MaxValue) g.deckZ = dz;
                for (int i = 0; i < g.rear.Length; i++)
                {
                    Vector3 p = g.rear[i];
                    if (p.y > g.trunkY - 0.2f && p.z < g.deckZ + L * 0.12f && Mathf.Abs(p.x) > dw) dw = Mathf.Abs(p.x);
                }
                if (dw > 0.4f) g.deckW = dw * 2f;
            }
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable) HeightMap(g, mf.sharedMesh, bt.localPosition, WingSet(v.VisualModel));
            if (g.deckZ == 0f) g.deckZ = g.minZ + g.length * 0.04f;
            if (g.deckW <= 0f) g.deckW = g.width * 0.85f;
            geoCache[v.VisualModel] = g;
            return g;
        }
    }

    /// <summary>Arabaya takili modifiye durumu: taban malzemeleri saklar, secilen parcalari uygular/geri alir.</summary>
    public class ModRig : MonoBehaviour
    {
        Vehicle v;
        CarMeta meta;
        CarDef baseDef;
        Vector3[] baseWheelPos;
        MeshRenderer[] rends;
        Material[][] baseMats;
        Mesh[] baseWheelMesh = new Mesh[4];
        Material[][] baseWheelMats = new Material[4][];
        readonly Dictionary<Material, Material> inst = new Dictionary<Material, Material>();
        Material lodBase, lodInst;
        GameObject spoiler, neon, plateGo, numL, numR, kitGo;
        int kitKey = -999;
        Transform[] hubs;
        GameObject[] calipers;
        Material caliperMat;
        ModData cur;
        int spoilerKey = -1;
        string plateText = "";
        int numShown;
        bool backfire;
        float prevThrottle, popT, popCd;
        Transform flameL, flameR;
        AudioSource popSrc;
        static AudioClip popClip;

        public void Init(Vehicle veh)
        {
            v = veh;
            meta = GetComponent<CarMeta>();
            baseDef = v.def;
            baseWheelPos = (Vector3[])v.wheelPos.Clone();
            List<MeshRenderer> l = new List<MeshRenderer>();
            foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.gameObject.name == "lod1" || mr.gameObject.name == "lod1w" || mr.gameObject.name == "lod2") continue;
                l.Add(mr);
            }
            rends = l.ToArray();
            baseMats = new Material[rends.Length][];
            for (int i = 0; i < rends.Length; i++) baseMats[i] = rends[i].sharedMaterials;
            for (int i = 0; i < 4; i++)
            {
                Transform w = v.wheels[i];
                if (w == null) continue;
                MeshFilter mf = w.GetComponent<MeshFilter>();
                MeshRenderer mr = w.GetComponent<MeshRenderer>();
                if (mf != null) baseWheelMesh[i] = mf.sharedMesh;
                if (mr != null) baseWheelMats[i] = mr.sharedMaterials;
            }
            Transform lod = transform.Find("lod1");
            if (lod != null) { MeshRenderer lr = lod.GetComponent<MeshRenderer>(); if (lr != null) lodBase = lr.sharedMaterial; }
        }

        Material Inst(Material b)
        {
            Material m;
            if (!inst.TryGetValue(b, out m)) { m = new Material(b); m.name = b.name + "_mod"; inst[b] = m; }
            return m;
        }

        static bool In(string[] names, string n)
        {
            if (names == null || string.IsNullOrEmpty(n)) return false;
            foreach (string s in names) if (s == n) return true;
            return false;
        }

        // taban malzemeye bakarak her renderer'da yerine konacak malzemeyi sec
        void RebuildMaterials(ModData m)
        {
            string paint = meta != null ? meta.paint : "";
            for (int i = 0; i < rends.Length; i++)
            {
                MeshRenderer r = rends[i];
                if (r == null) continue;
                int wi = WheelIndex(r.transform);
                if (wi >= 0 && m.rim > 0) continue;    // degistirilmis jant: kendi malzemesi (asagida)
                Material[] src = baseMats[i];
                Material[] dst = new Material[src.Length];
                for (int k = 0; k < src.Length; k++)
                {
                    Material b = src[k];
                    dst[k] = b;
                    if (b == null) continue;
                    if (b.name == paint && (m.paint >= 0 || m.finish > 0)) dst[k] = PaintMat(b, m);
                    else if (meta != null && In(meta.rims, b.name) && m.rimColor >= 0) dst[k] = RimMat(b, m.rimColor);
                    else if (meta != null && In(meta.glass, b.name) && m.tint > 0) dst[k] = TintMat(b, m.tint);
                    else if (meta != null && In(meta.heads, b.name) && m.head > 0) dst[k] = HeadMat(b, m.head);
                }
                r.sharedMaterials = dst;
            }
        }

        int WheelIndex(Transform t)
        {
            for (int i = 0; i < 4; i++) if (v.wheels[i] != null && v.wheels[i] == t) return i;
            return -1;
        }

        Material PaintMat(Material b, ModData m)
        {
            Material p = Inst(b);
            Color c = m.paint >= 0 ? CarMods.Colors[m.paint] : b.color;
            p.color = new Color(c.r, c.g, c.b, 1f);
            p.mainTexture = (m.paint >= 0 && (meta == null || !meta.paintTexKeep)) ? null : b.mainTexture;
            if (m.paint >= 0 && meta != null && meta.paintTexKeep && meta.paintGray != null) p.mainTexture = meta.paintGray;
            float met, sm;
            switch (m.finish)
            {
                case 1: met = 0.62f; sm = 0.84f; break;
                case 2: met = 0.05f; sm = 0.2f; break;
                case 3: met = 0.38f; sm = 0.93f; break;
                case 4: met = 1f; sm = 0.96f; break;
                default: met = 0.18f; sm = 0.9f; break;
            }
            if (m.paint < 0 && m.finish == 0) { met = b.GetFloat("_Metallic"); sm = b.GetFloat("_Glossiness"); }
            p.SetFloat("_Metallic", met);
            p.SetFloat("_Glossiness", sm);
            return p;
        }

        Material RimMat(Material b, int ci)
        {
            Material p = Inst(b);
            p.color = CarMods.Colors[ci];
            p.SetFloat("_Metallic", 0.55f);
            p.SetFloat("_Glossiness", 0.78f);
            return p;
        }

        Material TintMat(Material b, int t)
        {
            Material p = Inst(b);
            Color c = b.color;
            float k = 1f - 0.27f * t;
            p.color = new Color(c.r * k, c.g * k, c.b * k, Mathf.Lerp(c.a, 0.94f, t / 3f));
            return p;
        }

        Material HeadMat(Material b, int h)
        {
            Material p = Inst(b);
            Color hc = CarMods.HeadColors[h];
            Color be = b.IsKeywordEnabled("_EMISSION") ? b.GetColor("_EmissionColor") : Color.white;
            float inten = Mathf.Max(1.2f, Mathf.Max(be.r, Mathf.Max(be.g, be.b)));
            p.EnableKeyword("_EMISSION");
            p.SetColor("_EmissionColor", hc * inten);
            p.color = Color.Lerp(b.color, hc, 0.5f);
            return p;
        }

        public void Apply(ModData m)
        {
            if (v == null) return;
            if (v.def != null && SuperAv.Is(v.def.model)) SuperAv.Force(v.def.model, m);   // gizli arabalar: kaplama sabit
            m.plate = CarMods.CleanPlate(m.plate);
            RebuildMaterials(m);
            Rims(m);
            Lod(m);
            Calipers(m);
            Spoiler(m);
            BodyKit(m);
            Neon(m);
            Plate(m);
            Number(m);
            // yukseklik
            for (int i = 0; i < 4 && i < baseWheelPos.Length; i++) v.wheelPos[i] = baseWheelPos[i] + Vector3.up * (-m.height * 0.025f);
            v.camber = CarMods.CamberDeg[Mathf.Clamp(m.camber, 0, CarMods.CamberDeg.Length - 1)];
            v.smokeTint = m.smoke > 0 ? CarMods.Colors[m.smoke - 1] : Color.clear;
            v.enginePitchMul = m.exhaust == 0 ? 1f : (m.exhaust == 1 ? 0.92f : 0.86f);
            v.engineVolMul = m.exhaust == 0 ? 1f : (m.exhaust == 1 ? 1.35f : 1.6f);
            backfire = m.exhaust == 2;
            v.def = CarMods.Perf(baseDef, m);
            v.nitroEff = 1f + 0.3f * m.nitro;
            v.tireType = Mathf.Clamp(m.tire, 0, CarMods.TireNames.Length - 1);
            v.hornMode = Mathf.Clamp(m.horn, 0, CarMods.HornNames.Length - 1);
            v.gearCount = CarMods.GearCount[Mathf.Clamp(m.gear, 0, CarMods.GearCount.Length - 1)];
            DecalsApply(m);
            cur = m.Clone();
            v.dirtShown = -1f; Mekanlar.ApplyDirt(v);   // yeni boyanin ustune kiri yeniden hesapla
        }

        string decalKey;
        public void DecalsApply(ModData m)
        {
            string k = v.VisualModel + "|" + (m.decals ?? "");
            if (k == decalKey) return;
            decalKey = k;
            try { Decals.Build(v, m.decals); } catch (System.Exception e) { Debug.LogWarning("cikartma: " + e.Message); }
        }

        void Rims(ModData m)
        {
            Transform dl = null, dr = null;
            CarMeta dmeta = null;
            if (m.rim > 0 && m.rim <= CarMods.RimDonors.Length)
            {
                GameObject pf = CarLib.Prefab(CarMods.RimDonors[m.rim - 1]);
                if (pf != null)
                {
                    dl = pf.transform.Find("wheel-front-left");
                    dr = pf.transform.Find("wheel-front-right");
                    dmeta = pf.GetComponent<CarMeta>();
                }
            }
            for (int i = 0; i < 4; i++)
            {
                Transform w = v.wheels[i];
                if (w == null) continue;
                MeshRenderer mr = w.GetComponent<MeshRenderer>();
                Transform old = w.Find("jant_mod");
                Transform src = (i % 2 == 0) ? dl : dr;
                if (src == null) src = dl != null ? dl : dr;
                MeshFilter smf = src != null ? src.GetComponent<MeshFilter>() : null;
                MeshRenderer smr = src != null ? src.GetComponent<MeshRenderer>() : null;
                if (m.rim > 0 && smf != null && smr != null && smf.sharedMesh != null && baseWheelMesh[i] != null)
                {
                    // takilan jant: kendi tekerimizin capina, genisligine ve merkezine gore ayri bir nesnede
                    GameObject j = old != null ? old.gameObject : new GameObject("jant_mod");
                    if (old == null)
                    {
                        j.transform.SetParent(w, false);
                        j.AddComponent<MeshFilter>();
                        MeshRenderer nr = j.AddComponent<MeshRenderer>();
                        nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        nr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
                        AddToLod0(nr);
                    }
                    j.GetComponent<MeshFilter>().sharedMesh = smf.sharedMesh;
                    Material[] ms = smr.sharedMaterials;
                    Material[] dst = new Material[ms.Length];
                    for (int k = 0; k < ms.Length; k++)
                    {
                        dst[k] = ms[k];
                        if (ms[k] != null && m.rimColor >= 0 && dmeta != null && In(dmeta.rims, ms[k].name)) dst[k] = RimMat(ms[k], m.rimColor);
                    }
                    j.GetComponent<MeshRenderer>().sharedMaterials = dst;
                    Bounds ob = baseWheelMesh[i].bounds, db = smf.sharedMesh.bounds;
                    float k2 = Mathf.Max(ob.extents.y, ob.extents.z) / Mathf.Max(0.05f, Mathf.Max(db.extents.y, db.extents.z));
                    float kx = Mathf.Clamp(ob.extents.x / Mathf.Max(0.02f, db.extents.x), 0.6f, 1.7f);
                    Vector3 sc = new Vector3(kx, k2, k2);
                    j.transform.localScale = sc;
                    j.transform.localRotation = Quaternion.identity;
                    j.transform.localPosition = ob.center - Vector3.Scale(db.center, sc);
                    if (mr != null) mr.enabled = false;
                }
                else
                {
                    if (old != null) Destroy(old.gameObject);
                    if (mr != null) mr.enabled = true;
                }
                w.localScale = Vector3.one;
                MeshFilter mf = w.GetComponent<MeshFilter>();
                if (mf != null && baseWheelMesh[i] != null) mf.sharedMesh = baseWheelMesh[i];
            }
        }

        void AddToLod0(Renderer r)
        {
            LODGroup lg = GetComponent<LODGroup>();
            if (lg == null) return;
            LOD[] lods = lg.GetLODs();
            if (lods.Length == 0) return;
            List<Renderer> l = new List<Renderer>(lods[0].renderers);
            if (!l.Contains(r)) l.Add(r);
            lods[0].renderers = l.ToArray();
            lg.SetLODs(lods);
        }

        void Lod(ModData m)
        {
            if (lodBase == null || meta == null || meta.paintIndex < 0 || meta.lodPal == null || meta.paintIndex >= meta.lodPal.Length) return;
            Transform lod = transform.Find("lod1");
            if (lod == null) return;
            List<MeshRenderer> lr = new List<MeshRenderer>();
            lr.Add(lod.GetComponent<MeshRenderer>());
            Transform lod2 = transform.Find("lod2"); if (lod2 != null) lr.Add(lod2.GetComponent<MeshRenderer>());
            foreach (Transform w in v.wheels) if (w != null) { Transform lw = w.Find("lod1w"); if (lw != null) lr.Add(lw.GetComponent<MeshRenderer>()); }
            if (m.paint < 0)
            {
                foreach (MeshRenderer r in lr) if (r != null) r.sharedMaterial = lodBase;
                return;
            }
            if (lodInst == null) { lodInst = new Material(lodBase); lodInst.name = lodBase.name + "_mod"; }
            int side = Mathf.Max(1, meta.lodSide);
            Texture2D t = new Texture2D(side, side, TextureFormat.RGBA32, false, true);
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            Color[] pal = new Color[side * side];
            for (int i = 0; i < pal.Length; i++) pal[i] = i < meta.lodPal.Length ? meta.lodPal[i] : Color.gray;
            pal[meta.paintIndex] = CarMods.Colors[m.paint];
            t.SetPixels(pal); t.Apply(false, false);
            if (lodInst.mainTexture != null && lodInst.mainTexture != lodBase.mainTexture) Destroy(lodInst.mainTexture);
            lodInst.mainTexture = t;
            foreach (MeshRenderer r in lr) if (r != null) r.sharedMaterial = lodInst;
        }

        void Calipers(ModData m)
        {
            if (m.caliper < 0)
            {
                if (hubs != null) foreach (Transform h in hubs) if (h != null) h.gameObject.SetActive(false);
                return;
            }
            if (caliperMat == null) caliperMat = new Material(Mats.Color(Color.red, 0.3f, 0.7f));
            caliperMat.color = CarMods.Colors[m.caliper];
            if (hubs == null)
            {
                hubs = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    if (v.wheels[i] == null) continue;
                    GameObject h = new GameObject("kaliper_" + i);
                    h.transform.SetParent(transform, false);
                    hubs[i] = h.transform;
                    float hw = baseWheelMesh[i] != null ? baseWheelMesh[i].bounds.extents.x : 0.11f;
                    float r = v.radius[i];
                    float side = v.wheelPos[i].x < 0f ? 1f : -1f;    // ice dogru
                    GameObject c = Prims.Part(PrimitiveType.Cube, h.transform, new Vector3(side * hw * 0.25f, r * 0.33f, -r * 0.2f), new Vector3(0.05f, r * 0.42f, r * 0.5f), caliperMat);
                    c.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                    c.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            foreach (Transform h in hubs) if (h != null) h.gameObject.SetActive(true);
        }

        Transform Body()
        {
            Transform b = transform.Find("body");
            return b != null ? b : transform;
        }

        GameObject Under(string name)
        {
            GameObject g = new GameObject(name);
            Transform b = Body();
            g.transform.SetParent(b, false);
            // arac yerel koordinatlari -> govde yerel (govde hareketiyle birlikte oynasin)
            g.transform.localPosition = -b.localPosition;
            g.transform.localRotation = Quaternion.identity;
            return g;
        }

        Mesh bodyOrig;

        /// <summary>Spoyler takiliyken fabrika kanadini gizle (govde mesh'i kanatsiz kopyayla degisir).</summary>
        void StockWing(bool hide)
        {
            Transform bt = transform.Find("body");
            MeshFilter mf = bt != null ? bt.GetComponent<MeshFilter>() : null;
            if (mf == null) return;
            if (bodyOrig == null) bodyOrig = mf.sharedMesh;
            Mesh target = bodyOrig;
            if (hide)
            {
                Mesh st = CarMods.Stripped(v.VisualModel, bodyOrig, bt.localPosition);
                if (st != null) target = st;
            }
            if (mf.sharedMesh != target) mf.sharedMesh = target;
        }

        void Spoiler(ModData m)
        {
            if (m.spoiler > 0 && (CarMods.NoSpoiler(v.def.model) || v.VisualModel != v.def.model || m.spoiler >= CarMods.SpoilerNames.Length))
            {
                m = JsonUtility.FromJson<ModData>(JsonUtility.ToJson(m));
                // spor araba degilse spoyler yok; ozel kitin kendi kanadi var
                m.spoiler = 0;
            }
            StockWing(m.spoiler > 0);
            int key = m.spoiler * 100 + m.spoilerMat * 10 + (m.paint + 1) * 1000 + m.finish * 100000;
            if (key == spoilerKey && (spoiler != null || m.spoiler == 0)) return;
            spoilerKey = key;
            if (spoiler != null) Destroy(spoiler);
            spoiler = null;
            if (m.spoiler <= 0) return;
            CarMods.Geo g = CarMods.Measure(v);
            Material mat;
            if (m.spoilerMat == 1) mat = Mats.Color(new Color(0.045f, 0.045f, 0.05f), 0.4f, 0.85f);
            else if (m.spoilerMat == 2) mat = Mats.Color(new Color(0.02f, 0.02f, 0.022f), 0f, 0.25f);
            else mat = CurrentPaint();
            spoiler = Under("spoyler");
            if (ModelSpoiler(m, g, mat)) return;
            Transform p = spoiler.transform;
            float W = g.width, y = g.trunkY, z = g.trunkZ;
            switch (m.spoiler)
            {
                case 1:
                    Piece(p, new Vector3(0, y + 0.02f, g.minZ + g.length * 0.035f), new Vector3(W * 0.74f, 0.035f, 0.17f), -14f, mat);
                    break;
                case 2:
                    Piece(p, new Vector3(0, y + 0.14f, z), new Vector3(W * 0.8f, 0.03f, 0.25f), -5f, mat);
                    for (int s = -1; s <= 1; s += 2) Piece(p, new Vector3(s * W * 0.27f, y + 0.07f, z + 0.02f), new Vector3(0.035f, 0.14f, 0.08f), 0f, mat);
                    break;
                case 3:
                    Piece(p, new Vector3(0, y + 0.3f, z - 0.02f), new Vector3(W * 0.94f, 0.035f, 0.3f), -7f, mat);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Piece(p, new Vector3(s * W * 0.47f, y + 0.28f, z - 0.02f), new Vector3(0.02f, 0.16f, 0.36f), 0f, mat);
                        Piece(p, new Vector3(s * W * 0.28f, y + 0.15f, z + 0.02f), new Vector3(0.04f, 0.3f, 0.1f), 0f, mat);
                    }
                    break;
                default:
                    Piece(p, new Vector3(0, y + 0.42f, z - 0.06f), new Vector3(W * 1.0f, 0.04f, 0.36f), -9f, mat);
                    Piece(p, new Vector3(0, y + 0.48f, z - 0.21f), new Vector3(W * 1.0f, 0.03f, 0.14f), -24f, mat);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Piece(p, new Vector3(s * W * 0.5f, y + 0.42f, z - 0.1f), new Vector3(0.025f, 0.24f, 0.48f), 0f, mat);
                        Piece(p, new Vector3(s * W * 0.2f, y + 0.2f, z + 0.12f), new Vector3(0.04f, 0.4f, 0.09f), 0f, mat);
                        Piece(p, new Vector3(s * W * 0.2f, y + 0.455f, z + 0.03f), new Vector3(0.04f, 0.05f, 0.22f), 0f, mat);
                    }
                    break;
            }
        }

        static readonly Dictionary<string, Vector3> strutCache = new Dictionary<string, Vector3>();
        public static string LastFit = "";

        /// <summary>Sketchfab spoyler modeli: arabanin arka ust yuzeyine (genislik, arka kenar, ayak noktalarindaki yukseklik) gore oturtulur.</summary>
        bool ModelSpoiler(ModData m, CarMods.Geo g, Material mat)
        {
            if (m.spoiler <= 0 || m.spoiler >= CarMods.SpoilerKeys.Length) return false;
            string key = CarMods.SpoilerKeys[m.spoiler];
            GameObject pf = Resources.Load<GameObject>("Props/" + key);
            MeshFilter pmf = pf != null ? pf.GetComponent<MeshFilter>() : null;
            if (pmf == null || pmf.sharedMesh == null) return false;
            Mesh mesh = pmf.sharedMesh;
            Bounds pb = mesh.bounds;
            // ayak (en alt) noktalari: spoylerin govdeye degdigi yer
            Vector3 strut;
            if (!strutCache.TryGetValue(key, out strut))
            {
                strut = new Vector3(pb.extents.x * 0.6f, pb.min.y, pb.center.z);
                if (mesh.isReadable)
                {
                    Vector3[] vs = mesh.vertices;
                    float sx = 0f, sz = 0f; int n = 0;
                    for (int i = 0; i < vs.Length; i++)
                        if (vs[i].y < pb.min.y + pb.size.y * 0.06f) { sx += Mathf.Abs(vs[i].x); sz += vs[i].z; n++; }
                    if (n > 0) strut = new Vector3(sx / n, pb.min.y, sz / n);
                }
                strutCache[key] = strut;
            }
            CarMods.Fit fit = CarMods.FitSpoiler(g, mesh, key, CarMods.Zone(g, v.VisualModel));
            if (!fit.ok) fit = CarMods.FitSpoiler(g, mesh, key, float.NaN);
            float sc, py, pz;
            if (fit.ok)
            {
                sc = fit.sc;
                py = fit.baseY - 0.008f - pb.min.y * sc;     // 8 mm gomulu: ayaklar yuzeye degsin
                pz = fit.zc;
            }
            else
            {
                bool lip = key == "s_lip";
                float width = Mathf.Clamp(g.deckW * (lip ? 0.9f : 0.95f), 0.9f, 2.1f);
                sc = width / Mathf.Max(0.1f, pb.size.x);
                float depth = pb.size.z * sc;
                float zc = g.deckZ + depth * 0.5f + (lip ? -0.02f : 0.04f);
                float sz2 = zc + (strut.z - pb.center.z) * sc;
                float sxw = Mathf.Max(0.12f, strut.x * sc);
                float baseY = lip ? g.SurfY(0f, sz2, 0.18f) : Mathf.Min(g.SurfY(-sxw, sz2, 0.12f), g.SurfY(sxw, sz2, 0.12f));
                py = baseY - 0.012f - pb.min.y * sc;
                pz = zc - pb.center.z * sc;
            }
            LastFit = key + (fit.ok ? " oturtma: gen=" + fit.width.ToString("0.00") + " z=" + fit.zc.ToString("0.00") + " y=" + fit.baseY.ToString("0.00") + " bosluk ort=" + (fit.gapAvg * 100f).ToString("0.0") + "cm max=" + (fit.gapMax * 100f).ToString("0.0") + "cm " + fit.note : " ESKI YONTEM");
            GameObject go = Instantiate(pf, spoiler.transform);
            go.name = key;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * sc;
            go.transform.localPosition = new Vector3(0f, py, pz);
            if (fit.ok)
            {
                MeshFilter gmf = go.GetComponent<MeshFilter>();
                if (gmf != null) gmf.sharedMesh = CarMods.Fitted(g, mesh, key, v.VisualModel, sc, py, pz);
            }
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r != null)
            {
                Material[] ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = mat;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return true;
        }

        // ---------------- BODY KIT (sadece spor arabalar): on lip/splitter, yan marspiyel, arka difuzor ----------------
        void BodyKit(ModData m)
        {
            int k = CarMods.NoSpoiler(v.def.model) || m.kit > 3 ? 0 : Mathf.Clamp(m.kit, 0, 3);
            int key = k * 100000 + (m.paint + 1) * 100 + m.finish;
            if (key == kitKey && (kitGo != null || k == 0)) return;
            kitKey = key;
            if (kitGo != null) Destroy(kitGo);
            kitGo = null;
            if (k == 0) return;
            Material mat = k == 1 ? CurrentPaint() : Mats.Color(new Color(0.045f, 0.045f, 0.05f), 0.4f, 0.85f);
            Mesh mesh = CarMods.KitMesh(v, k);
            if (mesh == null) return;
            kitGo = Under("bodykit");
            kitGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = kitGo.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static void Piece(Transform parent, Vector3 pos, Vector3 scale, float rotX, Material mat)
        {
            GameObject g = Prims.Part(PrimitiveType.Cube, parent, pos, scale, mat);
            g.transform.localRotation = Quaternion.Euler(rotX, 0f, 0f);
        }

        Material CurrentPaint()
        {
            string paint = meta != null ? meta.paint : "";
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null) continue;
                Material[] src = baseMats[i];
                Material[] now = rends[i].sharedMaterials;
                for (int k = 0; k < src.Length && k < now.Length; k++)
                    if (src[k] != null && src[k].name == paint) return now[k];
            }
            return Mats.Color(new Color(0.5f, 0.5f, 0.52f), 0.3f, 0.8f);
        }

        void Neon(ModData m)
        {
            if (m.neon < 0) { if (neon != null) Destroy(neon); neon = null; return; }
            Color c = CarMods.Colors[m.neon];
            if (neon == null)
            {
                neon = new GameObject("neon");
                neon.transform.SetParent(transform, false);
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(neon.transform, false);
                q.transform.localPosition = new Vector3(v.body.center.x, 0.04f, v.body.center.z);
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(v.width * 1.6f, v.length * 1.25f, 1f);
                Material gm = new Material(Shader.Find("Sprites/Default"));
                gm.mainTexture = CarMods.GlowTex();
                gm.renderQueue = 2470;
                MeshRenderer qr = q.GetComponent<MeshRenderer>();
                qr.sharedMaterial = gm;
                qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                qr.receiveShadows = false;
                for (int s = -1; s <= 1; s += 2)
                    Prims.Part(PrimitiveType.Cube, neon.transform, new Vector3(s * v.width * 0.42f, 0.2f, v.body.center.z), new Vector3(0.03f, 0.02f, v.length * 0.6f), Mats.EmitUnique(c, 3f));
            }
            foreach (MeshRenderer r in neon.GetComponentsInChildren<MeshRenderer>())
            {
                Material mm = r.sharedMaterial;
                if (mm.shader.name == "Sprites/Default") mm.color = new Color(c.r, c.g, c.b, 0.85f);
                else { mm.color = c; mm.SetColor("_EmissionColor", c * 3f); }
            }
        }

        void Plate(ModData m)
        {
            if (string.IsNullOrEmpty(m.plate)) { if (plateGo != null) Destroy(plateGo); plateGo = null; plateText = ""; return; }
            if (plateGo != null && plateText == m.plate) return;
            if (plateGo != null) Destroy(plateGo);
            plateText = m.plate;
            CarMods.Geo g = CarMods.Measure(v);
            plateGo = Under("plaka");
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(plateGo.transform, false);
            q.transform.localPosition = new Vector3(0f, g.plateY, g.plateZ);
            q.transform.localRotation = Quaternion.identity;   // Unity quad'i -Z'ye bakar: arkadan gorunur
            q.transform.localScale = new Vector3(0.52f, 0.13f, 1f);
            Material pm = new Material(Mats.Color(Color.white, 0f, 0.45f));
            pm.mainTexture = CarMods.PlateTex(m.plate);
            MeshRenderer r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = pm;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Number(ModData m)
        {
            if (m.number <= 0) { if (numL != null) Destroy(numL); if (numR != null) Destroy(numR); numL = numR = null; numShown = 0; return; }
            if (numL != null && numShown == m.number) return;
            if (numL != null) Destroy(numL);
            if (numR != null) Destroy(numR);
            numShown = m.number;
            CarMods.Geo g = CarMods.Measure(v);
            Material cm = Resources.Load<Material>("Mat/Cutout");
            Material nm = cm != null ? new Material(cm) : new Material(Mats.Color(Color.white));
            nm.mainTexture = CarMods.NumberTex(m.number);
            nm.color = Color.white;
            float zc = (g.minZ + g.maxZ) * 0.5f - g.length * 0.04f;
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject h = Under(s < 0 ? "numara_sol" : "numara_sag");
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(h.transform, false);
                q.transform.localPosition = new Vector3(s * (g.sideX + 0.008f), g.sideY, zc);
                q.transform.localRotation = Quaternion.Euler(0f, s < 0 ? 90f : -90f, 0f);
                q.transform.localScale = Vector3.one * 0.5f;
                MeshRenderer r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = nm;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (s < 0) numL = h; else numR = h;
            }
        }

        void LateUpdate()
        {
            if (v == null) return;
            if (hubs != null)
                for (int i = 0; i < 4; i++)
                {
                    if (hubs[i] == null || v.wheels[i] == null || !hubs[i].gameObject.activeSelf) continue;
                    hubs[i].localPosition = v.wheels[i].localPosition;
                    hubs[i].localRotation = Quaternion.Euler(0f, i < 2 ? v.SteerAngle : 0f, 0f);
                }
            if (!backfire || !v.isPlayer) { if (flameL != null) { flameL.gameObject.SetActive(false); flameR.gameObject.SetActive(false); } return; }
            float dt = Time.deltaTime;
            popCd -= dt;
            float r = Mathf.Clamp01(v.ForwardSpeed / Mathf.Max(1f, v.def.maxSpeed));
            if (prevThrottle > 0.7f && v.throttle < 0.2f && r > 0.25f && popCd <= 0f && v.engineOn) { Pop(); popCd = 0.35f; }
            else if (v.throttle < 0.1f && r > 0.45f && popCd <= 0f && UnityEngine.Random.value < dt * 2.5f && v.engineOn) { Pop(); popCd = 0.25f; }
            prevThrottle = v.throttle;
            popT -= dt;
            if (flameL != null)
            {
                bool on = popT > 0f;
                flameL.gameObject.SetActive(on);
                flameR.gameObject.SetActive(on);
                if (on) { float k = 0.25f + UnityEngine.Random.value * 0.3f; flameL.localScale = new Vector3(0.11f, 0.11f, k); flameR.localScale = flameL.localScale; }
            }
        }

        void Pop()
        {
            if (flameL == null)
            {
                Material fm = Mats.Emit(new Color(1f, 0.45f, 0.1f), 3.5f);
                float z = v.body.min.z - 0.15f;
                flameL = Prims.Part(PrimitiveType.Cube, transform, new Vector3(-0.35f, 0.36f, z), new Vector3(0.11f, 0.11f, 0.3f), fm).transform;
                flameR = Prims.Part(PrimitiveType.Cube, transform, new Vector3(0.35f, 0.36f, z), new Vector3(0.11f, 0.11f, 0.3f), fm).transform;
            }
            popT = Erisim.AllowFlash() ? 0.07f + UnityEngine.Random.value * 0.05f : 0f;   // epilepsi guvenli: alev yok, sadece ses
            if (popClip == null) popClip = MakePop();
            if (popSrc == null)
            {
                popSrc = gameObject.AddComponent<AudioSource>();
                popSrc.spatialBlend = 0f;
                popSrc.playOnAwake = false;
            }
            popSrc.pitch = UnityEngine.Random.Range(0.85f, 1.2f);
            popSrc.PlayOneShot(popClip, 0.55f * Ayarlar.volume);
        }

        static AudioClip MakePop()
        {
            int sr = 22050, n = (int)(sr * 0.11f);
            float[] d = new float[n];
            System.Random rnd = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float noise = (float)rnd.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.35f;
                float env = Mathf.Exp(-t * 38f);
                d[i] = Mathf.Clamp((lp * 0.9f + Mathf.Sin(t * 2f * Mathf.PI * 75f) * 0.6f) * env, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("egzoz_patlama", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        void OnDestroy()
        {
            foreach (Material m in inst.Values) if (m != null) Destroy(m);
            if (lodInst != null) Destroy(lodInst);
        }
    }
}
