using System;
using System.Collections.Generic;

namespace Kirvana
{
    /// <summary>
    /// Turkce/Ingilizce. Anahtar Turkce metnin kendisidir; Ingilizce secildiginde once tam eslesme,
    /// yoksa bilinen parcalar degistirilir (sayi iceren dinamik metinler icin). Sonuc onbellekte tutulur.
    /// </summary>
    public static partial class Loc
    {
        static Dictionary<string, string> d;
        static string[] frags;
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        public static string T(string s)
        {
            if (!Ayarlar.en || string.IsNullOrEmpty(s)) return s;
            if (d == null) Build();
            string r;
            if (d.TryGetValue(s, out r)) return r;
            if (cache.TryGetValue(s, out r)) return r;
            r = s;
            for (int i = 0; i < frags.Length; i++)
            {
                string f = frags[i];
                if (r.Length >= f.Length && r.IndexOf(f, StringComparison.Ordinal) >= 0) r = r.Replace(f, d[f]);
            }
            if (cache.Count > 4000) cache.Clear();
            cache[s] = r;
            return r;
        }

        static void Build()
        {
            d = new Dictionary<string, string>(1024);
            Fill(d);
            List<string> fl = new List<string>();
            foreach (string k in d.Keys) if (k.Length >= 4 || (k.Length >= 3 && k[0] == ' ')) fl.Add(k);
            fl.Sort((a, b) => b.Length.CompareTo(a.Length));
            frags = fl.ToArray();
        }

        static partial void Fill(Dictionary<string, string> t);
    }
}
