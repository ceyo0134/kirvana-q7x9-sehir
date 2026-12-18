using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Notifications;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Telefon mesaji (SMS, arama sinyali, Cenox, fotograf bildirimi). Hem arkadas servisi hem oda agi tasir.</summary>
    [Serializable]
    public class ZMsg
    {
        public string t = "";       // sms, call, acc, rej, end, busy, off, cenox, foto, fotoack
        public string a = "";       // metin / kanal / anahtar
        public string b = "";
        public int n;
        public string from = "";    // gonderenin oyuncu kimligi
        public string name = "";    // gonderenin adi
    }

    /// <summary>Arkadas servisinde gonderilen kap (Newtonsoft ile serilestirilir).</summary>
    [UnityEngine.Scripting.Preserve]
    public class ZFr
    {
        public string j;
        [UnityEngine.Scripting.Preserve] public ZFr() { }
    }

    [UnityEngine.Scripting.Preserve]
    public class ZAct
    {
        public string s;
        [UnityEngine.Scripting.Preserve] public ZAct() { }
    }

    /// <summary>
    /// Arkadas listesi: Unity Friends servisi. Istek gonder / kabul / reddet / sil / engelle,
    /// cevrimici durumu, arkadaslara mesaj. Arkadas olmayan oda arkadaslarina mesaj oda agindan gider.
    /// </summary>
    public class Arkadas : MonoBehaviour
    {
        public static Arkadas I;
        public bool ready, busy;
        public string status = "", myName = "";
        public static event Action<ZMsg> OnMsg;

        public class Kisi
        {
            public string id, name;
            public bool online;
            public string activity = "";
        }

        public readonly List<Kisi> friends = new List<Kisi>();
        public readonly List<Kisi> incoming = new List<Kisi>();
        public readonly List<Kisi> outgoing = new List<Kisi>();
        public readonly List<Kisi> blocked = new List<Kisi>();
        readonly Queue<ZMsg> inbox = new Queue<ZMsg>();
        float retryT, presenceT;
        bool initing;

        void Awake() { I = this; }

        void Update()
        {
            lock (inbox) while (inbox.Count > 0) Deliver(inbox.Dequeue());
            bool signed = Account.I != null && Account.I.signedIn;
            if (!signed) { if (ready) { ready = false; friends.Clear(); incoming.Clear(); outgoing.Clear(); blocked.Clear(); } return; }
            if (!ready && !initing && (retryT -= Time.unscaledDeltaTime) <= 0f) { retryT = 30f; Init(); }
            if (ready && (presenceT -= Time.unscaledDeltaTime) <= 0f) { presenceT = 60f; SetPresence(); }
        }

        static void Deliver(ZMsg m)
        {
            if (m == null || IsBlocked(m.from)) return;
            if (OnMsg != null) OnMsg(m);
        }

        /// <summary>Oda agindan gelen mesaj (Online.HandleZip cagirir).</summary>
        public static void FromRoom(ZMsg m)
        {
            if (I == null) return;
            lock (I.inbox) I.inbox.Enqueue(m);
        }

        async void Init()
        {
            initing = true;
            status = "Arkadaş listesi açılıyor...";
            try
            {
                // arkadas servisinde gorunen isim = hesap adi
                string un = Account.I != null ? Account.I.username : "";
                string pn = AuthenticationService.Instance.PlayerName;
                if (!string.IsNullOrEmpty(un) && (string.IsNullOrEmpty(pn) || !pn.StartsWith(un + "#")))
                {
                    try { pn = await AuthenticationService.Instance.UpdatePlayerNameAsync(un); } catch (Exception e) { Debug.Log("Isim ayarlanamadi: " + e.Message); }
                }
                myName = pn ?? un;
                await FriendsService.Instance.InitializeAsync();
                FriendsService.Instance.RelationshipAdded += e => Refresh();
                FriendsService.Instance.RelationshipDeleted += e => Refresh();
                FriendsService.Instance.PresenceUpdated += e => Refresh();
                FriendsService.Instance.MessageReceived += OnFriendMessage;
                ready = true;
                status = "";
                Refresh();
                SetPresence();
            }
            catch (Exception e)
            {
                status = "Arkadaş servisi şu an açılamadı.";
                Debug.Log("Arkadas servisi: " + e.Message);
            }
            initing = false;
        }

        void OnFriendMessage(IMessageReceivedEvent e)
        {
            try
            {
                ZFr f = e.GetAs<ZFr>();
                if (f == null || string.IsNullOrEmpty(f.j)) return;
                ZMsg m = JsonUtility.FromJson<ZMsg>(f.j);
                if (m == null) return;
                m.from = e.UserId;   // gonderen kimligi servisten gelir (sahte olamaz)
                lock (inbox) inbox.Enqueue(m);
            }
            catch (Exception ex) { Debug.Log("Arkadas mesaji okunamadi: " + ex.Message); }
        }

        static string NameOf(Member m)
        {
            string n = m.Profile != null ? m.Profile.Name : null;
            return string.IsNullOrEmpty(n) ? "?" : n;
        }

        static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return "?";
            int h = full.IndexOf('#');
            return h > 0 ? full.Substring(0, h) : full;
        }

        public void Refresh()
        {
            if (!ready) return;
            try
            {
                friends.Clear(); incoming.Clear(); outgoing.Clear(); blocked.Clear();
                foreach (Relationship r in FriendsService.Instance.Blocks) blocked.Add(new Kisi { id = r.Member.Id, name = ShortName(NameOf(r.Member)) });
                foreach (Relationship r in FriendsService.Instance.Friends)
                {
                    if (IsBlocked(r.Member.Id)) continue;
                    Kisi k = new Kisi { id = r.Member.Id, name = ShortName(NameOf(r.Member)) };
                    if (r.Member.Presence != null)
                    {
                        Availability av = r.Member.Presence.Availability;
                        k.online = av == Availability.Online || av == Availability.Busy || av == Availability.Away;
                        try { ZAct act = r.Member.Presence.GetActivity<ZAct>(); if (act != null) k.activity = act.s ?? ""; } catch { }
                    }
                    friends.Add(k);
                }
                friends.Sort((x, y) => x.online != y.online ? (x.online ? -1 : 1) : string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase));
                foreach (Relationship r in FriendsService.Instance.IncomingFriendRequests) if (!IsBlocked(r.Member.Id)) incoming.Add(new Kisi { id = r.Member.Id, name = ShortName(NameOf(r.Member)) });
                foreach (Relationship r in FriendsService.Instance.OutgoingFriendRequests) outgoing.Add(new Kisi { id = r.Member.Id, name = ShortName(NameOf(r.Member)) });
            }
            catch (Exception e) { Debug.Log("Arkadas listesi: " + e.Message); }
        }

        async void SetPresence()
        {
            if (!ready) return;
            string act = Online.InRoom ? "Online odada" : (Game.I != null && Game.I.state == GameState.Title ? "Ana menüde" : "Şehirde geziyor");
            try { await FriendsService.Instance.SetPresenceAsync(Availability.Online, new ZAct { s = act }); } catch { }
        }

        public static bool IsBlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (PlayerPrefs.GetInt("engel_" + id, 0) == 1) return true;
            if (I == null) return false;
            foreach (Kisi k in I.blocked) if (k.id == id) return true;
            return false;
        }

        public bool IsFriend(string id)
        {
            foreach (Kisi k in friends) if (k.id == id) return true;
            return false;
        }

        public Kisi Find(string id)
        {
            foreach (Kisi k in friends) if (k.id == id) return k;
            return null;
        }

        // ---------------------------------------------------------------- islemler
        async Task Run(Func<Task> f, string ok)
        {
            if (!ready || busy) return;
            busy = true;
            try { await f(); status = ok; }
            catch (Exception e)
            {
                string m = (e.Message ?? "").ToLowerInvariant();
                status = m.Contains("not found") || m.Contains("404") ? "Bu isimde oyuncu bulunamadı. Adı # ile birlikte yaz (örnek: ceyo#1234)." : "İşlem yapılamadı, sonra tekrar dene.";
                Debug.Log("Arkadas islemi: " + e.Message);
            }
            busy = false;
            Refresh();
        }

        public async void AddByName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length < 3) { status = "Oyuncu adını yaz (örnek: ceyo#1234)."; return; }
            await Run(() => FriendsService.Instance.AddFriendByNameAsync(name), "İstek gönderildi.");
        }

        public async void AddById(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            await Run(() => FriendsService.Instance.AddFriendAsync(id), "İstek gönderildi.");
        }

        public async void Accept(string id) { await Run(() => FriendsService.Instance.AddFriendAsync(id), "Artık arkadaşsınız!"); }
        public async void Decline(string id) { await Run(() => FriendsService.Instance.DeleteIncomingFriendRequestAsync(id), "İstek reddedildi."); }
        public async void Remove(string id) { await Run(() => FriendsService.Instance.DeleteFriendAsync(id), "Arkadaşlıktan çıkarıldı."); }

        public async void Block(string id)
        {
            PlayerPrefs.SetInt("engel_" + id, 1); PlayerPrefs.Save();
            if (ready) await Run(() => FriendsService.Instance.AddBlockAsync(id), "Engellendi.");
            else status = "Engellendi.";
        }

        public async void Unblock(string id)
        {
            PlayerPrefs.DeleteKey("engel_" + id); PlayerPrefs.Save();
            if (ready) await Run(() => FriendsService.Instance.DeleteBlockAsync(id), "Engel kaldırıldı.");
            else status = "Engel kaldırıldı.";
        }

        // ---------------------------------------------------------------- mesaj gonderme
        /// <summary>
        /// Kisiye mesaj gonderir: ayni odadaysa oda agindan, degilse (cevrimici arkadassa) arkadas servisinden.
        /// Gonderilemezse false.
        /// </summary>
        public static bool Send(string toId, ZMsg m)
        {
            if (string.IsNullOrEmpty(toId) || m == null) return false;
            m.from = Account.I != null ? Account.I.playerId : "";
            m.name = Account.I != null ? Account.I.username : "";
            if (Online.InRoom && Online.I != null && Online.I.SendZip(toId, JsonUtility.ToJson(m))) return true;
            if (I == null || !I.ready) return false;
            Kisi k = I.Find(toId);
            if (k == null || !k.online) return false;
            I.SendFriend(toId, JsonUtility.ToJson(m));
            return true;
        }

        /// <summary>
        /// Arama kontrol mesajlari (kabul, red, kapat, mesgul): "cevrimici" bilgisi gecikmeli gelebildigi icin ona bakmadan
        /// once oda agindan, olmazsa arkadas servisinden gonderir. Cevrimici sayilmayan biri yuzunden kabul mesaji kaybolmasin.
        /// </summary>
        public static string lastCtl = "";   // teshis: son kontrol mesaji nereye gitti
        public static bool SendCtl(string toId, ZMsg m)
        {
            if (string.IsNullOrEmpty(toId) || m == null) return false;
            m.from = Account.I != null ? Account.I.playerId : "";
            m.name = Account.I != null ? Account.I.username : "";
            string js = JsonUtility.ToJson(m);
            if (Online.InRoom && Online.I != null && Online.I.SendZip(toId, js)) { lastCtl = m.t + ">oda"; return true; }
            if (I == null || !I.ready) { lastCtl = m.t + ">YOK(servis hazir degil)"; return false; }
            I.SendFriend(toId, js);
            lastCtl = m.t + ">arkadas";
            return true;
        }

        async void SendFriend(string id, string json)
        {
            try { await FriendsService.Instance.MessageAsync(id, new ZFr { j = json }); }
            catch (Exception e) { Debug.Log("Arkadas mesaji gonderilemedi: " + e.Message); }
        }

        /// <summary>Mesaj gonderilebilecek kisiler: arkadaslar + odadaki oyuncular.</summary>
        public static List<Kisi> Contacts()
        {
            List<Kisi> l = new List<Kisi>();
            if (I != null) foreach (Kisi k in I.friends) l.Add(k);
            if (Online.InRoom && Online.I != null)
                foreach (RemotePlayer r in Online.I.remotes.Values)
                {
                    if (string.IsNullOrEmpty(r.pid) || IsBlocked(r.pid)) continue;
                    bool have = false;
                    foreach (Kisi k in l) if (k.id == r.pid) { have = true; k.online = true; k.activity = "Odada"; }
                    if (!have) l.Add(new Kisi { id = r.pid, name = r.name, online = true, activity = "Odada" });
                }
            return l;
        }

        public static string NameFor(string id)
        {
            foreach (Kisi k in Contacts()) if (k.id == id) return k.name;
            return null;
        }
    }
}
