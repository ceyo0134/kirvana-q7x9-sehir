using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// 30 yeni online ozellik. Mesajlar oda icindeki mevcut kanal uzerinden (ZMsg, "y_" ile baslayan turler) gider.
    /// Etkinlikleri baslatan oyuncu hakemdir: sonuclari toplar ve herkese duyurur.
    /// </summary>
    public class YeniOnline : MonoBehaviour
    {
        public static YeniOnline I;

        public static readonly string[] Names =
        {
            "Hızlı emote mesajları", "Ortak korna", "Konum pingi", "Herkesi yanıma çağır", "Takım seçimi",
            "Oyuncu mesafe listesi", "Oda liderlik tablosu", "Bayrak kapmaca", "Oda hazine avı", "Ortak jackpot",
            "Zar at", "Yazı-tura", "Gece/gündüz oylaması", "0-100 düellosu", "Hız rekoru düellosu",
            "Yakın geçiş düellosu", "Uzun atlama düellosu", "Lideri takip et", "Oda duyurusu", "Oda kuralları",
            "Oyuncuya ışınlan", "Yanıma çağır isteği", "Ortak buluşma noktası", "Oda istatistikleri", "Takip oku",
            "Hediye çekilişi", "Ses efekti panosu", "Oda rozetleri", "Arabasını beğen", "Yakınlık bildirimi",
        };
        public static readonly string[] Emotes = { "SELAM!", "GG", "HAHA", "TAKİP ET", "DUR!", "YARIŞALIM?", "SÜPER ARABA", "TEŞEKKÜRLER" };
        public static readonly string[] Rules = { "Çarpışmak yok", "Sadece drift", "Polisçilik serbest", "Trafik kurallarına uy", "Konvoy odası", "Serbest oda" };
        public static readonly string[] Sounds = { "Kasa", "Zil", "Patlama", "Düdük", "Deklanşör" };
        public static readonly string[] DuelNames = { "", "", "Yakın geçiş düellosu", "0-100 düellosu", "Hız rekoru düellosu", "Uzun atlama düellosu", "Lideri takip et" };

        static string MyPid { get { return Account.I != null ? Account.I.playerId : ""; } }
        static string MyName { get { return Account.I != null ? Account.I.username : "?"; } }

        public class Info { public string pid, name; public int team; public float top, km; public int nm, wins; public float bubbleT; public string bubble = ""; public int likes; }
        public readonly Dictionary<string, Info> info = new Dictionary<string, Info>();
        public int myTeam;            // 0 yok, 1 kirmizi, 2 mavi
        public string followPid = "";
        public string rulesText = "", announce = ""; float announceT;
        public bool hasMeet; public Vector3 meetPos; public string meetBy = "";
        public string callFrom = "", callName = ""; float callT; Vector3 callPos;
        public float roomTime; bool wasInRoom;
        float statT, nearT, hornCd, sndCd, emoteCd;
        readonly Dictionary<string, float> nearSeen = new Dictionary<string, float>();
        public string lastResult = "";
        bool hornPrev;

        // etkinlik (duello / bayrak / hazine / jackpot / oylama)
        public int duel; public float duelT; public string duelHost = ""; public float myScore;
        readonly Dictionary<string, float> duelScores = new Dictionary<string, float>();
        readonly Dictionary<string, string> duelNames = new Dictionary<string, string>();
        Vector3 duelLeaderPos;
        public bool flagOn; public Vector3 flagPos; public string flagHost = ""; public int flagRound; readonly Dictionary<string, int> flagPts = new Dictionary<string, int>(); float flagClaimCd;
        public bool huntOn; public Vector3 huntPos; public string huntHost = "";
        public bool potOn; public float potT; public string potHost = ""; public int potAmount; public bool potJoined; readonly List<string> potPlayers = new List<string>(); readonly Dictionary<string, string> potNames = new Dictionary<string, string>();
        public bool voteOn; public float voteT; public string voteHost = ""; public int myVote; int votesNight, votesDay;
        Hedef flagMark;

        void Awake() { I = this; Arkadas.OnMsg += OnMsg; }
        void OnDestroy() { Arkadas.OnMsg -= OnMsg; }

        public static void ToAll(ZMsg m)
        {
            if (!Online.InRoom || Online.I == null) return;
            foreach (RemotePlayer r in Online.I.remotes.Values)
                if (!string.IsNullOrEmpty(r.pid)) Arkadas.Send(r.pid, new ZMsg { t = m.t, a = m.a, b = m.b, n = m.n });
        }
        static void To(string pid, ZMsg m) { if (!string.IsNullOrEmpty(pid)) Arkadas.Send(pid, m); }

        public static RemotePlayer Remote(string pid)
        {
            if (Online.I == null) return null;
            foreach (RemotePlayer r in Online.I.remotes.Values) if (r.pid == pid) return r;
            return null;
        }
        Info Get(string pid, string name)
        {
            Info i;
            if (!info.TryGetValue(pid, out i)) { i = new Info { pid = pid, name = name }; info[pid] = i; }
            if (!string.IsNullOrEmpty(name)) i.name = name;
            return i;
        }
        static string V3(Vector3 p) { return p.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ";" + p.y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ";" + p.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); }
        static Vector3 P3(string s)
        {
            string[] p = (s ?? "").Split(';');
            if (p.Length < 3) return Vector3.zero;
            float x, y, z;
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            float.TryParse(p[0], System.Globalization.NumberStyles.Float, ci, out x); float.TryParse(p[1], System.Globalization.NumberStyles.Float, ci, out y); float.TryParse(p[2], System.Globalization.NumberStyles.Float, ci, out z);
            return new Vector3(x, y, z);
        }
        static bool Need() { if (Online.InRoom) return true; Yeni.Toast(Loc.T("Önce bir online odaya gir.")); return false; }

        // ---------------------------------------------------------------- eylemler (Yenilikler > ONLINE)
        public void Emote(int i)
        {
            if (!Need() || emoteCd > 0f) return;
            emoteCd = 1.5f;
            ToAll(new ZMsg { t = "y_emote", n = i });
            Yeni.Toast(Loc.T("Gönderildi:") + " " + Emotes[i]);
        }
        public void Ping() { if (!Need()) return; ToAll(new ZMsg { t = "y_ping", b = V3(Game.I.PlayerPos) }); Yeni.Toast(Loc.T("Konumun paylaşıldı.")); }
        public void Gather() { if (!Need()) return; ToAll(new ZMsg { t = "y_topla", b = V3(Game.I.PlayerPos) }); Yeni.Toast(Loc.T("Herkese GPS gönderildi.")); }
        public void SetTeam(int t) { myTeam = t; if (Online.InRoom) ToAll(new ZMsg { t = "y_takim", n = t }); }
        public void Dice() { if (!Need()) return; int d = Random.Range(1, 7); ToAll(new ZMsg { t = "y_zar", n = d }); lastResult = MyName + ": 🎲 " + d; Yeni.Toast(Loc.T("Zar:") + " " + d); }
        public void Coin() { if (!Need()) return; int d = Random.Range(0, 2); ToAll(new ZMsg { t = "y_yazi", n = d }); lastResult = MyName + ": " + (d == 0 ? Loc.T("YAZI") : Loc.T("TURA")); Yeni.Toast(lastResult); }
        public void Announce(string s)
        {
            if (!Need()) return;
            if (Online.I == null || !Online.I.IsHost) { Yeni.Toast(Loc.T("Duyuruyu sadece oda sahibi yapabilir.")); return; }
            ToAll(new ZMsg { t = "y_duyuru", a = s }); announce = s; announceT = 6f;
        }
        public void SetRules(int i)
        {
            if (!Need()) return;
            if (Online.I == null || !Online.I.IsHost) { Yeni.Toast(Loc.T("Kuralları sadece oda sahibi seçer.")); return; }
            rulesText = Rules[i]; ToAll(new ZMsg { t = "y_kural", a = rulesText });
        }
        public void TeleportTo(string pid)
        {
            RemotePlayer r = Remote(pid);
            if (r == null || !Need()) return;
            if (!Yeni.Pay(200)) return;
            Vector3 off = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * 6f;
            Yeni.Teleport(r.drawPos + off, 0f);
            Yeni.Toast(r.name + " " + Loc.T("yanına ışınlandın."));
        }
        public void CallPlayer(string pid) { if (!Need()) return; To(pid, new ZMsg { t = "y_cagir", b = V3(Game.I.PlayerPos) }); Yeni.Toast(Loc.T("Çağrı gönderildi.")); }
        public void SetMeet()
        {
            if (!Need()) return;
            if (Online.I == null || !Online.I.IsHost) { Yeni.Toast(Loc.T("Buluşma noktasını oda sahibi seçer.")); return; }
            hasMeet = true; meetPos = Game.I.PlayerPos; meetBy = MyName;
            ToAll(new ZMsg { t = "y_bulus", b = V3(meetPos) });
            Yeni.Toast(Loc.T("Buluşma noktası belirlendi."));
        }
        public void GoMeet() { if (hasMeet) Yeni.Teleport(meetPos + Vector3.right * Random.Range(-6f, 6f), 0f); }
        public void Gift()
        {
            if (!Need() || Online.I.remotes.Count == 0) return;
            if (!Yeni.Pay(2000)) return;
            List<RemotePlayer> l = new List<RemotePlayer>(Online.I.remotes.Values);
            l.RemoveAll(x => string.IsNullOrEmpty(x.pid));
            if (l.Count == 0) { Game.I.AddMoney(2000); return; }
            RemotePlayer w = l[Random.Range(0, l.Count)];
            To(w.pid, new ZMsg { t = "y_hediye", n = 2000 });
            ToAll(new ZMsg { t = "y_sonuc", a = Loc.T("Hediye çekilişi:") + " " + w.name + " +2.000" });
            lastResult = Loc.T("Hediye çekilişi:") + " " + w.name;
        }
        public void Sound(int i) { if (!Need() || sndCd > 0f) return; sndCd = 2f; ToAll(new ZMsg { t = "y_ses", n = i, b = V3(Game.I.PlayerPos) }); PlaySound(i, Game.I.PlayerPos); }
        public void Like(string pid)
        {
            if (!Need()) return;
            string k = "y_begendim_" + pid + "_" + YeniMekanik.DayKey;
            if (PlayerPrefs.GetInt(k, 0) == 1) { Yeni.Toast(Loc.T("Bugün zaten beğendin.")); return; }
            PlayerPrefs.SetInt(k, 1);
            To(pid, new ZMsg { t = "y_begen" });
            Yeni.Toast(Loc.T("Beğeni gönderildi."));
        }

        // ---- etkinlikler
        public void StartDuel(int kind)
        {
            if (!Need() || duel != 0) return;
            float dur = kind == 6 ? 120f : 90f;
            ToAll(new ZMsg { t = "y_duel", a = "basla", n = kind });
            BeginDuel(kind, MyPid);
            duelT = dur;
            Yeni.Toast(Loc.T(DuelNames[kind]) + " " + Loc.T("başladı!"));
        }
        void BeginDuel(int kind, string host)
        {
            duel = kind; duelHost = host; myScore = 0f; duelScores.Clear(); duelNames.Clear();
            duelT = kind == 6 ? 120f : 90f;
        }
        public void OnMetric(int kind, float v)
        {
            if (duel != kind) return;
            if (kind == 2) myScore += v;
            else myScore = Mathf.Max(myScore, v);
        }

        public void StartFlag()
        {
            if (!Need() || flagOn) return;
            flagHost = MyPid; flagPts.Clear(); flagRound = 0;
            NextFlag();
        }
        void NextFlag()
        {
            flagRound++;
            if (flagRound > 5)
            {
                string best = ""; int bp = -1;
                foreach (var kv in flagPts) if (kv.Value > bp) { bp = kv.Value; best = kv.Key; }
                string nm = best == MyPid ? MyName : (Remote(best) != null ? Remote(best).name : "?");
                string res = Loc.T("Bayrak kapmaca kazananı:") + " " + nm + " (" + bp + ")";
                ToAll(new ZMsg { t = "y_bayrak", a = "bitti", b = best + "|" + res });
                EndFlag(best, res);
                return;
            }
            Vector3 c = Game.I.PlayerPos;
            Vector3 q = c + new Vector3(Random.Range(-250f, 250f), 0f, Random.Range(-250f, 250f));
            Vector3 rp, rd; float hw;
            if (Roads.Nearest(q, 150f, out rp, out rd, out hw)) q = rp;
            q.y = Roads.GroundAt(q);
            ToAll(new ZMsg { t = "y_bayrak", a = "yeni", b = V3(q), n = flagRound });
            SetFlag(q);
        }
        void SetFlag(Vector3 q)
        {
            flagOn = true; flagPos = q;
            if (flagMark == null) flagMark = Hedef.Build(transform);
            flagMark.gameObject.SetActive(true);
            flagMark.Set(q, 6f, new Color(1f, 0.25f, 0.2f));
            Game.I.waypoint = q; Game.I.hasWaypoint = true;
        }
        void EndFlag(string winner, string res)
        {
            flagOn = false; if (flagMark != null) flagMark.gameObject.SetActive(false);
            lastResult = res; Yeni.Toast(res);
            if (winner == MyPid) { Yeni.Reward(3000, 100, Loc.T("BAYRAK KAPMACAYI KAZANDIN!")); Win(); }
        }

        public void StartHunt()
        {
            if (!Need() || huntOn) return;
            Vector3 q = Game.I.PlayerPos + new Vector3(Random.Range(-400f, 400f), 0f, Random.Range(-400f, 400f));
            Vector3 rp, rd; float hw;
            if (Roads.Nearest(q, 150f, out rp, out rd, out hw)) q = rp;
            huntHost = MyPid; huntOn = true; huntPos = q;
            ToAll(new ZMsg { t = "y_hazine", a = "basla", b = V3(q) });
            Yeni.Toast(Loc.T("Oda hazine avı başladı!"));
        }

        public void StartPot()
        {
            if (!Need() || potOn) return;
            potHost = MyPid; potOn = true; potT = 45f; potAmount = 0; potPlayers.Clear(); potJoined = false;
            ToAll(new ZMsg { t = "y_pot", a = "basla" });
            JoinPot();
        }
        public void JoinPot()
        {
            if (!potOn || potJoined) return;
            if (!Yeni.Pay(500)) return;
            potJoined = true;
            if (potHost == MyPid) { potPlayers.Add(MyPid); potNames[MyPid] = MyName; potAmount += 500; }
            else To(potHost, new ZMsg { t = "y_pot", a = "katil" });
        }

        public void StartVote()
        {
            if (!Need() || voteOn) return;
            voteHost = MyPid; voteOn = true; voteT = 30f; votesDay = votesNight = 0; myVote = 0;
            ToAll(new ZMsg { t = "y_oy", a = "basla" });
        }
        public void Vote(int v)
        {
            if (!voteOn || myVote != 0) return;
            myVote = v;
            if (voteHost == MyPid) { if (v == 1) votesNight++; else votesDay++; }
            else To(voteHost, new ZMsg { t = "y_oy", a = "oy", n = v });
        }

        void Win() { PlayerPrefs.SetInt("y_oda_zafer", PlayerPrefs.GetInt("y_oda_zafer", 0) + 1); }
        public static int Wins { get { return PlayerPrefs.GetInt("y_oda_zafer", 0); } }
        public static string Badge(int w) { return w >= 25 ? Loc.T("Efsane") : w >= 10 ? Loc.T("Şampiyon") : w >= 3 ? Loc.T("Usta") : w >= 1 ? Loc.T("Kazanan") : Loc.T("Çaylak"); }

        static void PlaySound(int i, Vector3 at)
        {
            AudioClip[] c = { Sfx.cash, Sfx.ring, Sfx.boom, Sfx.pass, Sfx.shutter };
            if (i < 0 || i >= c.Length || c[i] == null) return;
            Sfx.Play(c[i], at, 0.8f);
        }

        public void TestMsg(ZMsg m) { OnMsg(m); }

        // ---------------------------------------------------------------- gelen mesajlar
        void OnMsg(ZMsg m)
        {
            if (m == null || string.IsNullOrEmpty(m.t) || !m.t.StartsWith("y_")) return;
            Game g = Game.I;
            if (g == null) return;
            Info inf = Get(m.from ?? "", m.name);
            switch (m.t)
            {
                case "y_emote": if (m.n >= 0 && m.n < Emotes.Length) { inf.bubble = Emotes[m.n]; inf.bubbleT = 4f; Yeni.Toast(m.name + ": " + Emotes[m.n]); } break;
                case "y_korna": { RemotePlayer r = Remote(m.from); if (r != null && Sfx.horn != null) Sfx.Play(Sfx.horn, r.drawPos, 0.9f); break; }
                case "y_ping": Bildirim.Push("online", m.name, Loc.T("konumunu paylaştı (Yenilikler > ONLINE > GPS)"), 0); pingPos = P3(m.b); pingName = m.name; break;
                case "y_topla": g.waypoint = P3(m.b); g.hasWaypoint = true; Yeni.Toast(m.name + " " + Loc.T("herkesi yanına çağırıyor! GPS ayarlandı.")); break;
                case "y_takim": inf.team = m.n; break;
                case "y_stat":
                    {
                        string[] p = (m.b ?? "").Split('|');
                        float f; int n;
                        if (p.Length >= 5)
                        {
                            float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f); inf.top = f;
                            float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f); inf.km = f;
                            int.TryParse(p[2], out n); inf.nm = n; int.TryParse(p[3], out n); inf.team = n; int.TryParse(p[4], out n); inf.wins = n;
                        }
                        break;
                    }
                case "y_merhaba":
                    if (Online.I != null && Online.I.IsHost)
                    {
                        if (rulesText != "") To(m.from, new ZMsg { t = "y_kural", a = rulesText });
                        if (hasMeet) To(m.from, new ZMsg { t = "y_bulus", b = V3(meetPos) });
                    }
                    SendStats();
                    break;
                case "y_zar": lastResult = m.name + ": 🎲 " + m.n; Yeni.Toast(lastResult); break;
                case "y_yazi": lastResult = m.name + ": " + (m.n == 0 ? Loc.T("YAZI") : Loc.T("TURA")); Yeni.Toast(lastResult); break;
                case "y_duyuru": announce = (m.a ?? "").Length > 120 ? m.a.Substring(0, 120) : m.a; announceT = 6f; break;
                case "y_kural": rulesText = m.a ?? ""; Bildirim.Push("online", "Oda kuralları", rulesText, 0); break;
                case "y_cagir": callFrom = m.from; callName = m.name; callPos = P3(m.b); callT = 25f; break;
                case "y_bulus": hasMeet = true; meetPos = P3(m.b); meetBy = m.name; Yeni.Toast(m.name + " " + Loc.T("buluşma noktası belirledi.")); break;
                case "y_hediye": g.AddMoney(Mathf.Clamp(m.n, 0, 5000)); Yeni.Toast(m.name + " " + Loc.T("sana hediye gönderdi!") + " +" + Util.Money(Mathf.Clamp(m.n, 0, 5000))); break;
                case "y_sonuc": lastResult = m.a ?? ""; Yeni.Toast(lastResult); break;
                case "y_ses": PlaySound(m.n, P3(m.b)); break;
                case "y_begen":
                    PlayerPrefs.SetInt("y_begeni", PlayerPrefs.GetInt("y_begeni", 0) + 1);
                    Basarim.AddXp(20);
                    Bildirim.Push("online", m.name, Loc.T("arabanı beğendi! ♥"), 0);
                    break;
                case "y_duel":
                    if (m.a == "basla") { BeginDuel(Mathf.Clamp(m.n, 2, 6), m.from); Yeni.Toast(m.name + ": " + Loc.T(DuelNames[duel]) + " " + Loc.T("başladı!")); }
                    else if (m.a == "skor" && duelHost == MyPid) { float s; float.TryParse(m.b, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s); duelScores[m.from] = s; duelNames[m.from] = m.name; }
                    else if (m.a == "lider" && duel == 6) duelLeaderPos = P3(m.b);
                    else if (m.a == "sonuc") { string[] p = (m.b ?? "").Split('|'); lastResult = p.Length > 1 ? p[1] : m.b; Yeni.Toast(lastResult); if (p.Length > 0 && p[0] == MyPid) { Yeni.Reward(1500, 60, Loc.T("DÜELLOYU KAZANDIN!")); Win(); } duel = 0; }
                    break;
                case "y_bayrak":
                    if (m.a == "yeni") { flagHost = m.from; flagRound = m.n; SetFlag(P3(m.b)); Yeni.Toast(Loc.T("Bayrak") + " " + m.n + "/5 — " + Loc.T("ilk ulaşan kazanır!")); }
                    else if (m.a == "aldim" && flagHost == MyPid && flagOn)
                    {
                        int pts; flagPts.TryGetValue(m.from, out pts); flagPts[m.from] = pts + 1;
                        ToAll(new ZMsg { t = "y_sonuc", a = m.name + " " + Loc.T("bayrağı aldı!") });
                        Yeni.Toast(m.name + " " + Loc.T("bayrağı aldı!"));
                        NextFlag();
                    }
                    else if (m.a == "bitti") { string[] p = (m.b ?? "").Split('|'); EndFlag(p.Length > 0 ? p[0] : "", p.Length > 1 ? p[1] : ""); }
                    break;
                case "y_hazine":
                    if (m.a == "basla") { huntOn = true; huntHost = m.from; huntPos = P3(m.b); Yeni.Toast(m.name + " " + Loc.T("oda hazine avı başlattı!")); }
                    else if (m.a == "buldum" && huntHost == MyPid && huntOn) { huntOn = false; ToAll(new ZMsg { t = "y_hazine", a = "bitti", b = m.from + "|" + m.name }); EndHunt(m.from, m.name); }
                    else if (m.a == "bitti") { string[] p = (m.b ?? "").Split('|'); huntOn = false; EndHunt(p[0], p.Length > 1 ? p[1] : "?"); }
                    break;
                case "y_pot":
                    if (m.a == "basla") { potOn = true; potHost = m.from; potT = 45f; potJoined = false; Yeni.Toast(m.name + " " + Loc.T("jackpot açtı! 500 Cenox ile katıl.")); }
                    else if (m.a == "katil" && potHost == MyPid && potOn && !potPlayers.Contains(m.from)) { potPlayers.Add(m.from); potNames[m.from] = m.name; potAmount += 500; }
                    else if (m.a == "kazanan") { potOn = false; string[] p = (m.b ?? "").Split('|'); lastResult = Loc.T("Jackpot:") + " " + (p.Length > 1 ? p[1] : "?") + " +" + Util.Money(m.n); Yeni.Toast(lastResult); if (p[0] == MyPid) { g.AddMoney(Mathf.Clamp(m.n, 0, 100000)); Win(); } }
                    break;
                case "y_oy":
                    if (m.a == "basla") { voteOn = true; voteHost = m.from; voteT = 30f; myVote = 0; Yeni.Toast(m.name + ": " + Loc.T("Gece mi gündüz mü? Oy ver!")); }
                    else if (m.a == "oy" && voteHost == MyPid && voteOn) { if (m.n == 1) votesNight++; else votesDay++; }
                    else if (m.a == "sonuc") { voteOn = false; ApplyVote(m.n); }
                    break;
            }
        }
        Vector3 pingPos; string pingName = "";
        public bool HasPing { get { return pingName != ""; } }
        public void GoPing() { if (pingName != "") { Game.I.waypoint = pingPos; Game.I.hasWaypoint = true; Yeni.Toast(Loc.T("GPS:") + " " + pingName); } }

        void EndHunt(string pid, string name)
        {
            lastResult = Loc.T("Hazineyi bulan:") + " " + name;
            Yeni.Toast(lastResult);
            if (pid == MyPid) { Yeni.Reward(2500, 80, Loc.T("ODA HAZİNESİNİ BULDUN!")); Win(); }
        }

        void ApplyVote(int night)
        {
            Gece.forceMin = night == 1 ? 22 * 60 : 13 * 60;
            votedEnv = true;
            Yeni.Toast(night == 1 ? Loc.T("Oylama sonucu: GECE") : Loc.T("Oylama sonucu: GÜNDÜZ"));
        }
        bool votedEnv;

        void SendStats()
        {
            if (!Online.InRoom) return;
            float top = 0f;
            if (Game.I != null && Game.I.inCar && Game.I.car != null && Game.I.car.def != null) top = PlayerPrefs.GetFloat("y_top_" + Game.I.car.def.model, 0f);
            string b = top.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "|" + (YeniMekanik.I != null ? YeniMekanik.I.odoTrip / 1000f : 0f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "|" + YeniMekanik.Stat("yakin") + "|" + myTeam + "|" + Wins;
            ToAll(new ZMsg { t = "y_stat", b = b });
        }

        // ---------------------------------------------------------------- dongu
        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            float dt = Time.unscaledDeltaTime;
            bool inRoom = Online.InRoom;
            if (inRoom && !wasInRoom) { roomTime = 0f; ToAll(new ZMsg { t = "y_merhaba" }); statT = 2f; }
            if (!inRoom && wasInRoom)
            {
                info.Clear(); duel = 0; flagOn = false; huntOn = false; potOn = false; voteOn = false; hasMeet = false; rulesText = "";
                if (flagMark != null) flagMark.gameObject.SetActive(false);
                if (votedEnv) { Gece.forceMin = -1; votedEnv = false; }
            }
            wasInRoom = inRoom;
            if (emoteCd > 0f) emoteCd -= dt;
            if (sndCd > 0f) sndCd -= dt;
            if (announceT > 0f) announceT -= dt;
            if (callT > 0f) callT -= dt;
            foreach (Info i in info.Values) if (i.bubbleT > 0f) i.bubbleT -= dt;
            if (!inRoom) return;
            roomTime += dt;
            if ((statT -= dt) <= 0f) { statT = 30f; SendStats(); }
            // ortak korna
            bool hn = Hud.horn && g.inCar;
            if (hn && !hornPrev && hornCd <= 0f && Yeni.Flag("o_korna", true)) { hornCd = 1f; ToAll(new ZMsg { t = "y_korna" }); }
            hornPrev = hn;
            if (hornCd > 0f) hornCd -= dt;
            // yakinlik bildirimi
            if ((nearT -= dt) <= 0f && Yeni.Flag("o_yakin", true))
            {
                nearT = 2f;
                foreach (RemotePlayer r in Online.I.remotes.Values)
                {
                    if (string.IsNullOrEmpty(r.pid)) continue;
                    float last; nearSeen.TryGetValue(r.pid, out last);
                    if (Util.FlatDist(r.drawPos, g.PlayerPos) < 40f && Time.time - last > 90f) { nearSeen[r.pid] = Time.time; Yeni.Toast(r.name + " " + Loc.T("yakınında!")); }
                }
            }
            // duello
            if (duel != 0)
            {
                duelT -= dt;
                Vehicle v = Yeni.Car;
                if (duel == 4 && v != null) OnMetric(4, v.Speed * 3.6f);
                if (duel == 5 && v != null && !v.Grounded) { airNow += dt; OnMetric(5, airNow); } else airNow = 0f;
                if (duel == 6)
                {
                    if (duelHost == MyPid) { if ((leadT -= dt) <= 0f) { leadT = 0.5f; ToAll(new ZMsg { t = "y_duel", a = "lider", b = V3(g.PlayerPos) }); } }
                    else if (Util.FlatDist(g.PlayerPos, duelLeaderPos) < 25f) myScore += dt;
                }
                if (duelT <= 0f && !duelSent)
                {
                    duelSent = true;
                    if (duelHost != MyPid) To(duelHost, new ZMsg { t = "y_duel", a = "skor", b = myScore.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) });
                    else if (duel != 6) { duelScores[MyPid] = myScore; duelNames[MyPid] = MyName; }
                }
                if (duelHost == MyPid && duelT <= -4f) FinishDuel();
                if (duelHost != MyPid && duelT <= -20f) duel = 0;
            }
            else duelSent = false;
            // bayrak
            if (flagOn && flagHost != "" && flagClaimCd <= 0f && Util.FlatDist(g.PlayerPos, flagPos) < 8f)
            {
                flagClaimCd = 3f;
                if (flagHost == MyPid) { int pts; flagPts.TryGetValue(MyPid, out pts); flagPts[MyPid] = pts + 1; ToAll(new ZMsg { t = "y_sonuc", a = MyName + " " + Loc.T("bayrağı aldı!") }); NextFlag(); }
                else To(flagHost, new ZMsg { t = "y_bayrak", a = "aldim" });
            }
            if (flagClaimCd > 0f) flagClaimCd -= dt;
            // hazine
            if (huntOn && Util.FlatDist(g.PlayerPos, huntPos) < 8f)
            {
                if (huntHost == MyPid) { huntOn = false; ToAll(new ZMsg { t = "y_hazine", a = "bitti", b = MyPid + "|" + MyName }); EndHunt(MyPid, MyName); }
                else { To(huntHost, new ZMsg { t = "y_hazine", a = "buldum" }); huntOn = false; }
            }
            // jackpot
            if (potOn)
            {
                potT -= dt;
                if (potT <= 0f && potHost == MyPid)
                {
                    potOn = false;
                    if (potPlayers.Count > 0)
                    {
                        string w = potPlayers[Random.Range(0, potPlayers.Count)];
                        string wn; potNames.TryGetValue(w, out wn);
                        ToAll(new ZMsg { t = "y_pot", a = "kazanan", b = w + "|" + wn, n = potAmount });
                        lastResult = Loc.T("Jackpot:") + " " + wn + " +" + Util.Money(potAmount);
                        Yeni.Toast(lastResult);
                        if (w == MyPid) { g.AddMoney(potAmount); Win(); }
                    }
                }
                else if (potT < -15f) potOn = false;
            }
            // oylama
            if (voteOn)
            {
                voteT -= dt;
                if (voteT <= 0f && voteHost == MyPid)
                {
                    voteOn = false;
                    int night = votesNight > votesDay ? 1 : 0;
                    ToAll(new ZMsg { t = "y_oy", a = "sonuc", n = night });
                    ApplyVote(night);
                }
                else if (voteT < -15f) voteOn = false;
            }
        }
        float airNow, leadT; bool duelSent;

        void FinishDuel()
        {
            string best = ""; float bs = -1f;
            foreach (var kv in duelScores)
            {
                // 0-100 ve diger: buyuk puan iyi (0-100'de puan = 100/sure)
                if (kv.Value > bs) { bs = kv.Value; best = kv.Key; }
            }
            string nm; duelNames.TryGetValue(best, out nm);
            string res = Loc.T(DuelNames[duel]) + ": " + (string.IsNullOrEmpty(nm) ? Loc.T("katılan yok") : nm + " (" + ScoreText(duel, bs) + ")");
            ToAll(new ZMsg { t = "y_duel", a = "sonuc", b = best + "|" + res });
            lastResult = res; Yeni.Toast(res);
            if (best == MyPid) { Yeni.Reward(1500, 60, Loc.T("DÜELLOYU KAZANDIN!")); Win(); }
            duel = 0;
        }
        static string ScoreText(int k, float s)
        {
            switch (k)
            {
                case 2: return Mathf.RoundToInt(s) + " " + Loc.T("geçiş");
                case 3: return (100f / Mathf.Max(0.01f, s)).ToString("0.00") + " sn";
                case 4: return Mathf.RoundToInt(s) + " km/s";
                case 5: return s.ToString("0.0") + " sn";
                default: return s.ToString("0");
            }
        }

        // ---------------------------------------------------------------- ekran: baloncuk, takim, ok, duyuru, cagri
        GUIStyle ls, bs2, big;
        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || !Online.InRoom || Hud.hideAll || g.state != GameState.Playing || g.cam == null) return;
            float S = Screen.height / 720f;
            if (ls == null || ls.fontSize != (int)(18 * S))
            {
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(18 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                bs2 = new GUIStyle(GUI.skin.button) { fontSize = (int)(17 * S), fontStyle = FontStyle.Bold };
                big = new GUIStyle(GUI.skin.label) { fontSize = (int)(30 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            foreach (RemotePlayer r in Online.I.remotes.Values)
            {
                if (string.IsNullOrEmpty(r.pid)) continue;
                Info i; info.TryGetValue(r.pid, out i);
                Vector3 wp = r.drawPos + Vector3.up * 3.2f;
                float d = Vector3.Distance(g.cam.transform.position, wp);
                if (d > 150f) continue;
                Vector3 sp = g.cam.WorldToScreenPoint(wp);
                if (sp.z < 0f) continue;
                float y = Screen.height - sp.y;
                if (i != null && i.team > 0)
                {
                    GUI.color = i.team == 1 ? new Color(1f, 0.3f, 0.25f) : new Color(0.3f, 0.6f, 1f);
                    GUI.Label(new Rect(sp.x - 100 * S, y - 26 * S, 200 * S, 24 * S), i.team == 1 ? Loc.T("KIRMIZI") : Loc.T("MAVİ"), ls);
                }
                if (i != null && i.bubbleT > 0f)
                {
                    GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(sp.x - 90 * S, y - 58 * S, 180 * S, 30 * S), Texture2D.whiteTexture);
                    GUI.color = Color.white; GUI.Label(new Rect(sp.x - 90 * S, y - 58 * S, 180 * S, 30 * S), i.bubble, ls);
                }
                GUI.color = Color.white;
            }
            // takip oku
            RemotePlayer f = followPid != "" ? Remote(followPid) : null;
            if (f != null)
            {
                Vector3 to = f.drawPos - g.PlayerPos;
                float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - g.cam.transform.eulerAngles.y;
                Vector2 c = new Vector2(Screen.width * 0.5f, 110 * S);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, c);
                GUI.Label(new Rect(c.x - 30 * S, c.y - 30 * S, 60 * S, 60 * S), "▲", big);
                GUI.matrix = m;
                GUI.Label(new Rect(c.x - 150 * S, c.y + 24 * S, 300 * S, 26 * S), f.name + " · " + Mathf.RoundToInt(to.magnitude) + " m", ls);
            }
            if (announceT > 0f && announce != "")
            {
                GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(Screen.width * 0.15f, Screen.height * 0.3f, Screen.width * 0.7f, 90 * S), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.85f, 0.3f); GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.3f, Screen.width * 0.7f, 90 * S), announce, big); GUI.color = Color.white;
            }
            float cy = Screen.height * 0.42f;
            if (callT > 0f && callFrom != "")
            {
                Hud.FareGerek();
                Rect r = new Rect(Screen.width * 0.5f - 200 * S, cy, 400 * S, 100 * S);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + 4 * S, r.width, 40 * S), callName + " " + Loc.T("seni çağırıyor"), ls);
                if (GUI.Button(new Rect(r.x + 12 * S, r.y + 48 * S, 180 * S, 44 * S), Loc.T("GİT (200)"), bs2)) { callT = 0f; if (Yeni.Pay(200)) Yeni.Teleport(callPos + Vector3.right * 5f, 0f); }
                if (GUI.Button(new Rect(r.x + 208 * S, r.y + 48 * S, 180 * S, 44 * S), Loc.T("HAYIR"), bs2)) callT = 0f;
                cy += 110 * S;
            }
            if (voteOn && myVote == 0)
            {
                Rect r = new Rect(Screen.width * 0.5f - 200 * S, cy, 400 * S, 100 * S);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.9f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + 4 * S, r.width, 40 * S), Loc.T("Gece mi, gündüz mü?") + " " + Mathf.CeilToInt(Mathf.Max(0f, voteT)), ls);
                if (GUI.Button(new Rect(r.x + 12 * S, r.y + 48 * S, 180 * S, 44 * S), Loc.T("GECE"), bs2)) Vote(1);
                if (GUI.Button(new Rect(r.x + 208 * S, r.y + 48 * S, 180 * S, 44 * S), Loc.T("GÜNDÜZ"), bs2)) Vote(2);
                cy += 110 * S;
            }
            if (potOn && !potJoined && potT > 0f)
            {
                if (GUI.Button(new Rect(Screen.width * 0.5f - 200 * S, cy, 400 * S, 56 * S), Loc.T("JACKPOT'A KATIL (500)") + " · " + Mathf.CeilToInt(potT), bs2)) JoinPot();
                cy += 66 * S;
            }
            if (duel != 0 && duelT > 0f) GUI.Label(new Rect(Screen.width * 0.5f - 250 * S, Screen.height * 0.12f, 500 * S, 28 * S), Loc.T(DuelNames[duel]) + " · " + Mathf.CeilToInt(duelT) + " sn · " + Loc.T("puan") + " " + ScoreText(duel, duel == 3 ? Mathf.Max(0.01f, myScore) : myScore), ls);
            if (huntOn) { float d = Util.FlatDist(g.PlayerPos, huntPos); GUI.Label(new Rect(Screen.width * 0.5f - 250 * S, Screen.height * 0.12f + 28 * S, 500 * S, 28 * S), Loc.T("ODA HAZİNESİ:") + " " + (d < 30f ? Loc.T("ÇOK SICAK!") : d < 100f ? Loc.T("Sıcak") : d < 250f ? Loc.T("Ilık") : Loc.T("Soğuk")), ls); }
        }
    }
}
