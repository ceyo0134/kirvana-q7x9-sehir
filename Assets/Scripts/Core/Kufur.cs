using System.Text;

namespace Kirvana
{
    /// <summary>Uygunsuz kelime suzgeci: SMS, sohbet, plaka. Kelimenin harfleri yildizla gizlenir.</summary>
    public static class Kufur
    {
        // kok halleri; ekli halleri de yakalar (kelimenin icinde gecmesine bakilir)
        static readonly string[] Kok =
        {
            "amk", "aq", "amina", "amına", "amcik", "amcık", "orospu", "oruspu", "piç", "pic ", "sik", "sık", "yarrak", "yarak", "göt", "got ",
            "pezevenk", "kahpe", "ibne", "gavat", "siktir", "sikerim", "sokarim", "sokarım", "kaltak", "fahişe", "fahise", "puşt", "pust",
            "fuck", "shit", "bitch", "dick", "pussy", "asshole", "bastard", "cunt", "nigger", "nigga", "whore", "slut",
        };
        // kok gibi gorunen masum kelimeler
        static readonly string[] Masum = { "sıkı", "sikke", "siklet", "sıkıntı", "sıkış", "gotik", "dickens", "amiral", "amin ", "piçt", "götür", "sık ", "sıkç", "sıkl", "sıkm", "sıkt", "aqua" };

        static string Norm(string s)
        {
            StringBuilder b = new StringBuilder(s.Length);
            foreach (char ch in s.ToLowerInvariant())
            {
                char c = ch;
                if (c == '0') c = 'o'; else if (c == '1') c = 'i'; else if (c == '3') c = 'e'; else if (c == '4') c = 'a'; else if (c == '5') c = 's'; else if (c == '@') c = 'a'; else if (c == '$') c = 's';
                b.Append(c);
            }
            return b.ToString();
        }

        public static bool Var(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            string n = " " + Norm(s) + " ";
            foreach (string k in Kok)
            {
                int i = n.IndexOf(k, System.StringComparison.Ordinal);
                while (i >= 0)
                {
                    bool ok = false;
                    foreach (string m in Masum) if (n.IndexOf(m, System.Math.Max(0, i - 2), System.StringComparison.Ordinal) >= 0 && n.IndexOf(m, System.Math.Max(0, i - 2), System.StringComparison.Ordinal) <= i) { ok = true; break; }
                    // kisa kokler (amk, aq, sik, got) sadece kelime basinda sayilir
                    bool start = i == 0 || !char.IsLetter(n[i - 1]);
                    if (!ok && (k.Length > 3 || start)) return true;
                    i = n.IndexOf(k, i + 1, System.StringComparison.Ordinal);
                }
            }
            return false;
        }

        /// <summary>Uygunsuz kelimeleri yildizlar.</summary>
        public static string Temizle(string s)
        {
            if (string.IsNullOrEmpty(s) || !Var(s)) return s;
            string[] w = s.Split(' ');
            for (int i = 0; i < w.Length; i++)
                if (Var(w[i])) w[i] = new string('*', w[i].Length);
            return string.Join(" ", w);
        }
    }
}
