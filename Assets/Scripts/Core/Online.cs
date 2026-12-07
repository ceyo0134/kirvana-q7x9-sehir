using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace Kirvana
{
    /// <summary>Odadaki diger oyuncu: son gelen durum + ekranda yumusatilmis hali.</summary>
    public class RemotePlayer
    {
        public int id;
        public string name = "", pid = "";
        public bool founder;
        public bool inCar;
        public string model = "", mods = "";
        public Vector3 pos, vel;
        public Quaternion rot = Quaternion.identity;
        public float lastT, speed;
        public Vector3 drawPos;
        public Quaternion drawRot = Quaternion.identity;
        public bool placed;
        public GameObject avatar;
        public Person body;
        public Vehicle car;
        public string carModel = "", carMods = "";
    }

    /// <summary>
    /// Online odalar: oda kuran telefon "sunucu" olur (Unity Relay ile internet uzerinden), oda listesi Unity Lobby'de.
    /// Oyuncular, arabalari ve modifiyeleri birbirini gorur; gorevler online'da kapali. Kendi kucuk protokolumuz (Unity Transport).
    /// </summary>
    public class Online : MonoBehaviour
    {
        public static Online I;
        public static bool InRoom { get { return I != null && (I.state == 2 || I.state == 3); } }
        public static readonly string[] Modes = { "Serbest gezinti", "Araba buluşması" };

        public int state;                 // 0 kapali, 1 baglaniyor, 2 oda sahibi (host), 3 katilimci
        public string status = "";
        public string roomName = "", roomCode = "", mode = "";
        public int maxPlayers = 8, myId;
        public bool listing;
        public List<Lobby> rooms = new List<Lobby>();
        public readonly Dictionary<int, RemotePlayer> remotes = new Dictionary<int, RemotePlayer>();
        public readonly List<KeyValuePair<float, string>> chat = new List<KeyValuePair<float, string>>();
        public bool IsHost { get { return state == 2; } }

        Lobby lobby;
        NetworkDriver driver;
        NetworkPipeline rel, unrel;
        bool driverOn;
        NetworkConnection server;
        readonly List<NetworkConnection> conns = new List<NetworkConnection>();
        readonly Dictionary<int, NetworkConnection> idConn = new Dictionary<int, NetworkConnection>();
        readonly HashSet<string> banned = new HashSet<string>();
        int nextId = 1;
        float heartbeatT, sendT, quotaT, modsT;
        string lastModsSent = "", lastModelSent = "";
        bool helloDone, meetHost, rehosting;
        float pausedAt = -1f, relayChkT;
        public bool Connected { get { return IsHost || helloDone; } }
        float connectT;

        const byte M_HELLO = 1, M_WELCOME = 2, M_STATE = 3, M_MODS = 4, M_CHAT = 5, M_KICK = 6, M_LEAVE = 7, M_INFO = 8, M_GIVE = 9, M_KICKREQ = 10, M_CLOSE = 11, M_RACE = 12, M_RFIN = 13;

        void Awake() { I = this; }

        string MyName { get { return Account.I != null ? Account.I.username : "oyuncu"; } }
        bool MyFounder { get { return Account.I != null && Account.I.IsFounder && !Account.testFounder; } }
        string MyPid { get { return Account.I != null ? Account.I.playerId : ""; } }

        static string Short(Exception e)
        {
            string m = e.Message ?? "";
            int nl = m.IndexOf('\n');
            if (nl > 0) m = m.Substring(0, nl);
            return m.Length > 100 ? m.Substring(0, 100) : m;
        }

        string CanStart()
        {
            if (Account.I == null || !Account.I.signedIn) return "Online için önce Hesap'tan giriş yap.";
            if (Story.I != null && Story.I.active) return "Önce görevi bitir.";
            if (Missions.I != null && Missions.I.Busy) return "Önce yan görevi bitir.";
            if (state != 0) return "Zaten bir odadasın.";
            return null;
        }

        Player MakePlayer()
        {
            return new Player(data: new Dictionary<string, PlayerDataObject>
            {
                { "ad", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, MyName) },
                { "kurucu", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, MyFounder ? "1" : "0") }
            });
        }

        // ---------------------------------------------------------------- oda listesi
        public async void Refresh()
        {
            if (listing) return;
            if (Account.I == null || !Account.I.signedIn) { status = "Online için önce Hesap'tan giriş yap."; return; }
            listing = true;
            try
            {
                QueryResponse r = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions { Count = 25 });
                rooms = r != null && r.Results != null ? r.Results : new List<Lobby>();
                status = rooms.Count == 0 ? "Şu an açık oda yok. İlk odayı sen kur!" : rooms.Count + " oda bulundu.";
            }
            catch (Exception e) { status = "Oda listesi alınamadı: " + Short(e); Debug.LogWarning("lobi listesi: " + e); }
            finally { listing = false; }
        }

        // ---------------------------------------------------------------- oda kur
        public async void Create(string name, string pass, int max, int modeIdx)
        {
            string bad = CanStart();
            if (bad != null) { status = bad; return; }
            if (!string.IsNullOrEmpty(pass) && pass.Trim().Length < 4) { status = "Oda şifresi en az 4 karakter olmalı (ya da boş bırak)."; return; }
            string q = await OnlineQuota.Check();
            if (q != null) { status = q; return; }
            state = 1; status = "Oda kuruluyor...";
            try
            {
                max = Mathf.Clamp(max, 2, 8);
                Allocation alloc = await RelayService.Instance.CreateAllocationAsync(max - 1);
                string join = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
                RelayServerData rd = new RelayServerData(alloc, "dtls");
                StartDriver(ref rd);
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0) throw new Exception("bağlantı noktası açılamadı");
                if (string.IsNullOrEmpty(name)) name = MyName + " odası";
                mode = Modes[Mathf.Clamp(modeIdx, 0, Modes.Length - 1)];
                CreateLobbyOptions o = new CreateLobbyOptions
                {
                    IsPrivate = false,
                    Player = MakePlayer(),
                    Data = new Dictionary<string, DataObject>
                    {
                        { "relay", new DataObject(DataObject.VisibilityOptions.Member, join) },
                        { "mod", new DataObject(DataObject.VisibilityOptions.Public, mode) }
                    }
                };
                if (!string.IsNullOrEmpty(pass)) o.Password = LobbyPass(pass);
                lobby = await LobbyService.Instance.CreateLobbyAsync(name, max, o);
                roomName = lobby.Name; roomCode = lobby.LobbyCode; maxPlayers = max;
                myId = 0; nextId = 1;
                state = 2; heartbeatT = 15f; quotaT = 60f;
                status = "Oda kuruldu! Kod: " + roomCode;
                OnEnterRoom();
            }
            catch (Exception e) { status = "Oda kurulamadı: " + Short(e); Debug.LogWarning("oda kur: " + e); Cleanup(); }
        }

        // ---------------------------------------------------------------- odaya gir
        public async void Join(string lobbyId, string code, string pass)
        {
            string bad = CanStart();
            if (bad != null) { status = bad; return; }
            string q = await OnlineQuota.Check();
            if (q != null) { status = q; return; }
            state = 1; status = "Odaya giriliyor...";
            try
            {
                if (!string.IsNullOrEmpty(code))
                {
                    JoinLobbyByCodeOptions o = new JoinLobbyByCodeOptions { Player = MakePlayer() };
                    if (!string.IsNullOrEmpty(pass)) o.Password = LobbyPass(pass);
                    lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(code.Trim().ToUpperInvariant(), o);
                }
                else
                {
                    JoinLobbyByIdOptions o = new JoinLobbyByIdOptions { Player = MakePlayer() };
                    if (!string.IsNullOrEmpty(pass)) o.Password = LobbyPass(pass);
                    lobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId, o);
                }
                DataObject rj;
                if (lobby.Data == null || !lobby.Data.TryGetValue("relay", out rj)) throw new Exception("oda bilgisi eksik");
                DataObject md;
                mode = lobby.Data.TryGetValue("mod", out md) ? md.Value : Modes[0];
                JoinAllocation ja = await RelayService.Instance.JoinAllocationAsync(rj.Value);
                RelayServerData rd = new RelayServerData(ja, "dtls");
                StartDriver(ref rd);
                server = driver.Connect(rd.Endpoint);
                roomName = lobby.Name; roomCode = lobby.LobbyCode; maxPlayers = lobby.MaxPlayers;
                helloDone = false; meetHost = true; connectT = 15f;
                state = 3; quotaT = 60f;
                status = "Bağlanılıyor...";
                OnEnterRoom();
            }
            catch (Exception e)
            {
                string m = Short(e);
                if (m.ToLowerInvariant().Contains("password")) m = "Şifre yanlış.";
                else if (m.ToLowerInvariant().Contains("full")) m = "Oda dolu.";
                status = "Odaya girilemedi: " + m;
                Debug.LogWarning("oda gir: " + e);
                Cleanup();
            }
        }

        void StartDriver(ref RelayServerData rd)
        {
            NetworkSettings st = new NetworkSettings();
            st.WithRelayParameters(ref rd);
            driver = NetworkDriver.Create(st);
            rel = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            unrel = driver.CreatePipeline(typeof(UnreliableSequencedPipelineStage));
            driverOn = true;
        }

        void OnEnterRoom()
        {
            lastModsSent = ""; lastModelSent = "";
            chat.Clear();
            AddChat("Odaya girdin: " + roomName + "  (kod " + roomCode + ")");
            if (Game.I != null) Game.I.Message("ONLINE: " + roomName + "\nOda kodu: " + roomCode, 4f);
        }

        // ---------------------------------------------------------------- cik
        public async void Leave(string why = null)
        {
            Lobby l = lobby;
            bool host = IsHost;
            string pid = MyPid;
            if (host) { Broadcast(M_CLOSE, (ref DataStreamWriter w) => { }, true, -1); try { driver.ScheduleUpdate().Complete(); } catch { } }
            Cleanup();
            status = why ?? "Odadan çıktın.";
            if (!string.IsNullOrEmpty(why) && Game.I != null) Game.I.Message(why, 3.5f);
            try
            {
                if (l != null)
                {
                    if (host) await LobbyService.Instance.DeleteLobbyAsync(l.Id);
                    else await LobbyService.Instance.RemovePlayerAsync(l.Id, pid);
                }
            }
            catch (Exception e) { Debug.LogWarning("lobi cikis: " + e.Message); }
            await OnlineQuota.Flush();
        }

        void Cleanup()
        {
            if (driverOn)
            {
                try { driver.ScheduleUpdate().Complete(); } catch { }
                try { driver.Dispose(); } catch { }
            }
            driverOn = false;
            conns.Clear(); idConn.Clear();
            foreach (RemotePlayer r in remotes.Values) DestroyRemote(r);
            remotes.Clear();
            lobby = null;
            state = 0;
            roomName = roomCode = "";
        }

        // telefon arka plana gidince (kodu WhatsApp'tan atarken vb.) relay 10 sn sessizlikte baglantiyi dusurur.
        // oda sahibi geri donunce yeni relay baglantisi kurup lobideki katilma bilgisini yeniler.
        void OnApplicationPause(bool p)
        {
            if (p) { pausedAt = Time.realtimeSinceStartup; return; }
            float away = pausedAt < 0f ? 0f : Time.realtimeSinceStartup - pausedAt;
            pausedAt = -1f;
            if (away < 8f || !InRoom) return;
            if (IsHost) Rehost();
            else Leave("Oyun arka plandayken oda bağlantısı koptu. Tekrar katıl.");
        }

        async void Rehost()
        {
            if (rehosting || lobby == null) return;
            rehosting = true;
            status = "Oda bağlantısı yenileniyor...";
            try
            {
                if (driverOn) { try { driver.Dispose(); } catch { } driverOn = false; }
                conns.Clear(); idConn.Clear();
                foreach (RemotePlayer r in remotes.Values) DestroyRemote(r);
                remotes.Clear();
                Allocation alloc = await RelayService.Instance.CreateAllocationAsync(Mathf.Max(1, maxPlayers - 1));
                string join = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
                RelayServerData rd = new RelayServerData(alloc, "dtls");
                StartDriver(ref rd);
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0) throw new Exception("bağlantı noktası açılamadı");
                UpdateLobbyOptions uo = new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject> { { "relay", new DataObject(DataObject.VisibilityOptions.Member, join) } }
                };
                if (lobby != null) lobby = await LobbyService.Instance.UpdateLobbyAsync(lobby.Id, uo);
                state = 2; heartbeatT = 0f; relayChkT = 5f;
                status = "Oda kuruldu! Kod: " + roomCode;
                AddChat("Oda bağlantısı yenilendi. Diğerleri tekrar katılabilir.");
                lastModsSent = "";
            }
            catch (Exception e) { Debug.LogWarning("oda yenile: " + e); Leave("Oda bağlantısı koptu: " + Short(e)); }
            rehosting = false;
        }

        void OnDestroy() { if (driverOn) { try { driver.Dispose(); } catch { } driverOn = false; } }
        void OnApplicationQuit() { if (InRoom) Leave(); }

        // ---------------------------------------------------------------- mesaj yardimcilari
        static void WStr(ref DataStreamWriter w, string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            int n = Mathf.Min(b.Length, 900);
            w.WriteUShort((ushort)n);
            for (int i = 0; i < n; i++) w.WriteByte(b[i]);
        }

        static string RStr(ref DataStreamReader r)
        {
            int n = r.ReadUShort();
            byte[] b = new byte[n];
            for (int i = 0; i < n; i++) b[i] = r.ReadByte();
            return Encoding.UTF8.GetString(b);
        }

        delegate void Writer(ref DataStreamWriter w);

        void Send(NetworkConnection c, byte type, Writer f, bool reliable)
        {
            if (!driverOn || !c.IsCreated) return;
            DataStreamWriter w;
            if (driver.BeginSend(reliable ? rel : unrel, c, out w) != 0) return;
            w.WriteByte(type);
            f(ref w);
            driver.EndSend(w);
        }

        void Broadcast(byte type, Writer f, bool reliable, int except)
        {
            foreach (KeyValuePair<int, NetworkConnection> kv in idConn)
                if (kv.Key != except) Send(kv.Value, type, f, reliable);
        }

        void ToHostOrAll(byte type, Writer f, bool reliable)
        {
            if (IsHost) Broadcast(type, f, reliable, -1);
            else if (state == 3) Send(server, type, f, reliable);
        }

        // ---------------------------------------------------------------- dongu
        void Update()
        {
            if (!driverOn) return;
            float dt = Time.unscaledDeltaTime;
            driver.ScheduleUpdate().Complete();
            if (IsHost)
            {
                NetworkConnection c;
                while ((c = driver.Accept()) != default(NetworkConnection)) conns.Add(c);
            }
            NetworkConnection con;
            DataStreamReader rd;
            NetworkEvent.Type ev;
            while ((ev = driver.PopEvent(out con, out rd)) != NetworkEvent.Type.Empty)
            {
                if (ev == NetworkEvent.Type.Connect && state == 3)
                {
                    Send(server, M_HELLO, (ref DataStreamWriter w) => { WStr(ref w, MyName); w.WriteByte((byte)(MyFounder ? 1 : 0)); WStr(ref w, MyPid); }, true);
                    status = "Odaya bağlandın: " + roomName;
                }
                else if (ev == NetworkEvent.Type.Data) Handle(con, ref rd);
                else if (ev == NetworkEvent.Type.Disconnect)
                {
                    if (IsHost) DropConn(con);
                    else { Leave("Oda kapandı ya da bağlantı koptu."); return; }
                }
            }
            if (!driverOn) return;
            // relay baglantisi gecersizlestiyse (uzun duraklama vb.) toparla
            relayChkT -= dt;
            if (relayChkT <= 0f && !rehosting)
            {
                relayChkT = 2f;
                if (driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid)
                {
                    if (IsHost) { Rehost(); return; }
                    Leave("Oda bağlantısı koptu. Odayı yenileyip tekrar katıl."); return;
                }
            }
            // oda sahibine baglanamazsa bekleyip durma
            if (state == 3 && !helloDone)
            {
                connectT -= dt;
                if (connectT <= 0f) { Leave("Oda sahibine bağlanılamadı. Oda kapanmış ya da sahibi oyundan çıkmış olabilir, odaları YENİLE."); return; }
            }
            // kendi durumunu gonder (saniyede 12)
            sendT -= dt;
            if (sendT <= 0f) { sendT = 1f / 12f; SendState(); }
            modsT -= dt;
            if (modsT <= 0f) { modsT = 1f; SendModsIfChanged(); }
            if (IsHost && lobby != null)
            {
                heartbeatT -= dt;
                if (heartbeatT <= 0f) { heartbeatT = 15f; Heartbeat(); }
            }
            quotaT -= dt;
            if (quotaT <= 0f) { quotaT = 60f; QuotaTick(); }
            for (int i = chat.Count - 1; i >= 0; i--) if (Time.unscaledTime - chat[i].Key > 12f) chat.RemoveAt(i);
        }

        async void Heartbeat()
        {
            try { if (lobby != null) await LobbyService.Instance.SendHeartbeatPingAsync(lobby.Id); }
            catch (Exception e) { Debug.LogWarning("lobi heartbeat: " + e.Message); }
        }

        async void QuotaTick()
        {
            string r = await OnlineQuota.Tick(60f);
            if (r != null && InRoom) Leave(r);
        }

        void DropConn(NetworkConnection c)
        {
            int id = -1;
            foreach (KeyValuePair<int, NetworkConnection> kv in idConn) if (kv.Value == c) { id = kv.Key; break; }
            conns.Remove(c);
            if (id < 0) return;
            idConn.Remove(id);
            RemotePlayer r;
            if (remotes.TryGetValue(id, out r)) { AddChat(r.name + " ayrıldı."); DestroyRemote(r); remotes.Remove(id); }
            int lid = id;
            Broadcast(M_LEAVE, (ref DataStreamWriter w) => w.WriteInt(lid), true, -1);
        }

        void SendState()
        {
            Game g = Game.I;
            if (g == null || g.player == null) return;
            bool car = g.inCar && g.car != null;
            Transform t = car ? g.car.transform : g.player.transform;
            Vector3 p = t.position;
            Quaternion q = t.rotation;
            Vector3 v = car && g.car.rb != null ? g.car.rb.velocity : Vector3.zero;
            float spd = car ? 0f : (g.player.body != null ? g.player.body.speed : 0f);
            int id = myId;
            Writer f = (ref DataStreamWriter w) =>
            {
                w.WriteInt(id);
                w.WriteByte((byte)(car ? 1 : 0));
                w.WriteFloat(p.x); w.WriteFloat(p.y); w.WriteFloat(p.z);
                w.WriteFloat(q.x); w.WriteFloat(q.y); w.WriteFloat(q.z); w.WriteFloat(q.w);
                w.WriteFloat(v.x); w.WriteFloat(v.y); w.WriteFloat(v.z);
                w.WriteFloat(spd);
            };
            ToHostOrAll(M_STATE, f, false);
        }

        void SendModsIfChanged()
        {
            Game g = Game.I;
            if (g == null) return;
            string model = g.inCar && g.car != null && g.car.def != null ? g.car.def.model : "";
            string mods = model != "" && g.car.owned ? PlayerPrefs.GetString("mod_" + model, "") : "";
            if (model == lastModelSent && mods == lastModsSent) return;
            lastModelSent = model; lastModsSent = mods;
            int id = myId;
            ToHostOrAll(M_MODS, (ref DataStreamWriter w) => { w.WriteInt(id); WStr(ref w, model); WStr(ref w, mods); }, true);
        }

        void ResendAllInfoTo(NetworkConnection c)
        {
            // yeni gelene: odadaki herkesin adi ve araba modifiyesi
            string hn = MyName; bool hf = MyFounder;
            Send(c, M_INFO, (ref DataStreamWriter w) => { w.WriteInt(0); WStr(ref w, hn); w.WriteByte((byte)(hf ? 1 : 0)); }, true);
            string hm = lastModelSent, hmo = lastModsSent;
            Send(c, M_MODS, (ref DataStreamWriter w) => { w.WriteInt(0); WStr(ref w, hm); WStr(ref w, hmo); }, true);
            foreach (RemotePlayer r in remotes.Values)
            {
                int rid = r.id; string rn = r.name, rmo = r.model, rmd = r.mods; bool rf = r.founder;
                Send(c, M_INFO, (ref DataStreamWriter w) => { w.WriteInt(rid); WStr(ref w, rn); w.WriteByte((byte)(rf ? 1 : 0)); }, true);
                Send(c, M_MODS, (ref DataStreamWriter w) => { w.WriteInt(rid); WStr(ref w, rmo); WStr(ref w, rmd); }, true);
            }
        }

        RemotePlayer Get(int id)
        {
            RemotePlayer r;
            if (!remotes.TryGetValue(id, out r)) { r = new RemotePlayer { id = id }; remotes[id] = r; }
            return r;
        }

        void Handle(NetworkConnection con, ref DataStreamReader rd)
        {
            byte type = rd.ReadByte();
            switch (type)
            {
                case M_HELLO:
                    {
                        if (!IsHost) return;
                        string nm = RStr(ref rd); bool fo = rd.ReadByte() == 1; string pid = RStr(ref rd);
                        if (banned.Contains(pid)) { Send(con, M_KICK, (ref DataStreamWriter w) => WStr(ref w, "Bu odadan atıldın."), true); return; }
                        if (!string.IsNullOrEmpty(OnlyName) && nm != OnlyName) { Send(con, M_KICK, (ref DataStreamWriter w) => WStr(ref w, "Bu test sunucusu özel, giremezsin."), true); if (lobby != null && !string.IsNullOrEmpty(pid)) RemoveFromLobby(pid); return; }
                        int id = nextId++;
                        idConn[id] = con;
                        RemotePlayer r = Get(id);
                        r.name = nm; r.founder = fo; r.pid = pid;
                        string md = mode;
                        Send(con, M_WELCOME, (ref DataStreamWriter w) => { w.WriteInt(id); WStr(ref w, md); }, true);
                        ResendAllInfoTo(con);
                        Broadcast(M_INFO, (ref DataStreamWriter w) => { w.WriteInt(id); WStr(ref w, nm); w.WriteByte((byte)(fo ? 1 : 0)); }, true, id);
                        AddChat(nm + (fo ? " ★" : "") + " odaya katıldı.");
                        lastModsSent = "";   // yeni gelen bizim arabamizi da gorsun
                        break;
                    }
                case M_WELCOME:
                    myId = rd.ReadInt(); mode = RStr(ref rd); helloDone = true; lastModsSent = ""; lastModelSent = "~";
                    status = "Odadasın: " + roomName;
                    if (Game.I != null) Game.I.Message("Odaya bağlandın! Oda sahibinin yanına gidiliyor...", 3f);
                    break;
                case M_INFO:
                    {
                        int id = rd.ReadInt(); string nm = RStr(ref rd); bool fo = rd.ReadByte() == 1;
                        if (id == myId && !IsHost) return;
                        RemotePlayer r = Get(id);
                        bool fresh = string.IsNullOrEmpty(r.name);
                        r.name = nm; r.founder = fo;
                        if (fresh && helloDone) AddChat(nm + (fo ? " ★" : "") + " odada.");
                        break;
                    }
                case M_STATE:
                    {
                        int id = rd.ReadInt();
                        bool car = rd.ReadByte() == 1;
                        Vector3 p = new Vector3(rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat());
                        Quaternion q = new Quaternion(rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat());
                        Vector3 v = new Vector3(rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat());
                        float spd = rd.ReadFloat();
                        if (IsHost) { id = IdOf(con); if (id < 0) return; }
                        if (id == myId) return;
                        RemotePlayer r = Get(id);
                        r.inCar = car; r.pos = p; r.rot = q; r.vel = v; r.speed = spd; r.lastT = Time.unscaledTime;
                        if (IsHost)
                        {
                            int rid = id;
                            Broadcast(M_STATE, (ref DataStreamWriter w) =>
                            {
                                w.WriteInt(rid); w.WriteByte((byte)(car ? 1 : 0));
                                w.WriteFloat(p.x); w.WriteFloat(p.y); w.WriteFloat(p.z);
                                w.WriteFloat(q.x); w.WriteFloat(q.y); w.WriteFloat(q.z); w.WriteFloat(q.w);
                                w.WriteFloat(v.x); w.WriteFloat(v.y); w.WriteFloat(v.z); w.WriteFloat(spd);
                            }, false, id);
                        }
                        break;
                    }
                case M_MODS:
                    {
                        int id = rd.ReadInt(); string model = RStr(ref rd); string mods = RStr(ref rd);
                        if (IsHost) { id = IdOf(con); if (id < 0) return; }
                        if (id == myId && !IsHost) return;
                        RemotePlayer r = Get(id);
                        r.model = model; r.mods = mods;
                        if (IsHost) { int rid = id; Broadcast(M_MODS, (ref DataStreamWriter w) => { w.WriteInt(rid); WStr(ref w, model); WStr(ref w, mods); }, true, id); }
                        break;
                    }
                case M_RACE:
                    {
                        if (IsHost) return;
                        int n = rd.ReadByte();
                        int idx = 0;
                        for (int i = 0; i < n; i++) { int pid = rd.ReadInt(); if (pid == myId) idx = i; }
                        if (Race.I != null) Race.I.Begin(true, idx);
                        AddChat("🏁 Yarış başlıyor! Ceyo Ring, " + Race.Laps + " tur.");
                        break;
                    }
                case M_RFIN:
                    {
                        if (IsHost)
                        {
                            float t = rd.ReadFloat();
                            int id = IdOf(con); if (id < 0) return;
                            RemotePlayer r;
                            string nm = remotes.TryGetValue(id, out r) ? r.name : "?";
                            BroadcastFinish(id, nm, t);
                        }
                        else
                        {
                            int id = rd.ReadInt(); string nm = RStr(ref rd); float t = rd.ReadFloat();
                            if (Race.I != null) Race.I.AddResult(nm, t);
                        }
                        break;
                    }
                case M_CHAT:
                    {
                        int id = rd.ReadInt(); string text = RStr(ref rd);
                        if (IsHost) { id = IdOf(con); if (id < 0) return; }
                        RemotePlayer r;
                        string who = remotes.TryGetValue(id, out r) ? r.name : "?";
                        AddChat(who + ": " + text);
                        if (OnChatMsg != null) OnChatMsg(who, text);
                        if (IsHost) { int rid = id; Broadcast(M_CHAT, (ref DataStreamWriter w) => { w.WriteInt(rid); WStr(ref w, text); }, true, id); }
                        break;
                    }
                case M_KICK:
                    {
                        string why = RStr(ref rd);
                        Leave(why);
                        break;
                    }
                case M_CLOSE:
                    if (!IsHost) Leave("Oda sahibi odayı kapattı.");
                    return;
                case M_LEAVE:
                    {
                        if (IsHost) return;
                        int id = rd.ReadInt();
                        RemotePlayer r;
                        if (remotes.TryGetValue(id, out r)) { AddChat(r.name + " ayrıldı."); DestroyRemote(r); remotes.Remove(id); }
                        break;
                    }
                case M_KICKREQ:
                    {
                        if (!IsHost) return;
                        int target = rd.ReadInt();
                        RemotePlayer from;
                        int fid = IdOf(con);
                        if (fid >= 0 && remotes.TryGetValue(fid, out from) && from.founder) Kick(target);
                        break;
                    }
                case M_GIVE:
                    {
                        int target = rd.ReadInt(); int amount = rd.ReadInt();
                        if (IsHost)
                        {
                            int fid = IdOf(con);
                            RemotePlayer from;
                            if (fid < 0 || !remotes.TryGetValue(fid, out from) || !from.founder) return;
                            if (target == 0) { Receive(amount, from.name); return; }
                            NetworkConnection tc;
                            string fn = from.name;
                            if (idConn.TryGetValue(target, out tc)) Send(tc, M_GIVE, (ref DataStreamWriter w) => { w.WriteInt(-1); w.WriteInt(amount); WStr(ref w, fn); }, true);
                        }
                        else
                        {
                            string fn = RStr(ref rd);
                            Receive(amount, fn);
                        }
                        break;
                    }
            }
        }

        int IdOf(NetworkConnection c)
        {
            foreach (KeyValuePair<int, NetworkConnection> kv in idConn) if (kv.Value == c) return kv.Key;
            return -1;
        }

        void Receive(int amount, string from)
        {
            amount = Mathf.Clamp(amount, 0, 10000000);
            if (Game.I == null || amount <= 0) return;
            Game.I.AddMoney(amount);
            Game.I.Big("+" + Util.Money(amount), new Color(1f, 0.85f, 0.25f), 2.5f);
            AddChat("★ " + from + " sana " + Util.Money(amount) + " gönderdi!");
        }

        public static System.Action<string> OnChat;
        public static System.Action<string, string> OnChatMsg;   // (kim, mesaj) — bot beyni icin
        public static string OnlyName;                           // doluysa (test sunucusu) sadece bu kullanici girebilir

        // Unity Lobby en az 8 karakter sifre ister; kisa sifreler (ör. 4 haneli) icerde uzatilir
        static string LobbyPass(string p)
        {
            if (string.IsNullOrEmpty(p)) return p;
            p = p.Trim();
            return p.Length >= 8 ? p : "ceyo-" + p + "-oda";
        }

        public void AddChat(string s)
        {
            if (OnChat != null) OnChat(s);
            chat.Add(new KeyValuePair<float, string>(Time.unscaledTime, s));
            while (chat.Count > 40) chat.RemoveAt(0);
        }

        // ---------------------------------------------------------------- oyuncu islemleri
        // ---------------------------------------------------------------- online yaris
        /// <summary>Oda sahibi: odadaki herkesi pistte izgaraya dizip yarisi baslatir.</summary>
        public void StartRace()
        {
            if (!IsHost || Race.I == null) return;
            List<int> ids = new List<int> { 0 };
            foreach (int id in idConn.Keys) ids.Add(id);
            if (ids.Count > City.trackGrid.Count) ids.RemoveRange(City.trackGrid.Count, ids.Count - City.trackGrid.Count);
            Broadcast(M_RACE, (ref DataStreamWriter w) => { w.WriteByte((byte)ids.Count); foreach (int i in ids) w.WriteInt(i); }, true, -1);
            AddChat("🏁 Yarış başlıyor! Ceyo Ring, " + Race.Laps + " tur.");
            Race.I.Begin(true, 0);
        }

        public void RaceFinished(float t)
        {
            if (!InRoom) { if (Race.I != null) Race.I.AddResult(MyName, t); return; }
            if (IsHost) BroadcastFinish(0, MyName, t);
            else Send(server, M_RFIN, (ref DataStreamWriter w) => w.WriteFloat(t), true);
        }

        void BroadcastFinish(int id, string nm, float t)
        {
            Broadcast(M_RFIN, (ref DataStreamWriter w) => { w.WriteInt(id); WStr(ref w, nm); w.WriteFloat(t); }, true, -1);
            if (Race.I != null) Race.I.AddResult(nm, t);
        }

        public void Say(string text)
        {
            if (!InRoom || string.IsNullOrEmpty(text)) return;
            int id = myId;
            AddChat(MyName + ": " + text);
            ToHostOrAll(M_CHAT, (ref DataStreamWriter w) => { w.WriteInt(id); WStr(ref w, text); }, true);
        }

        public bool CanKick(RemotePlayer r) { return r != null && (IsHost || MyFounder) && !(r.founder && !MyFounder); }

        public void Kick(int id)
        {
            if (IsHost)
            {
                NetworkConnection c;
                RemotePlayer r;
                if (remotes.TryGetValue(id, out r)) { if (!string.IsNullOrEmpty(r.pid)) banned.Add(r.pid); AddChat(r.name + " odadan atıldı."); }
                if (idConn.TryGetValue(id, out c))
                {
                    Send(c, M_KICK, (ref DataStreamWriter w) => WStr(ref w, "Odadan atıldın."), true);
                    driver.ScheduleUpdate().Complete();
                    driver.Disconnect(c);
                    DropConn(c);
                }
                if (lobby != null && r != null && !string.IsNullOrEmpty(r.pid)) RemoveFromLobby(r.pid);
            }
            else if (MyFounder) Send(server, M_KICKREQ, (ref DataStreamWriter w) => w.WriteInt(id), true);
        }

        async void RemoveFromLobby(string pid)
        {
            try { await LobbyService.Instance.RemovePlayerAsync(lobby.Id, pid); } catch (Exception e) { Debug.LogWarning("lobi at: " + e.Message); }
        }

        public void Give(int id, int amount)
        {
            if (!MyFounder || !InRoom) return;
            if (IsHost)
            {
                NetworkConnection c;
                string fn = MyName;
                if (idConn.TryGetValue(id, out c)) Send(c, M_GIVE, (ref DataStreamWriter w) => { w.WriteInt(-1); w.WriteInt(amount); WStr(ref w, fn); }, true);
            }
            else Send(server, M_GIVE, (ref DataStreamWriter w) => { w.WriteInt(id); w.WriteInt(amount); }, true);
            RemotePlayer r;
            if (remotes.TryGetValue(id, out r)) AddChat(r.name + " oyuncusuna " + Util.Money(amount) + " gönderdin.");
        }

        // ---------------------------------------------------------------- uzaktaki oyuncularin gorunumu
        void LateUpdate()
        {
            if (!InRoom) return;
            float dt = Time.deltaTime;
            if (meetHost && helloDone)
            {
                RemotePlayer h;
                if (remotes.TryGetValue(0, out h) && h.lastT > 0f) { meetHost = false; GoTo(h); }
            }
            foreach (RemotePlayer r in remotes.Values)
            {
                if (r.lastT <= 0f) continue;
                // gecikmeyi kapatmak icin hiza gore hafif ileri tahmin
                float age = Mathf.Min(Time.unscaledTime - r.lastT, 0.25f);
                Vector3 target = r.pos + r.vel * age;
                if (!r.placed || (r.drawPos - target).sqrMagnitude > 400f) { r.drawPos = target; r.drawRot = r.rot; r.placed = true; }
                float k = 1f - Mathf.Exp(-dt * 12f);
                r.drawPos = Vector3.Lerp(r.drawPos, target, k);
                r.drawRot = Quaternion.Slerp(r.drawRot, r.rot, k);
                if (r.inCar && !string.IsNullOrEmpty(r.model))
                {
                    if (r.car == null || r.carModel != r.model)
                    {
                        try { MakeCar(r); } catch (Exception e) { Debug.LogWarning("online araba: " + e); r.carModel = r.model; }
                    }
                    if (r.car != null)
                    {
                        if (r.carMods != r.mods) ApplyMods(r);
                        r.car.transform.SetPositionAndRotation(r.drawPos, r.drawRot);
                    }
                    if (r.avatar != null) r.avatar.SetActive(false);
                }
                else
                {
                    if (r.car != null) { Destroy(r.car.gameObject); r.car = null; r.carModel = ""; }
                    if (r.avatar == null) MakeAvatar(r);
                    r.avatar.SetActive(true);
                    r.avatar.transform.SetPositionAndRotation(r.drawPos, Quaternion.Euler(0f, r.drawRot.eulerAngles.y, 0f));
                    if (r.body != null) r.body.speed = r.speed;
                }
            }
        }

        void MakeCar(RemotePlayer r)
        {
            if (r.car != null) Destroy(r.car.gameObject);
            r.car = null; r.carMods = "";
            CarDef d = CarLib.Find(r.model);
            if (d == null) return;
            Vehicle v = CarLib.Spawn(d, r.drawPos, r.drawRot.eulerAngles.y);
            v.name = "online_" + r.name;
            v.rb.isKinematic = true;
            v.rb.interpolation = RigidbodyInterpolation.None;
            v.lodPinned = true;
            LODGroup lg = v.GetComponent<LODGroup>();
            if (lg != null) lg.ForceLOD(0);
            r.car = v;
            r.carModel = r.model;
        }

        void ApplyMods(RemotePlayer r)
        {
            r.carMods = r.mods;
            if (r.car == null) return;
            ModData m = null;
            if (!string.IsNullOrEmpty(r.mods)) { try { m = JsonUtility.FromJson<ModData>(r.mods); } catch { m = null; } }
            try { CarMods.Apply(r.car, m ?? new ModData()); }
            catch (Exception e) { Debug.LogWarning("online mod: " + e); }
        }

        void MakeAvatar(RemotePlayer r)
        {
            GameObject go = new GameObject("online_oyuncu_" + r.name);
            go.transform.position = r.drawPos;
            CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.9f, 0f); cc.height = 1.8f; cc.radius = 0.3f;
            r.body = Person.Create(go.transform, new System.Random(r.id * 31 + 7), "player");
            r.avatar = go;
        }

        void DestroyRemote(RemotePlayer r)
        {
            if (r.car != null) Destroy(r.car.gameObject);
            if (r.avatar != null) Destroy(r.avatar);
            r.car = null; r.avatar = null;
        }

        /// <summary>Hud icin: isim etiketleri (dunya konumu).</summary>
        // bir oyuncunun yanina isinlan (arabadaysan arabayla)
        public void GoTo(RemotePlayer r)
        {
            Game g = Game.I;
            if (g == null || g.player == null || r == null || r.lastT <= 0f) return;
            Vector3 f = Util.Flat(r.rot * Vector3.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            f.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, f);
            bool car = g.inCar && g.car != null;
            float back = car ? 9f : 3f;
            Vector3[] tries = { r.pos - f * back, r.pos + right * 4f - f * 6f, r.pos - right * 4f - f * 6f, r.pos + f * back, r.pos - f * 15f };
            Vector3 p = tries[0];
            foreach (Vector3 c in tries) if (Util.Free(c, car ? 2.4f : 0.8f)) { p = c; break; }
            if (car)
            {
                g.car.transform.SetPositionAndRotation(p + Vector3.up * 1.2f, Quaternion.LookRotation(f));
                if (g.car.rb != null) { g.car.rb.velocity = Vector3.zero; g.car.rb.angularVelocity = Vector3.zero; }
            }
            else g.player.Teleport(p + Vector3.up * 0.3f, Quaternion.LookRotation(f).eulerAngles.y);
            sendT = 0f;
        }

        public Vector3 TagPos(RemotePlayer r)
        {
            if (r.inCar && r.car != null) return r.car.transform.position + Vector3.up * (r.car.roofY + 0.6f);
            return r.drawPos + Vector3.up * 2.15f;
        }
    }

    /// <summary>
    /// Online sure siniri: hesap basina 1,5 saat oyna, sonra 8 saat bekle. Saat sunucudan (Cloud Save kayit zamani) alinir,
    /// telefonun saatini degistirmek ise yaramaz. Kurucu sinirsiz.
    /// </summary>
    public static class OnlineQuota
    {
        public const float Limit = 5400f;           // 1,5 saat
        public const long Wait = 8 * 3600;          // 8 saat
        [Serializable] class Data { public float used; public long lockUntil; }
        static Data data;
        static long serverNow;
        static float serverAt;
        static float pending;

        public static float Remaining { get { return data == null ? Limit : Mathf.Max(0f, Limit - data.used - pending); } }
        public static bool Unlimited { get { return TourBot.Active || (Account.I != null && Account.I.IsFounder && !Account.testFounder); } }
        public static long Now { get { return serverNow + (long)(Time.realtimeSinceStartup - serverAt); } }

        static async Task Sync()
        {
            var cs = CloudSaveService.Instance.Data.Player;
            await cs.SaveAsync(new Dictionary<string, object> { { "saat", UnityEngine.Random.Range(0, 1000000) } });
            Dictionary<string, Unity.Services.CloudSave.Models.Item> r = await cs.LoadAsync(new HashSet<string> { "saat", "online_sure" });
            Unity.Services.CloudSave.Models.Item it;
            if (r.TryGetValue("saat", out it) && it.Modified.HasValue)
            {
                serverNow = new DateTimeOffset(DateTime.SpecifyKind(it.Modified.Value, DateTimeKind.Utc)).ToUnixTimeSeconds();
                serverAt = Time.realtimeSinceStartup;
            }
            data = new Data();
            if (r.TryGetValue("online_sure", out it)) { try { data = JsonUtility.FromJson<Data>(it.Value.GetAs<string>()) ?? new Data(); } catch { data = new Data(); } }
        }

        static async Task Store()
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { "online_sure", JsonUtility.ToJson(data) } });
        }

        public static string WaitText(long sec)
        {
            sec = Math.Max(0, sec);
            long h = sec / 3600, m = (sec % 3600) / 60;
            return h > 0 ? h + " saat " + m + " dk" : m + " dk";
        }

        /// <summary>Odaya girmeden: null = girebilir, degilse sebep.</summary>
        public static async Task<string> Check()
        {
            if (Unlimited) return null;
            try
            {
                await Sync();
                if (data.lockUntil > 0 && Now < data.lockUntil) return "Online süren doldu. " + WaitText(data.lockUntil - Now) + " sonra tekrar oynayabilirsin.";
                if (data.lockUntil > 0 && Now >= data.lockUntil) { data.used = 0f; data.lockUntil = 0; await Store(); }
                if (data.used >= Limit) { data.lockUntil = Now + Wait; await Store(); return "Online süren doldu. 8 saat sonra tekrar oynayabilirsin."; }
                return null;
            }
            catch (Exception e) { Debug.LogWarning("online sure: " + e.Message); return "Online süre bilgisi alınamadı, internetini kontrol et."; }
        }

        /// <summary>Odadayken her dakika: sure ekle; dolduysa sebep doner (odadan cikilir).</summary>
        public static async Task<string> Tick(float sec)
        {
            if (Unlimited || data == null) return null;
            pending += sec;
            data.used += pending;
            pending = 0f;
            string res = null;
            if (data.used >= Limit)
            {
                data.lockUntil = Now + Wait;
                res = "Online süren doldu (1,5 saat). 8 saat sonra tekrar oynayabilirsin.";
            }
            try { await Store(); } catch (Exception e) { Debug.LogWarning("online sure kayit: " + e.Message); }
            return res;
        }

        public static async Task Flush()
        {
            if (Unlimited || data == null) return;
            try { await Store(); } catch { }
        }
    }
}
