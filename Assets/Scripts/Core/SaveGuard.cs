using System.IO;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Disaridan kayit (save) atilmasini onler: her telefon/kurulum ilk acilista 8 haneli bir kod uretir. Kod hem kaydin
    /// icine (PlayerPrefs) hem de oyunun kendi dosyasina (cihaza bagli) yazilir. Kayittaki kod bu telefonunkiyle
    /// tutmazsa kayit baska yerden gelmistir: oyun acilir ama "DEVAM ET"e basinca kabul edilmez, sifirdan baslanir.
    /// Bulut hesabi yuklenince (hesap zaten guvenilir) kayit bu telefonun koduyla muhurlenir.
    /// </summary>
    public static class SaveGuard
    {
        public static string Code = "";
        public static bool Foreign;
        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "ceyo_kod.dat"); } }

        static string DeviceHash()
        {
            string id = SystemInfo.deviceUniqueIdentifier ?? "x";
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in id + "|ceyo-city") { h ^= c; h *= 16777619; }
                return h.ToString("X8");
            }
        }

        static string NewCode()
        {
            System.Random r = new System.Random(System.Environment.TickCount ^ DeviceHash().GetHashCode());
            return r.Next(10000000, 100000000).ToString();
        }

        static bool HasProgress()
        {
            return PlayerPrefs.HasKey("para2") || PlayerPrefs.GetInt("hikaye", 0) > 0 || PlayerPrefs.HasKey("kayit_ts");
        }

        public static void Check()
        {
            if (TourBot.Active) { Foreign = false; return; }
            string fileCode = null, fileDev = null;
            try
            {
                if (File.Exists(FilePath))
                {
                    string[] l = File.ReadAllLines(FilePath);
                    if (l.Length > 0) fileCode = l[0].Trim();
                    if (l.Length > 1) fileDev = l[1].Trim();
                }
            }
            catch { }
            string dev = DeviceHash();
            string saveCode = PlayerPrefs.GetString("save_kod", "");
            bool progress = HasProgress();
            if (string.IsNullOrEmpty(fileCode) || fileCode.Length != 8 || fileDev != dev)
            {
                // bu telefonda henuz kod yok (ilk acilis / guncelleme) ya da dosya baska cihazdan
                Code = NewCode();
                try { File.WriteAllLines(FilePath, new[] { Code, dev }); } catch { }
                // kayitta baska bir kod varsa kayit disaridan gelmis; kodsuz eski kayit (guncelleme oncesi) bu telefonundur
                Foreign = progress && !string.IsNullOrEmpty(saveCode);
            }
            else
            {
                Code = fileCode;
                Foreign = progress && saveCode != Code;
            }
            if (Account.I != null && Account.I.Ready) Foreign = false;   // hesap buluttan zaten yuklendi
            if (!Foreign) Stamp();
        }

        /// <summary>Bu telefonun kodunu dosyadan oku / yoksa olustur (yabanci kayit kontrolu yapmadan).</summary>
        static void EnsureCode()
        {
            if (!string.IsNullOrEmpty(Code)) return;
            string dev = DeviceHash();
            try
            {
                if (File.Exists(FilePath))
                {
                    string[] l = File.ReadAllLines(FilePath);
                    if (l.Length > 1 && l[0].Trim().Length == 8 && l[1].Trim() == dev) { Code = l[0].Trim(); return; }
                }
            }
            catch { }
            Code = NewCode();
            try { File.WriteAllLines(FilePath, new[] { Code, dev }); } catch { }
        }

        public static void Stamp()
        {
            EnsureCode();
            if (string.IsNullOrEmpty(Code)) return;
            PlayerPrefs.SetString("save_kod", Code);
            PlayerPrefs.Save();
            Foreign = false;
        }

        /// <summary>Disaridan gelen kaydi sil (ayarlar kalir), bu telefonun koduyla yeni kayit baslat.</summary>
        public static void Wipe()
        {
            string[] keys = { "para2", "silah", "mermi", "zirh", "hikaye", "kayit_ts", "kayit_surum", "cevrimdisi", "kayit_hesap", "pist_rekor", "son_araba" };
            foreach (string k in keys) PlayerPrefs.DeleteKey(k);
            foreach (CarDef c in CarLib.Heroes) { PlayerPrefs.DeleteKey("own_" + c.model); PlayerPrefs.DeleteKey("mod_" + c.model); }
            foreach (CarDef c in CarLib.Civil) { PlayerPrefs.DeleteKey("own_" + c.model); PlayerPrefs.DeleteKey("mod_" + c.model); }
            for (int i = 0; i < Garages.Names.Length; i++) { PlayerPrefs.DeleteKey("garaj_al_" + i); PlayerPrefs.DeleteKey("garaj_" + i); }
            Stamp();
        }
    }
}
