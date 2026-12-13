using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Telefon bildirimleri: durum cubugu, bildirim perdesi ve uygulama rozetleri.</summary>
    public static class Bildirim
    {
        public class Item
        {
            public string app, title, text;
            public int page;          // dokununca acilacak telefon sayfasi
            public string key;        // sayfaya ozel (ornek: sohbet kimligi)
            public float time;
        }

        public static readonly List<Item> Items = new List<Item>();
        static readonly Dictionary<string, int> unread = new Dictionary<string, int>();
        public static float lastPush = -10f;
        public static string toast;

        /// <summary>Yeni bildirim. Telefon kapaliyken ekranin ustunde kisa bir afis da gorunur.</summary>
        public static void Push(string app, string title, string text, int page = 0, string key = null)
        {
            Items.Insert(0, new Item { app = app, title = title, text = text, page = page, key = key, time = Time.unscaledTime });
            if (Items.Count > 30) Items.RemoveAt(Items.Count - 1);
            int n;
            unread.TryGetValue(app, out n);
            unread[app] = n + 1;
            lastPush = Time.unscaledTime;
            toast = Loc.T(title) + ": " + Loc.T(text);
            Erisim.Caption(toast);
            if (Sfx.pass != null) Sfx.UI(Sfx.pass, 0.4f);
        }

        public static int Unread(string app)
        {
            int n;
            return unread.TryGetValue(app, out n) ? n : 0;
        }

        public static int TotalUnread()
        {
            int t = 0;
            foreach (KeyValuePair<string, int> kv in unread) t += kv.Value;
            return t;
        }

        /// <summary>Uygulama acilinca rozeti temizler.</summary>
        public static void Read(string app)
        {
            unread.Remove(app);
        }

        public static void Clear()
        {
            Items.Clear();
            unread.Clear();
        }
    }
}
