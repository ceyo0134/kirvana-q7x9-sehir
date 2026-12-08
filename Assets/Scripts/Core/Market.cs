using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oto pazari ilani: arabanin durdugu park yeri, fiyat, aciklama.</summary>
    public class Listing
    {
        public int seller, lid, price, stall = -1;
        public string sellerName = "", model = "", mods = "", desc = "";
        public CarDef Def { get { return CarLib.Find(model); } }
    }

    /// <summary>
    /// Online oto pazari (3B): sehrin dogu cikisinin yanindaki alanda 8 park yeri var. Arabani bos bir yere park et,
    /// fiyat ve aciklama yaz, ilana koy: fiyat herkesin ekraninda arabanin ustunde yazar. Arabada kalabilir ya da
    /// inebilirsin; araba park yerinden cikarsa ilan kalkar. Alan oyuncu parayi oder, araba (modlari ve
    /// cikartmalariyla) o park yerinde onun olur.
    /// Ag: Online.M_MKT (1 ilan, 2 ilan kaldir, 3 satin alma istegi, 4 satis onayi, 5 red).
    /// </summary>
    public static class Market
    {
        public static readonly List<Listing> list = new List<Listing>();
        static int nextLid = 1;
        public static string status = "";
        static float tickT;

        public static Listing Find(int seller, int lid) { foreach (Listing x in list) if (x.seller == seller && x.lid == lid) return x; return null; }
        public static Listing AtStall(int stall) { foreach (Listing x in list) if (x.stall == stall) return x; return null; }

        public static void Upsert(Listing n)
        {
            Listing o = Find(n.seller, n.lid);
            if (o != null) list.Remove(o);
            // ayni park yerinde baska ilan varsa once gelen kalir
            Listing other = n.stall >= 0 ? AtStall(n.stall) : null;
            if (other != null && other.seller != n.seller) return;
            list.Add(n);
        }

        public static void Remove(int seller, int lid) { Listing o = Find(seller, lid); if (o != null) list.Remove(o); }
        public static void RemoveSeller(int seller) { list.RemoveAll(x => x.seller == seller); }
        public static void Clear() { list.Clear(); status = ""; }

        /// <summary>Park yerindeki kendi arabani ilana koy.</summary>
        public static string Sell(Vehicle v, int stall, int price, string desc)
        {
            Online o = Online.I;
            if (o == null || !Online.InRoom || !o.Connected) return "Oto pazarı sadece online odada çalışır.";
            if (Account.I == null || !Account.I.signedIn || !Account.I.synced) return "Pazar için hesabın buluttan yüklenmiş olmalı (internet?).";
            if (v == null || v.def == null || !Shops.Owned(v.def.model)) return "Bu araba senin değil, satamazsın.";
            if (Shops.OwnedCars().Count < 2) return "Tek araban var, satamazsın. Satmak için en az 2 araban olmalı.";
            if (stall < 0 || !City.InStall(stall, v.transform.position, 0f)) return "Arabayı bir park yerinin içine çek.";
            Listing at = AtStall(stall);
            if (at != null && at.seller != o.MyId) return "Bu park yeri dolu.";
            foreach (Listing x in list) if (x.seller == o.MyId && x.model == v.def.model) return "Bu araba zaten ilanda.";
            price = Mathf.Clamp(price, 1000, 50000000);
            desc = (desc ?? "").Trim();
            if (desc.Length > 80) desc = desc.Substring(0, 80);
            Listing l = new Listing { seller = o.MyId, lid = nextLid++, price = price, stall = stall, desc = desc, sellerName = o.MyNamePublic, model = v.def.model, mods = PlayerPrefs.GetString("mod_" + v.def.model, "") };
            list.Add(l);
            o.MarketSend(1, -1, l);
            Sfx.UI(Sfx.cash, 0.6f);
            return null;
        }

        public static void Unlist(Listing l, string why)
        {
            Online o = Online.I;
            if (o == null || l == null) return;
            list.Remove(l);
            o.MarketSend(2, -1, l);
            if (!string.IsNullOrEmpty(why) && Game.I != null) Game.I.Message(why, 2.5f);
        }

        /// <summary>Kendi ilanlarim: araba park yerinden cikarsa / yok olursa ilan kalkar.</summary>
        public static void Tick(float dt)
        {
            Online o = Online.I;
            Game g = Game.I;
            if (o == null || g == null || !Online.InRoom) return;
            tickT -= dt;
            if (tickT > 0f) return;
            tickT = 0.3f;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Listing l = list[i];
                if (l.seller != o.MyId) continue;
                Vehicle v = MyCar(l.model);
                if (v == null || v.exploded) { Unlist(l, "Araban park yerinde değil, ilan kaldırıldı."); continue; }
                if (!City.InStall(l.stall, v.transform.position, 1.0f)) Unlist(l, "Araba park yerinden çıktı, ilan kaldırıldı.");
            }
        }

        /// <summary>Bu modeldeki kendi arabam (icindeysem ya da az once indiysem).</summary>
        public static Vehicle MyCar(string model)
        {
            Game g = Game.I;
            if (g == null) return null;
            if (g.inCar && g.car != null && g.car.def != null && g.car.def.model == model) return g.car;
            if (g.lastCar != null && g.lastCar.def != null && g.lastCar.def.model == model) return g.lastCar;
            return null;
        }

        public static string Buy(Listing l)
        {
            Online o = Online.I;
            Game g = Game.I;
            if (o == null || !Online.InRoom || l == null) return "Oto pazarı sadece online odada çalışır.";
            if (Account.I == null || !Account.I.signedIn || !Account.I.synced) return "Pazar için hesabın buluttan yüklenmiş olmalı (internet?).";
            if (l.seller == o.MyId) return "Kendi ilanını alamazsın.";
            if (Shops.Owned(l.model)) return "Bu modelden zaten bir araban var.";
            if (g.money < l.price) return "Yetersiz para! (" + Util.Money(l.price - g.money) + " eksik)";
            status = "Satıcıya istek gönderildi...";
            o.MarketSend(3, l.seller, l);
            return null;
        }

        // ---------------------------------------------------------------- ag olaylari
        /// <summary>Satici tarafi: biri ilanimi almak istiyor.</summary>
        static bool selling;
        public static async void OnBuyRequest(int buyer, string buyerName, int lid)
        {
            Online o = Online.I;
            Game g = Game.I;
            Listing l = Find(o.MyId, lid);
            if (selling || l == null || !Shops.Owned(l.model) || Shops.OwnedCars().Count < 2 || Account.I == null || !Account.I.synced) { o.MarketSend(5, buyer, l ?? new Listing { seller = o.MyId, lid = lid }); return; }
            selling = true;
            list.Remove(l);
            string oldMods = PlayerPrefs.GetString("mod_" + l.model, "");
            string[] oldGar = new string[Garages.Names.Length];
            for (int i = 0; i < oldGar.Length; i++) oldGar[i] = PlayerPrefs.GetString("garaj_" + i, "");
            PlayerPrefs.SetInt("own_" + l.model, 0);
            PlayerPrefs.DeleteKey("mod_" + l.model);
            for (int i = 0; i < Garages.Names.Length; i++)
            {
                string s = PlayerPrefs.GetString("garaj_" + i, "");
                if (s.Contains(l.model)) PlayerPrefs.SetString("garaj_" + i, string.Join(",", System.Array.FindAll(s.Split(','), m => m != l.model)));
            }
            PlayerPrefs.Save();
            g.AddMoney(l.price);
            // satis once buluta yazilir; yazilamazsa (baska cihaz, eski kayit, internet) satis iptal ve her sey geri alinir
            bool ok = Account.I != null && await Account.I.SaveStrict();
            if (!ok)
            {
                g.AddMoney(-l.price);
                PlayerPrefs.SetInt("own_" + l.model, 1);
                if (oldMods.Length > 0) PlayerPrefs.SetString("mod_" + l.model, oldMods);
                for (int i = 0; i < oldGar.Length; i++) PlayerPrefs.SetString("garaj_" + i, oldGar[i]);
                PlayerPrefs.Save();
                o.MarketSend(2, -1, l);
                o.MarketSend(5, buyer, l);
                g.Message("Satış buluta kaydedilemedi, iptal edildi.", 3f);
                selling = false;
                return;
            }
            selling = false;
            // park yerindeki araba artik alicinin: benim dunyamdan kalkar (icindeysem inerim)
            Vehicle v = MyCar(l.model);
            if (v != null)
            {
                if (g.inCar && g.car == v) g.ExitCar(true);
                if (g.lastCar == v) g.lastCar = null;
                Object.Destroy(v.gameObject);
            }
            Sfx.UI(Sfx.cash, 0.9f);
            string cn = l.Def != null ? l.Def.name : l.model;
            g.Big("SATILDI  +" + Util.Money(l.price), new Color(0.4f, 1f, 0.5f), 2.5f);
            g.Message(buyerName + " " + cn + " arabanı aldı!", 4f);
            o.AddChat("[PAZAR] " + buyerName + ", " + o.MyNamePublic + "'in " + cn + " arabasını " + Util.Money(l.price) + "'a aldı.");
            o.MarketSend(2, -1, l);
            o.MarketSend(4, buyer, l);
        }

        /// <summary>Alici tarafi: satici onayladi, araba benim; ayni park yerinde belirir.</summary>
        public static void OnSold(Listing l)
        {
            Game g = Game.I;
            list.Remove(Find(l.seller, l.lid));
            g.AddMoney(-Mathf.Min(l.price, Mathf.Max(0, g.money)));
            PlayerPrefs.SetInt("own_" + l.model, 1);
            if (!string.IsNullOrEmpty(l.mods)) PlayerPrefs.SetString("mod_" + l.model, l.mods); else PlayerPrefs.DeleteKey("mod_" + l.model);
            PlayerPrefs.Save();
            CarDef d = l.Def;
            if (d != null && l.stall >= 0)
            {
                Vector3 p = City.StallCenter(l.stall) + Vector3.up * 0.45f;
                Vehicle v = CarLib.Spawn(d, p, 0f);
                v.isParked = true;
                CarMods.ApplySaved(v);
                if (Population.I != null) Population.I.Release(v);
                if (Shops.I != null) Shops.I.Track(v);
            }
            Sfx.UI(Sfx.cash, 0.9f);
            status = "Satın aldın! Araban park yerinde seni bekliyor.";
            g.Big((d != null ? d.name : l.model).ToUpper() + " SENİN", new Color(1f, 0.45f, 0.7f), 2.5f);
            if (Account.I != null) Account.I.SaveNow();
        }

        public static void OnRejected() { status = "Satış olmadı: ilan kalkmış ya da araba satılmış."; }
    }
}
