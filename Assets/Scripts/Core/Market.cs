using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Online oto pazari ilani: satici odada oldugu surece listede durur.</summary>
    public class Listing
    {
        public int seller, lid, price;
        public string sellerName = "", model = "", mods = "";
        public CarDef Def { get { return CarLib.Find(model); } }
    }

    /// <summary>
    /// Forza tarzi oyuncular arasi araba satisi (online odada). Satici arabasini modifiye ve cikartmalariyla
    /// ilana koyar; alan oyuncu parayi oder, araba (tum modlariyla) ona gecer, saticinin elinden cikar.
    /// Ag: Online.M_MKT (1 ilan, 2 ilan kaldir, 3 satin alma istegi, 4 satis onayi, 5 red).
    /// </summary>
    public static class Market
    {
        public static readonly List<Listing> list = new List<Listing>();
        static int nextLid = 1;
        public static string status = "";

        public static List<Listing> Mine(int myId) { List<Listing> l = new List<Listing>(); foreach (Listing x in list) if (x.seller == myId) l.Add(x); return l; }

        public static Listing Find(int seller, int lid) { foreach (Listing x in list) if (x.seller == seller && x.lid == lid) return x; return null; }

        public static void Upsert(Listing n)
        {
            Listing o = Find(n.seller, n.lid);
            if (o != null) list.Remove(o);
            list.Add(n);
        }

        public static void Remove(int seller, int lid) { Listing o = Find(seller, lid); if (o != null) list.Remove(o); }
        public static void RemoveSeller(int seller) { list.RemoveAll(x => x.seller == seller); }
        public static void Clear() { list.Clear(); status = ""; }

        /// <summary>Kendi arabani ilana koy.</summary>
        public static string Sell(CarDef d, int price)
        {
            Online o = Online.I;
            if (o == null || !Online.InRoom || !o.Connected) return "Pazar sadece online odada çalışır.";
            if (d == null || !Shops.Owned(d.model)) return "Bu araba senin değil.";
            if (d.model == CarLib.Starter.model) return "İlk araban satılamaz.";
            foreach (Listing x in list) if (x.seller == o.MyId && x.model == d.model) return "Bu araba zaten ilanda.";
            price = Mathf.Clamp(price, 1000, 50000000);
            Listing l = new Listing { seller = o.MyId, lid = nextLid++, price = price, sellerName = o.MyNamePublic, model = d.model, mods = PlayerPrefs.GetString("mod_" + d.model, "") };
            Upsert(l);
            o.MarketSend(1, -1, l);
            return null;
        }

        public static void Unlist(Listing l)
        {
            Online o = Online.I;
            if (o == null || l == null) return;
            list.Remove(l);
            o.MarketSend(2, -1, l);
        }

        public static string Buy(Listing l)
        {
            Online o = Online.I;
            Game g = Game.I;
            if (o == null || !Online.InRoom || l == null) return "Pazar sadece online odada çalışır.";
            if (l.seller == o.MyId) return "Kendi ilanını alamazsın.";
            if (Shops.Owned(l.model)) return "Bu modelden zaten bir araban var.";
            if (g.money < l.price) return "Yetersiz para! (" + Util.Money(l.price - g.money) + " eksik)";
            status = "Satıcıya istek gönderildi...";
            o.MarketSend(3, l.seller, l);
            return null;
        }

        // ---------------------------------------------------------------- ag olaylari
        /// <summary>Satici tarafi: biri ilanimi almak istiyor.</summary>
        public static void OnBuyRequest(int buyer, string buyerName, int lid)
        {
            Online o = Online.I;
            Game g = Game.I;
            Listing l = Find(o.MyId, lid);
            if (l == null || !Shops.Owned(l.model)) { o.MarketSend(5, buyer, l ?? new Listing { seller = o.MyId, lid = lid }); return; }
            // satis: araba elimden cikar, para gelir
            list.Remove(l);
            PlayerPrefs.SetInt("own_" + l.model, 0);
            PlayerPrefs.DeleteKey("mod_" + l.model);
            for (int i = 0; i < Garages.Names.Length; i++)
            {
                string s = PlayerPrefs.GetString("garaj_" + i, "");
                if (s.Contains(l.model)) PlayerPrefs.SetString("garaj_" + i, string.Join(",", System.Array.FindAll(s.Split(','), m => m != l.model)));
            }
            PlayerPrefs.Save();
            if (g.inCar && g.car != null && g.car.def != null && g.car.def.model == l.model) g.car.owned = false;
            g.AddMoney(l.price);
            Sfx.UI(Sfx.cash, 0.9f);
            g.Message(buyerName + " " + (l.Def != null ? l.Def.name : l.model) + " arabanı " + Util.Money(l.price) + "'a aldı!", 4f);
            o.AddChat("[PAZAR] " + buyerName + ", " + o.MyNamePublic + "'in " + (l.Def != null ? l.Def.name : l.model) + " arabasını aldı.");
            o.MarketSend(2, -1, l);
            o.MarketSend(4, buyer, l);
        }

        /// <summary>Alici tarafi: satici onayladi, araba benim.</summary>
        public static void OnSold(Listing l)
        {
            Game g = Game.I;
            list.Remove(Find(l.seller, l.lid));
            g.AddMoney(-Mathf.Min(l.price, Mathf.Max(0, g.money)));
            PlayerPrefs.SetInt("own_" + l.model, 1);
            if (!string.IsNullOrEmpty(l.mods)) PlayerPrefs.SetString("mod_" + l.model, l.mods); else PlayerPrefs.DeleteKey("mod_" + l.model);
            PlayerPrefs.Save();
            Sfx.UI(Sfx.cash, 0.9f);
            status = "Satın aldın! Çekiciden ya da galeriden çağırabilirsin.";
            g.Big((l.Def != null ? l.Def.name : l.model).ToUpper() + " SENİN", new Color(1f, 0.45f, 0.7f), 2.5f);
            if (Account.I != null) Account.I.SaveNow();
        }

        public static void OnRejected() { status = "Satış olmadı: ilan kalkmış ya da araba satılmış."; }
    }
}
