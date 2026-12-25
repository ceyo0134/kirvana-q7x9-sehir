using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CeyoLauncher
{
    /// <summary>Bir PC surumunun kimligi. Bu metin PC anahtariyla imzalanir, launcher acik anahtarla dogrular.</summary>
    [Serializable]
    public class Bilgi
    {
        public int no;              // derleme numarasi (build-<no>)
        public string surum;        // 3.<no>
        public long boyut, acik;    // ZIP ve acilmis boyut (bayt)
        public string sha256;
        public string tarih;        // gg.aa.yyyy
        public string launcher;     // bu surumle cikan launcher
        public string[] notlar;
        [NonSerialized] public Imzali kaynak;
    }

    [Serializable] public class Imzali { public string bilgi, imza; }
    [Serializable] public class Liste { public Imzali[] surumler, android; }

    public static class Imza
    {
        // PC imzasinin ACIK anahtari. APK anahtariyla ilgisi yok; gizli esi depoda degildir.
        const string N = "thQbFzQX0f5NdWhazzErapowGfvcz2JWidoFsh52ukyijaD99+9YnwMOXLgEX908AW29Vw/0ou3yvfcHsH3WLT1p1dRGuf9mcQd+aVkt1a7bPoiVe7iNTkUSffagvvtpvaaRGrDJstZbiJv3kL8SNroUho39d0bqvX6qoVmXLvXh0SZRUdDkjElNzG0/KKAnk2h5hMJHBLTbgjNisLJEs000vuZzFBxEGqGYu7TQdK0A4458nk/seY9dlV+O0CEDYXElh7wynLo+75ZERCbxtoc5MpggIR1nCHCLNkVMmloGai7qEBSJJw8bJwveC03YMtlvwctodhxsboP41yzlIgFvWUngMmoYR7OLsLoPUDk0gCsKaRg2QqjNc2EYfC+Dj763TfP06WtorDspz02cqYhox1KlFJ6UxE+1v4q3wbjXrOPitdUXhEmfpSvs9xcxI974hLHdlsfblpaOlg4R7ZuzEfaOYUytvdJbkgDvIRwuhWEpu0XXS83z6muDwqLt";
        const string E = "AQAB";

        /// <summary>Imza dogruysa surum bilgisini verir, degilse null.</summary>
        public static Bilgi Ac(Imzali k)
        {
            try
            {
                if (k == null || string.IsNullOrEmpty(k.bilgi) || string.IsNullOrEmpty(k.imza)) return null;
                byte[] b = Convert.FromBase64String(k.bilgi), s = Convert.FromBase64String(k.imza);
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                {
                    rsa.PersistKeyInCsp = false;
                    rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(N), Exponent = Convert.FromBase64String(E) });
                    if (!rsa.VerifyData(b, "SHA256", s)) return null;
                }
                Bilgi x = JsonUtility.FromJson<Bilgi>(Encoding.UTF8.GetString(b));
                if (x == null || !Regex.IsMatch(x.surum ?? "", "^[0-9]{1,4}[.][0-9]{1,8}$") || !Regex.IsMatch(x.sha256 ?? "", "^[0-9a-f]{64}$") || x.boyut <= 0) return null;
                x.kaynak = k;
                return x;
            }
            catch (Exception e) { Debug.LogWarning("imza: " + e.Message); return null; }
        }

        public static string Sha(string yol, Action<long> ilerle)
        {
            using (SHA256 h = SHA256.Create())
            using (FileStream f = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                byte[] buf = new byte[1 << 20];
                int n; long t = 0;
                while ((n = f.Read(buf, 0, buf.Length)) > 0) { h.TransformBlock(buf, 0, n, null, 0); t += n; ilerle(t); }
                h.TransformFinalBlock(buf, 0, 0);
                StringBuilder sb = new StringBuilder();
                foreach (byte x in h.Hash) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
