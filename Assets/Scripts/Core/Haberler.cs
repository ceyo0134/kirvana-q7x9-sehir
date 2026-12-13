using System.Collections.Generic;

namespace Kirvana
{
    /// <summary>Ana menudeki haberler / duyurular paneli.</summary>
    public static class Haberler
    {
        public static readonly List<string> Items = new List<string>
        {
            "Yeni: ZıpHat operatörü! Telefondan arkadaşlarını ara, SMS at.",
            "Yeni: Banka ve ATM. Paranı bankaya yatır, ölünce kaybetme.",
            "Yeni: Erişilebilirlik ve epilepsi güvenli modu Ayarlar'da.",
        };

        public static void Add(string s)
        {
            if (string.IsNullOrEmpty(s) || Items.Contains(s)) return;
            Items.Insert(0, s);
            if (Items.Count > 8) Items.RemoveAt(Items.Count - 1);
        }
    }
}
