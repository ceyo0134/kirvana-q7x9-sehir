using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Basarimlar ve profil karti: sayaclar (km, drift, is, bolum yildizi...), basarim acilinca bildirim + Cenox,
    /// seviye (XP). Sayaclar bulut kaydina da girer.
    /// </summary>
    public static class Basarim
    {
        public class B
        {
            public string id, name, desc, key; public float need; public int reward;
            public B(string id, string name, string desc, string key, float need, int reward) { this.id = id; this.name = name; this.desc = desc; this.key = key; this.need = need; this.reward = reward; }
        }

        public static readonly B[] All =
        {
            new B("km10", "Yola Çıktın", "10 km araba sür", "km", 10, 1000),
            new B("km100", "Yol Kurdu", "100 km araba sür", "km", 100, 5000),
            new B("km500", "Asfalt Efsanesi", "500 km araba sür", "km", 500, 20000),
            new B("drift5k", "Yan Yan", "Tek seferde 5.000 drift puanı", "drift", 5000, 2000),
            new B("drift20k", "Drift Kralı", "Tek seferde 20.000 drift puanı", "drift", 20000, 10000),
            new B("is10", "Çalışkan", "Mesleklerde 10 iş bitir", "is", 10, 3000),
            new B("is50", "Emekçi", "Mesleklerde 50 iş bitir", "is", 50, 15000),
            new B("ada", "Kaşif", "Zıp Adası'na git", "ada", 1, 1500),
            new B("feribot", "Denizci", "Feribota 5 kez bin", "feribot", 5, 2000),
            new B("ehliyet", "Belgeli Sürücü", "Ehliyet sınavını geç", "ehliyet", 1, 0),
            new B("araba5", "Koleksiyoncu", "5 arabaya sahip ol", "araba", 5, 5000),
            new B("araba15", "Galeri Sahibi", "15 arabaya sahip ol", "araba", 15, 25000),
            new B("bolum10", "Bölüm Avcısı", "10 bölüm geç", "bolum", 10, 5000),
            new B("bolum45", "Hepsi Bitti", "45 bölümün hepsini geç", "bolum", 45, 100000),
            new B("yildiz100", "Yıldız Toplayıcı", "Bölümlerde 100 yıldız topla", "yildiz", 100, 30000),
            new B("hava", "Uçan Araba", "3 saniye havada kal", "hava", 3, 3000),
            new B("takla", "Taklacı", "Akrobasi parkında takla at", "takla", 1, 4000),
            new B("av1", "Hazine Avcısı", "Gizli bir süper araba bul", "av", 1, 5000),
            new B("av5", "Efsane Avcı", "5 gizli süper arabanın hepsini bul", "av", 5, 50000),
            new B("zengin", "Zengin", "Bankada 1.000.000 Cenox biriktir", "banka", 1000000, 0),
            new B("seri7", "Sadık Oyuncu", "7 gün üst üste gir", "seri", 7, 10000),
            new B("arkadas", "Sosyal", "3 arkadaş edin", "arkadas", 3, 2000),
            new B("sms", "Mesajlaşmacı", "50 SMS gönder", "sms", 50, 1500),
            new B("yika", "Temiz Sürücü", "Arabanı 10 kez yıkat", "yika", 10, 1500),
            new B("galerici", "Tüccar", "Galerici modunda 10 araba sat", "galeri", 10, 10000),
        };

        static float Get(string key) { return PlayerPrefs.GetFloat("bs_" + key, 0f); }
        public static float Value(string key) { return Get(key); }

        public static void Add(string key, float n) { PlayerPrefs.SetFloat("bs_" + key, Get(key) + n); }
        public static void Max(string key, float n) { if (n > Get(key)) PlayerPrefs.SetFloat("bs_" + key, n); }
        public static void Set(string key, float n) { PlayerPrefs.SetFloat("bs_" + key, n); }
        public static bool Has(string id) { return PlayerPrefs.GetInt("bsa_" + id, 0) == 1; }

        public static int Xp { get { return PlayerPrefs.GetInt("bs_xp", 0); } }
        public static int Level { get { return 1 + Mathf.FloorToInt(Mathf.Sqrt(Xp / 150f)); } }
        public static float LevelProgress { get { float a = (Level - 1) * (Level - 1) * 150f, b = Level * Level * 150f; return Mathf.Clamp01((Xp - a) / (b - a)); } }
        public static void AddXp(int n) { PlayerPrefs.SetInt("bs_xp", Xp + Mathf.Max(0, n)); }
        public static int Unlocked { get { int n = 0; foreach (B b in All) if (Has(b.id)) n++; return n; } }

        static float checkT;

        /// <summary>Game.Update her karede cagirir; 2 sn'de bir kontrol eder.</summary>
        public static void Tick(Game g)
        {
            checkT -= Time.unscaledDeltaTime;
            if (checkT > 0f) return;
            checkT = 2f;
            Set("ehliyet", Atolye.Licensed ? 1 : 0);
            Set("banka", Economy.I != null ? Economy.I.Bank : 0);
            Set("seri", PlayerPrefs.GetInt("gunluk_seri", 0));
            if (Arkadas.I != null && Arkadas.I.ready) Set("arkadas", Arkadas.I.friends.Count);
            int own = 0;
            foreach (CarDef d in CarLib.ForSale()) if (Shops.Owned(d.model)) own++;
            Set("araba", own);
            if (g.inCar && g.car != null)
            {
                Max("hava", g.car.airT);
                if (g.car.def != null) Add("sure_" + g.car.def.model, 2f);
            }
            if (City.OnIsland(g.PlayerPos)) Set("ada", 1);
            foreach (B b in All)
            {
                if (Has(b.id) || Get(b.key) < b.need) continue;
                PlayerPrefs.SetInt("bsa_" + b.id, 1);
                if (b.reward > 0) g.money += b.reward;
                AddXp(100 + b.reward / 100);
                Bildirim.Push("profil", "BAŞARIM: " + Loc.T(b.name), Loc.T(b.desc) + (b.reward > 0 ? "  +" + Util.Money(b.reward) : ""), 22);
                g.Big(Loc.T("BAŞARIM AÇILDI"), new Color(1f, 0.82f, 0.2f), 2f);
                if (Account.I != null) Account.I.MarkDirty();
            }
        }

        /// <summary>En cok surulen araba.</summary>
        public static string Favorite()
        {
            string best = ""; float bt = 0f;
            foreach (CarDef d in CarLib.ForSale()) { float t = Get("sure_" + d.model); if (t > bt) { bt = t; best = d.name; } }
            return best;
        }

        // ---------------------------------------------------------------- bulut
        static readonly string[] Keys = { "km", "drift", "is", "ada", "feribot", "bolum", "yildiz", "hava", "takla", "av", "sms", "yika", "galeri" };

        public static string Export()
        {
            StringBuilder b = new StringBuilder();
            b.Append("xp=").Append(Xp).Append(';');
            foreach (string k in Keys) b.Append(k).Append('=').Append(Get(k).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(';');
            foreach (B a in All) if (Has(a.id)) b.Append('!').Append(a.id).Append(';');
            return b.ToString();
        }

        public static void Import(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            foreach (string part in s.Split(';'))
            {
                if (part.Length == 0) continue;
                if (part[0] == '!') { PlayerPrefs.SetInt("bsa_" + part.Substring(1), 1); continue; }
                int e = part.IndexOf('=');
                if (e <= 0) continue;
                string k = part.Substring(0, e);
                float v; float.TryParse(part.Substring(e + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v);
                if (k == "xp") { if ((int)v > Xp) PlayerPrefs.SetInt("bs_xp", (int)v); }
                else Max(k, v);
            }
        }
    }
}
