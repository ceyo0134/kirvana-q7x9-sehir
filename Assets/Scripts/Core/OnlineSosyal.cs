using System;
using System.Collections.Generic;
using System.Text;
using Unity.Services.CloudSave;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Online sosyal: konvoy modu, araba guzellik yarismasi, online yaris bahsi, online araba muzayedesi, garaj ziyareti.
    /// Mesajlar oda agindan (ZMsg) gider.
    /// </summary>
    public class OnlineSosyal : MonoBehaviour
    {
        public static OnlineSosyal I;

        void Awake() { I = this; Arkadas.OnMsg += OnMsg; }
        void OnDestroy() { Arkadas.OnMsg -= OnMsg; }

        static void ToAll(ZMsg m)
        {
            if (!Online.InRoom || Online.I == null) return;
            foreach (RemotePlayer r in Online.I.remotes.Values)
                if (!string.IsNullOrEmpty(r.pid)) Arkadas.Send(r.pid, new ZMsg { t = m.t, a = m.a, b = m.b, n = m.n });
        }

        static string MyPid { get { return Account.I != null ? Account.I.playerId : ""; } }
        static string MyName { get { return Account.I != null ? Account.I.username : "?"; } }

        // ---------------------------------------------------------------- konvoy
        public string convoyLeader = "", convoyLeaderName = "", inviteFrom = "", inviteName = "";
        public readonly List<string> convoyMembers = new List<string>();
        float convoyT, inviteT;

        public void StartConvoy()
        {
            convoyLeader = MyPid; convoyLeaderName = MyName; convoyMembers.Clear();
            ToAll(new ZMsg { t = "konvoy", a = "davet" });
            Bildirim.Push("online", "Konvoy", Loc.T("Konvoy kuruldu, davet gönderildi."), 0);
        }

        public void LeaveConvoy()
        {
            if (convoyLeader == MyPid) ToAll(new ZMsg { t = "konvoy", a = "bitti" });
            else if (convoyLeader != "") Arkadas.Send(convoyLeader, new ZMsg { t = "konvoy", a = "ayril" });
            convoyLeader = ""; convoyMembers.Clear();
        }

        RemotePlayer Remote(string pid)
        {
            if (Online.I == null) return null;
            foreach (RemotePlayer r in Online.I.remotes.Values) if (r.pid == pid) return r;
            return null;
        }

        void ConvoyTick(Game g)
        {
            if (!Online.InRoom) { convoyLeader = ""; convoyMembers.Clear(); inviteFrom = ""; votingOpen = false; auction = null; pot = 0; return; }
            if (inviteT > 0f) { inviteT -= Time.deltaTime; if (inviteT <= 0f) inviteFrom = ""; }
            if (convoyLeader == "" || convoyLeader == MyPid) { if (convoyLeader == MyPid && convoyMembers.Count > 0) Reward(g, 50 * convoyMembers.Count); return; }
            RemotePlayer lead = Remote(convoyLeader);
            if (lead == null) { convoyLeader = ""; return; }
            float d = Util.FlatDist(g.PlayerPos, lead.drawPos);
            if (d < 90f && lead.speed > 5f && g.inCar) Reward(g, 150);
        }

        void Reward(Game g, int n)
        {
            convoyT += Time.deltaTime;
            if (convoyT < 60f) return;
            convoyT = 0f;
            g.money += n;
            g.Message(Loc.T("Konvoy ödülü") + " +" + Util.Money(n), 2f);
        }

        // ---------------------------------------------------------------- guzellik yarismasi
        public bool votingOpen; public float voteT; public string contestHost = "";
        readonly Dictionary<string, int> myVotes = new Dictionary<string, int>();
        readonly Dictionary<string, int> tally = new Dictionary<string, int>();
        readonly Dictionary<string, string> tallyNames = new Dictionary<string, string>();
        public string lastResult = "";

        public void StartContest()
        {
            contestHost = MyPid; votingOpen = true; voteT = 75f; myVotes.Clear(); tally.Clear(); tallyNames.Clear();
            ToAll(new ZMsg { t = "guzel", a = "basla", n = 75 });
            Bildirim.Push("online", "Güzellik yarışması", Loc.T("Başladı! Buluşma alanına gel, arabalara oy ver."), 0);
        }

        void ContestTick(Game g)
        {
            if (!votingOpen) return;
            voteT -= Time.deltaTime;
            if (voteT > 0f) return;
            votingOpen = false;
            if (contestHost == MyPid)
            {
                // kendi oylarim da sayilir
                foreach (KeyValuePair<string, int> kv in myVotes) AddVote(kv.Key, kv.Value);
                Invoke("Announce", 4f);
            }
            else if (contestHost != "") foreach (KeyValuePair<string, int> kv in myVotes) Arkadas.Send(contestHost, new ZMsg { t = "oy", a = kv.Key, n = kv.Value });
        }

        void AddVote(string pid, int stars)
        {
            int c; tally.TryGetValue(pid, out c);
            tally[pid] = c + Mathf.Clamp(stars, 1, 5);
            if (!tallyNames.ContainsKey(pid)) { RemotePlayer r = Remote(pid); tallyNames[pid] = pid == MyPid ? MyName : (r != null ? r.name : "?"); }
        }

        void Announce()
        {
            string win = ""; int best = -1;
            StringBuilder b = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in tally)
            {
                b.Append(tallyNames.ContainsKey(kv.Key) ? tallyNames[kv.Key] : "?").Append(": ").Append(kv.Value).Append(" ★   ");
                if (kv.Value > best) { best = kv.Value; win = kv.Key; }
            }
            ZMsg m = new ZMsg { t = "guzel", a = "sonuc", b = win + "|" + (tallyNames.ContainsKey(win) ? tallyNames[win] : "?") + "|" + b };
            ToAll(m);
            OnMsg(new ZMsg { t = m.t, a = m.a, b = m.b, from = MyPid, name = MyName });
        }

        // ---------------------------------------------------------------- yaris bahsi
        public int pot, myBet;

        public string Bet(int n)
        {
            Game g = Game.I;
            if (Race.I == null || !Race.I.online || Race.I.state != 1) return "Bahis sadece online yarışın geri sayımında yapılır.";
            if (myBet > 0) return "Zaten bahis yaptın.";
            if (g.money < n) return "Cebinde o kadar Cenox yok.";
            g.money -= n; myBet = n; pot += n;
            ToAll(new ZMsg { t = "bahis", n = n });
            return Loc.T("Bahis yapıldı:") + " " + Util.Money(n);
        }

        /// <summary>Race.AddResult ilk sonucta cagirir.</summary>
        public void OnRaceWinner(string who)
        {
            Game g = Game.I;
            if (pot > 0 && g != null && who == MyName) { g.money += pot; g.Message(Loc.T("Bahsi kazandın!") + " +" + Util.Money(pot), 3f); if (Account.I != null) Account.I.MarkDirty(); }
            else if (pot > 0) Bildirim.Push("online", "Bahis", who + " " + Loc.T("kazandı ve") + " " + Util.Money(pot) + " " + Loc.T("aldı."), 0);
            pot = 0; myBet = 0;
        }

        // ---------------------------------------------------------------- muzayede
        public class Auction { public string seller, sellerName, model, carName; public int price; public string bidder = "", bidderName = ""; public float t; }
        public Auction auction;

        public string StartAuction(string model, int start)
        {
            Game g = Game.I;
            CarDef d = CarLib.Find(model);
            if (d == null || !Shops.Owned(model)) return "Bu araba senin değil.";
            if (SuperAv.Is(model)) return "Gizli süper arabalar satılamaz.";
            if (g.inCar && g.car != null && g.car.def != null && g.car.def.model == model) return "Şu an bindiğin arabayı satamazsın.";
            if (auction != null) return "Zaten bir müzayede var.";
            auction = new Auction { seller = MyPid, sellerName = MyName, model = model, carName = d.name, price = start, t = 60f };
            ToAll(new ZMsg { t = "muz", a = "basla", b = model, n = start });
            return null;
        }

        public void BidUp(int step)
        {
            Game g = Game.I;
            if (auction == null || auction.seller == MyPid) return;
            int n = auction.price + step;
            if (g.money < n) { g.Message(Loc.T("Cebinde o kadar Cenox yok."), 2f); return; }
            auction.price = n; auction.bidder = MyPid; auction.bidderName = MyName; auction.t = Mathf.Max(auction.t, 15f);
            ToAll(new ZMsg { t = "muz", a = "teklif", n = n });
        }

        void AuctionTick(Game g)
        {
            if (auction == null) return;
            auction.t -= Time.deltaTime;
            if (auction.t > 0f || auction.seller != MyPid) { if (auction.t < -20f) auction = null; return; }
            // satici bitirir
            if (auction.bidder != "" && Shops.Owned(auction.model))
            {
                PlayerPrefs.SetInt("own_" + auction.model, 0);
                g.money += auction.price;
                g.Message(auction.carName + " " + Loc.T("satıldı!") + " +" + Util.Money(auction.price), 3f);
                ToAll(new ZMsg { t = "muz", a = "bitti", b = auction.bidder, n = auction.price });
                if (Account.I != null) Account.I.MarkDirty();
            }
            else ToAll(new ZMsg { t = "muz", a = "iptal" });
            auction = null;
        }

        // ---------------------------------------------------------------- garaj ziyareti (herkese acik vitrin)
        float vitrinT = 20f;
        public string visitName = "", visitStatus = "";
        public readonly List<string> visitCars = new List<string>();

        async void PublishVitrin()
        {
            if (Account.I == null || !Account.I.signedIn) return;
            StringBuilder b = new StringBuilder();
            foreach (CarDef d in Shops.OwnedCars())
            {
                ModData m = CarMods.Load(d.model);
                b.Append(d.name);
                if (m != null && m.paint >= 0) b.Append(" (").Append(CarMods.ColorNames[m.paint]).Append(')');
                if (m != null && !string.IsNullOrEmpty(m.plate)) b.Append(" [").Append(m.plate).Append(']');
                b.Append('\n');
            }
            try
            {
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { "vitrin", b.ToString() } },
                    new Unity.Services.CloudSave.Models.Data.Player.SaveOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicWriteAccessClassOptions()));
            }
            catch (Exception e) { Debug.Log("Vitrin kaydi: " + e.Message); }
        }

        public async void VisitGarage(string pid, string name)
        {
            visitName = name; visitCars.Clear(); visitStatus = Loc.T("Yükleniyor...");
            try
            {
                Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { "vitrin" },
                    new Unity.Services.CloudSave.Models.Data.Player.LoadOptions(new Unity.Services.CloudSave.Models.Data.Player.PublicReadAccessClassOptions(pid)));
                Unity.Services.CloudSave.Models.Item it;
                if (r != null && r.TryGetValue("vitrin", out it))
                {
                    foreach (string l in it.Value.GetAsString().Split('\n')) if (l.Trim().Length > 0) visitCars.Add(l);
                    visitStatus = "";
                }
                else visitStatus = Loc.T("Bu oyuncunun garajı henüz paylaşılmamış.");
            }
            catch (Exception e) { visitStatus = Loc.T("Garaj açılamadı."); Debug.Log("Garaj ziyareti: " + e.Message); }
        }

        // ---------------------------------------------------------------- mesajlar
        void OnMsg(ZMsg m)
        {
            Game g = Game.I;
            switch (m.t)
            {
                case "konvoy":
                    if (m.a == "davet") { inviteFrom = m.from; inviteName = m.name; inviteT = 30f; }
                    else if (m.a == "katil" && convoyLeader == MyPid && !convoyMembers.Contains(m.from)) { convoyMembers.Add(m.from); Bildirim.Push("online", "Konvoy", m.name + " " + Loc.T("konvoya katıldı."), 0); }
                    else if (m.a == "ayril") convoyMembers.Remove(m.from);
                    else if (m.a == "bitti" && convoyLeader == m.from) { convoyLeader = ""; Bildirim.Push("online", "Konvoy", Loc.T("Konvoy dağıldı."), 0); }
                    break;
                case "guzel":
                    if (m.a == "basla") { contestHost = m.from; votingOpen = true; voteT = Mathf.Clamp(m.n, 30, 120); myVotes.Clear(); Bildirim.Push("online", "Güzellik yarışması", m.name + " " + Loc.T("başlattı! Arabalara oy ver."), 0); }
                    else if (m.a == "sonuc")
                    {
                        string[] p = (m.b ?? "").Split('|');
                        if (p.Length >= 3)
                        {
                            lastResult = Loc.T("Kazanan:") + " " + p[1] + "\n" + p[2];
                            if (p[0] == MyPid && g != null) { g.money += 2000; g.Big(Loc.T("GÜZELLİK YARIŞMASINI KAZANDIN!"), new Color(1f, 0.5f, 0.8f), 3f); }
                            Bildirim.Push("online", "Güzellik yarışması", Loc.T("Kazanan:") + " " + p[1], 0);
                        }
                    }
                    break;
                case "oy":
                    if (contestHost == MyPid) AddVote(m.a, m.n);
                    break;
                case "bahis":
                    if (Race.I != null && Race.I.online) { pot += Mathf.Clamp(m.n, 0, 1000000); }
                    break;
                case "muz":
                    if (m.a == "basla") { CarDef d = CarLib.Find(m.b); auction = new Auction { seller = m.from, sellerName = m.name, model = m.b, carName = d != null ? d.name : m.b, price = m.n, t = 60f }; Bildirim.Push("online", "Müzayede", m.name + ": " + auction.carName + " " + Util.Money(m.n), 0); }
                    else if (m.a == "teklif" && auction != null) { auction.price = m.n; auction.bidder = m.from; auction.bidderName = m.name; auction.t = Mathf.Max(auction.t, 15f); }
                    else if (m.a == "bitti" && auction != null)
                    {
                        if (m.b == MyPid && g != null)
                        {
                            g.money -= Mathf.Min(g.money, m.n);
                            PlayerPrefs.SetInt("own_" + auction.model, 1);
                            g.Message(auction.carName + " " + Loc.T("müzayedede senin oldu! Çekiciyle çağırabilirsin."), 3.5f);
                            if (Account.I != null) Account.I.MarkDirty();
                        }
                        auction = null;
                    }
                    else if (m.a == "iptal") auction = null;
                    break;
            }
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            ConvoyTick(g);
            ContestTick(g);
            AuctionTick(g);
            if (Account.I != null && Account.I.signedIn && (vitrinT -= Time.unscaledDeltaTime) <= 0f) { vitrinT = 300f; PublishVitrin(); }
            if (Race.I != null && !Race.I.Active && Race.I.state == 0 && pot > 0 && myBet > 0)
            {
                // yaris iptal: bahis iade
                g.money += myBet; pot = 0; myBet = 0;
            }
        }

        // ---------------------------------------------------------------- ekrandaki kartlar
        static Rect Card(ref float y, float h, float S, float W)
        {
            Rect r = new Rect(W - 420 * S, y, 400 * S, h);
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            y += h + 8 * S;
            return r;
        }
        GUIStyle bs, ls;

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing || !Online.InRoom || Hud.hideAll) return;
            float S = Screen.height / 720f, W = Screen.width, H = Screen.height;
            if (bs == null || bs.fontSize != (int)(17 * S))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(17 * S), fontStyle = FontStyle.Bold };
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(17 * S), fontStyle = FontStyle.Bold, wordWrap = true };
            }
            float y = H * 0.3f;
            if (inviteFrom != "" && convoyLeader == "")
            {
                Rect r = Card(ref y, 110 * S, S, W);
                GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, r.width - 24 * S, 40 * S), inviteName + " " + Loc.T("konvoy kurdu!"), ls);
                if (GUI.Button(new Rect(r.x + 12 * S, r.y + 54 * S, 180 * S, 46 * S), Loc.T("KATIL"), bs)) { convoyLeader = inviteFrom; convoyLeaderName = inviteName; Arkadas.Send(inviteFrom, new ZMsg { t = "konvoy", a = "katil" }); inviteFrom = ""; }
                if (GUI.Button(new Rect(r.x + 206 * S, r.y + 54 * S, 180 * S, 46 * S), Loc.T("HAYIR"), bs)) inviteFrom = "";
            }
            if (convoyLeader != "" && convoyLeader != MyPid)
            {
                RemotePlayer lead = Remote(convoyLeader);
                Rect r = Card(ref y, 50 * S, S, W);
                GUI.Label(new Rect(r.x + 12 * S, r.y + 10 * S, r.width - 24 * S, 34 * S), Loc.T("Konvoy lideri:") + " " + convoyLeaderName + (lead != null ? "  " + Mathf.RoundToInt(Util.FlatDist(g.PlayerPos, lead.drawPos)) + " m" : ""), ls);
            }
            if (votingOpen && Online.I != null)
            {
                int n = 0; foreach (RemotePlayer rp in Online.I.remotes.Values) n++;
                Rect r = Card(ref y, (60 + n * 50) * S, S, W);
                GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, r.width - 24 * S, 40 * S), Loc.T("Güzellik yarışması: oy ver") + " (" + Mathf.CeilToInt(voteT) + ")", ls);
                float ry = r.y + 48 * S;
                foreach (RemotePlayer rp in Online.I.remotes.Values)
                {
                    if (string.IsNullOrEmpty(rp.pid)) continue;
                    GUI.Label(new Rect(r.x + 12 * S, ry + 8 * S, 140 * S, 34 * S), rp.name, ls);
                    int cur; myVotes.TryGetValue(rp.pid, out cur);
                    for (int s = 1; s <= 5; s++)
                    {
                        GUI.color = s <= cur ? new Color(1f, 0.82f, 0.2f) : Color.white;
                        if (GUI.Button(new Rect(r.x + 150 * S + (s - 1) * 48 * S, ry, 44 * S, 42 * S), "★", bs)) myVotes[rp.pid] = s;
                    }
                    GUI.color = Color.white;
                    ry += 50 * S;
                }
            }
            if (auction != null && auction.t > 0f)
            {
                Rect r = Card(ref y, 130 * S, S, W);
                GUI.Label(new Rect(r.x + 12 * S, r.y + 6 * S, r.width - 24 * S, 50 * S), Loc.T("MÜZAYEDE:") + " " + auction.carName + " (" + auction.sellerName + ")  " + Mathf.CeilToInt(auction.t) + " sn", ls);
                GUI.Label(new Rect(r.x + 12 * S, r.y + 48 * S, r.width - 24 * S, 30 * S), Loc.T("En yüksek:") + " " + Util.Money(auction.price) + (auction.bidderName != "" ? " · " + auction.bidderName : ""), ls);
                if (auction.seller != MyPid)
                {
                    if (GUI.Button(new Rect(r.x + 12 * S, r.y + 80 * S, 180 * S, 42 * S), "+1.000", bs)) BidUp(1000);
                    if (GUI.Button(new Rect(r.x + 206 * S, r.y + 80 * S, 180 * S, 42 * S), "+10.000", bs)) BidUp(10000);
                }
            }
        }
    }
}
