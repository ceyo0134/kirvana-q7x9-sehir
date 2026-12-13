using Unity.Collections;
using Unity.Networking.Transport;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Online gocuk esitleme: kendi arabanin carpmalari (arabanin kendi koordinatinda) digerlerine gider, herkes ayni gocugu gorur.</summary>
    public partial class Online
    {
        public void SendDent(Vector3 lp, Vector3 ln, float s)
        {
            if (!InRoom) return;
            if (IsHost)
            {
                int me = myId;
                Broadcast(M_DENT, (ref DataStreamWriter w) => { w.WriteInt(me); WDent(ref w, lp, ln, s); }, true, -1);
            }
            else Send(server, M_DENT, (ref DataStreamWriter w) => WDent(ref w, lp, ln, s), true);
        }

        static void WDent(ref DataStreamWriter w, Vector3 lp, Vector3 ln, float s)
        {
            w.WriteFloat(lp.x); w.WriteFloat(lp.y); w.WriteFloat(lp.z);
            w.WriteFloat(ln.x); w.WriteFloat(ln.y); w.WriteFloat(ln.z);
            w.WriteFloat(s);
        }

        void HandleDent(NetworkConnection con, ref DataStreamReader rd)
        {
            int id;
            if (IsHost) id = IdOf(con);
            else id = rd.ReadInt();
            Vector3 lp = new Vector3(rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat());
            Vector3 ln = new Vector3(rd.ReadFloat(), rd.ReadFloat(), rd.ReadFloat());
            float s = rd.ReadFloat();
            if (id < 0) return;
            if (IsHost) Broadcast(M_DENT, (ref DataStreamWriter w) => { w.WriteInt(id); WDent(ref w, lp, ln, s); }, true, id);
            if (id == myId) return;
            RemotePlayer r;
            if (!remotes.TryGetValue(id, out r) || r.car == null) return;
            if (s < 0f) { CarDents.Repair(r.car, false); return; }
            CarDents d = r.car.GetComponent<CarDents>();
            if (d == null) d = r.car.gameObject.AddComponent<CarDents>();
            d.Apply(lp, ln, Mathf.Clamp(s, 0f, 40f));
        }
    }
}
