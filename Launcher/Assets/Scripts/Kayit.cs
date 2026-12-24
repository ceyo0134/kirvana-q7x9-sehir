using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace CeyoLauncher
{
    /// <summary>
    /// Eski surum oynanirken guncel kaydin bozulmamasi icin her surumun kaydi ayri tutulur.
    /// Oyunun kaydi iki yerdedir: kayit defteri (HKCU\Software\ceyo0134\Ceyo City) ve LocalLow\ceyo0134\Ceyo City klasoru.
    /// "durum" dosyasi acik kaydin kime ait oldugunu ve yarim kalan gecisi tutar: islem yarida kesilse bile kaldigi yerden surer.
    /// </summary>
    public static class Kayit
    {
        public const string Guncel = "guncel";
        const string Reg = @"HKCU\Software\ceyo0134\Ceyo City", RegDepo = @"HKCU\Software\ceyo0134\Ceyo Launcher Kayitlar";

        [Serializable] class Durum { public string sahip = Guncel; public string hedef = ""; public int asama; }

        static string Kok { get { return Path.GetDirectoryName(Application.persistentDataPath.TrimEnd('/', '\\')); } }
        static string Canli { get { return Path.Combine(Kok, "Ceyo City"); } }
        static string Depo { get { return Path.Combine(Kok, "Ceyo Launcher Kayitlar"); } }
        static string DurumYolu { get { return Path.Combine(Depo, "durum.json"); } }

        /// <summary>Oyun acilmadan once cagrilir. null = tamam, degilse hata metni.</summary>
        public static string Hazirla(string hedef)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer) return null;
            try
            {
                Directory.CreateDirectory(Depo);
                Durum d = null;
                try { if (File.Exists(DurumYolu)) d = JsonUtility.FromJson<Durum>(File.ReadAllText(DurumYolu)); } catch { }
                if (d == null || string.IsNullOrEmpty(d.sahip)) d = new Durum();
                if (d.asama > 0 && d.hedef != hedef) { string h = Gecis(d); if (h != null) return h; }   // once yarim kalani bitir
                if (d.asama == 0 && d.sahip == hedef) return null;
                if (d.asama == 0) { d.hedef = hedef; d.asama = 1; Yaz(d); }
                return Gecis(d);
            }
            catch (Exception e) { return "Kayıt hazırlanamadı: " + e.Message; }
        }

        static string Gecis(Durum d)
        {
            string eskiK = Path.Combine(Depo, d.sahip), yeniK = Path.Combine(Depo, d.hedef);
            string eskiR = RegDepo + "\\" + d.sahip, yeniR = RegDepo + "\\" + d.hedef;
            if (d.asama == 1)   // acik kaydi sahibinin yerine koy
            {
                if (RegVar(Reg)) { RegSil(eskiR); if (!RegKopya(Reg, eskiR)) return "Kayıt yedeklenemedi, oyun açılmadı."; }
                if (Directory.Exists(Canli)) { if (Directory.Exists(eskiK)) Directory.Delete(eskiK, true); Directory.Move(Canli, eskiK); }
                d.asama = 2; Yaz(d);
            }
            if (d.asama == 2)   // surum ilk kez oynaniyorsa eldeki kaydin kopyasiyla baslar
            {
                if (!RegVar(yeniR) && !Directory.Exists(yeniK))
                {
                    if (RegVar(eskiR) && !RegKopya(eskiR, yeniR)) return "Kayıt kopyalanamadı, oyun açılmadı.";
                    if (Directory.Exists(eskiK)) { string t = yeniK + ".tmp"; if (Directory.Exists(t)) Directory.Delete(t, true); Kopya(eskiK, t); Directory.Move(t, yeniK); }
                }
                d.asama = 3; Yaz(d);
            }
            if (d.asama == 3)   // hedefin kaydini ac
            {
                RegSil(Reg);
                if (RegVar(yeniR) && !RegKopya(yeniR, Reg)) return "Kayıt açılamadı, tekrar dene.";
                if (!Directory.Exists(Canli) && Directory.Exists(yeniK)) Directory.Move(yeniK, Canli);
                d.sahip = d.hedef; d.hedef = ""; d.asama = 0; Yaz(d);
            }
            return null;
        }

        static void Yaz(Durum d)
        {
            string t = DurumYolu + ".tmp";
            File.WriteAllText(t, JsonUtility.ToJson(d));
            if (File.Exists(DurumYolu)) File.Replace(t, DurumYolu, null); else File.Move(t, DurumYolu);
        }

        static void Kopya(string a, string b)
        {
            Directory.CreateDirectory(b);
            foreach (string f in Directory.GetFiles(a)) File.Copy(f, Path.Combine(b, Path.GetFileName(f)), true);
            foreach (string k in Directory.GetDirectories(a)) Kopya(k, Path.Combine(b, Path.GetFileName(k)));
        }

        static bool RegVar(string k) { return Calistir("query \"" + k + "\"") == 0; }
        static void RegSil(string k) { if (RegVar(k)) Calistir("delete \"" + k + "\" /f"); }
        static bool RegKopya(string a, string b) { return Calistir("copy \"" + a + "\" \"" + b + "\" /s /f") == 0; }

        static int Calistir(string arg)
        {
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "reg.exe");
            using (Process p = Process.Start(new ProcessStartInfo(exe, arg) { UseShellExecute = false, CreateNoWindow = true }))
            {
                if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } return -1; }
                return p.ExitCode;
            }
        }
    }
}
