using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oda icinde telefon mesajlari (SMS, arama sinyali, Cenox, fotograf parcasi): hedef oyuncuya ev sahibi uzerinden gider.</summary>
    public partial class Online
    {
        const byte M_ZIP = 19;

        int IdOfPid(string pid)
        {
            foreach (RemotePlayer r in remotes.Values) if (r.pid == pid) return r.id;
            return -1;
        }

        /// <summary>Odadaki bir oyuncuya mesaj. Oyuncu odada degilse false.</summary>
        public bool SendZip(string toPid, string json)
        {
            if (!InRoom || string.IsNullOrEmpty(toPid)) return false;
            int to = IdOfPid(toPid);
            if (to < 0) return false;
            if (json.Length > 3600) return false;
            int me = myId;
            if (IsHost)
            {
                NetworkConnection c;
                if (!idConn.TryGetValue(to, out c)) return false;
                Send(c, M_ZIP, (ref DataStreamWriter w) => { w.WriteInt(me); w.WriteInt(to); WStr(ref w, json); }, true);
            }
            else Send(server, M_ZIP, (ref DataStreamWriter w) => { w.WriteInt(me); w.WriteInt(to); WStr(ref w, json); }, true);
            return true;
        }

        void HandleZip(NetworkConnection con, ref DataStreamReader rd)
        {
            int from = rd.ReadInt(), to = rd.ReadInt();
            string json = RStr(ref rd);
            if (IsHost)
            {
                from = IdOf(con);
                if (from < 0) return;
                if (to != myId)
                {
                    NetworkConnection c;
                    if (idConn.TryGetValue(to, out c)) { int f2 = from; Send(c, M_ZIP, (ref DataStreamWriter w) => { w.WriteInt(f2); w.WriteInt(to); WStr(ref w, json); }, true); }
                    return;
                }
            }
            else if (to != myId) return;
            ZMsg m;
            try { m = JsonUtility.FromJson<ZMsg>(json); } catch { return; }
            if (m == null) return;
            // gonderen kimligi: oda listesinden (kendi beyanina guvenilmez)
            RemotePlayer r;
            if (remotes.TryGetValue(from, out r)) { m.from = r.pid; m.name = r.name; }
            else if (from != hostIdForZip) return;
            Arkadas.FromRoom(m);
        }

        int hostIdForZip { get { return 0; } }
    }
}
