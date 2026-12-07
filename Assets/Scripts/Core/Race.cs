using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Ceyo Ring pist yarisi: tek basina tur zamani ya da online odada arkadaslarla yaris.</summary>
    public class Race : MonoBehaviour
    {
        public static Race I;
        public const int Laps = 2;
        public int state;            // 0 yok, 1 geri sayim, 2 yarista, 3 bitti (sonuc ekrani)
        public bool online;
        public int lap, cp, slot;
        public float countT, raceT, doneT, myTime;
        public readonly List<KeyValuePair<string, float>> results = new List<KeyValuePair<string, float>>();
        GameObject marker;
        Vector3 gridPos;
        float offCarT;

        public bool Active { get { return state == 1 || state == 2; } }
        public static bool NearStart(Vector3 p) { return City.track != null && Util.FlatDist(p, new Vector3(-150f, 0f, -800f)) < 70f; }
        public static float Best { get { return PlayerPrefs.GetFloat("pist_rekor", 0f); } }

        void Awake() { I = this; }

        /// <summary>Yarisi baslat: arabayi izgaradaki yerine koy, 3 sn geri say.</summary>
        public void Begin(bool isOnline, int gridSlot)
        {
            Game g = Game.I;
            if (g == null || City.track == null || City.trackGrid.Count == 0) return;
            if (g.state != GameState.Playing) g.SetState(GameState.Playing);
            if (Missions.I != null && Missions.I.Busy) Missions.I.Abort();
            online = isOnline;
            slot = Mathf.Clamp(gridSlot, 0, City.trackGrid.Count - 1);
            // baska bir oyuncunun arabasi bu yerdeyse bos olan siradakine gec (ic ice dogmasin)
            for (int k = 0; k < City.trackGrid.Count; k++)
            {
                Vector3 c = City.trackGrid[(slot + k) % City.trackGrid.Count];
                bool busy = false;
                if (isOnline && Online.I != null)
                    foreach (RemotePlayer r in Online.I.remotes.Values)
                        if (r.car != null && Util.FlatDist(r.car.transform.position, c) < 4f) { busy = true; break; }
                if (!busy) { slot = (slot + k) % City.trackGrid.Count; break; }
            }
            gridPos = City.trackGrid[slot];
            if (!g.inCar || g.car == null || g.car.exploded)
            {
                // yaya isen garajdaki arabanla basla
                if (g.inCar) g.ExitCar(true);
                CarDef d = null;
                foreach (CarDef c in CarLib.Heroes) if (d == null && Shops.Owned(c.model)) d = c;
                if (d == null) d = CarLib.Starter;
                Vehicle v = CarLib.Spawn(d, gridPos, 90f);
                v.owned = Shops.Owned(d.model);
                if (v.owned) CarMods.ApplySaved(v);
                g.EnterCar(v);
            }
            g.car.health = 1000f;
            g.car.engineOn = true;
            Place(g.car);
            if (g.rig != null) g.rig.SnapBehind();
            lap = 0; cp = 0; raceT = 0f; myTime = 0f; offCarT = 0f;
            results.Clear();
            countT = 3.99f;
            state = 1;
            ShowMarker();
            if (Wanted.I != null) Wanted.I.Clear();
            g.Big(online ? "ONLINE YARIŞ" : "PİST YARIŞI", new Color(1f, 0.85f, 0.2f), 1.6f);
        }

        void Place(Vehicle v)
        {
            v.Teleport(new Vector3(gridPos.x, 0.45f, gridPos.z), Quaternion.LookRotation(City.trackDir));
        }

        public void Stop(string why)
        {
            if (state == 0) return;
            state = 0;
            if (marker != null) marker.SetActive(false);
            if (!string.IsNullOrEmpty(why) && Game.I != null) Game.I.Message(why, 2.5f);
        }

        void ShowMarker()
        {
            if (marker == null)
            {
                marker = new GameObject("yaris_kapi");
                Material m = Mats.Fade(new Color(1f, 0.85f, 0.15f, 0.35f));
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject post = Prims.Part(PrimitiveType.Cylinder, marker.transform, new Vector3(s * 10f, 4f, 0f), new Vector3(0.9f, 4f, 0.9f), m);
                    post.name = "direk";
                }
                Prims.Part(PrimitiveType.Cube, marker.transform, new Vector3(0f, 8.3f, 0f), new Vector3(21f, 0.8f, 0.6f), m);
            }
            marker.SetActive(true);
            MoveMarker();
        }

        void MoveMarker()
        {
            if (marker == null || City.trackCps.Count == 0) return;
            List<Vector3> tp = City.track.pts;
            Vector3 c = City.trackCps[cp];
            // pist yonune dik
            int bi = 0; float bd = 1e9f;
            for (int i = 0; i < tp.Count; i++) { float d = (tp[i] - c).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
            Vector3 f = Util.Flat(tp[(bi + 1) % tp.Count] - tp[(bi - 1 + tp.Count) % tp.Count]).normalized;
            marker.transform.SetPositionAndRotation(c, Quaternion.LookRotation(new Vector3(f.z, 0f, -f.x)));
        }

        public Vector3 NextCp { get { return City.trackCps.Count > 0 ? City.trackCps[Mathf.Clamp(cp, 0, City.trackCps.Count - 1)] : Vector3.zero; } }

        void Update()
        {
            Game g = Game.I;
            if (g == null || state == 0) return;
            float dt = Time.deltaTime;
            if (state == 3)
            {
                doneT -= Time.unscaledDeltaTime;
                if (doneT <= 0f) state = 0;
                return;
            }
            if (!g.inCar || g.car == null)
            {
                offCarT += dt;
                if (offCarT > 8f) { Stop("Arabadan indin, yarış bitti."); return; }
            }
            else offCarT = 0f;
            if (state == 1)
            {
                int before = Mathf.CeilToInt(countT);
                countT -= dt;
                if (g.inCar && g.car != null)
                {
                    // izgarada bekle: kaymasin, ama her kare isinlanip havada kalmasin
                    if (Util.FlatDist(g.car.transform.position, gridPos) > 0.6f) Place(g.car);
                    else if (g.car.rb != null) { Vector3 vv = g.car.rb.velocity; g.car.rb.velocity = new Vector3(0f, Mathf.Min(0f, vv.y), 0f); g.car.rb.angularVelocity = Vector3.zero; }
                }
                int after = Mathf.CeilToInt(countT);
                if (after != before && after >= 1) { g.Big(after.ToString(), Color.white, 0.8f); Sfx.UI(Sfx.pickup, 0.5f); }
                if (countT <= 0f) { state = 2; g.Big("BAŞLA!", new Color(0.3f, 1f, 0.4f), 1f); Sfx.UI(Sfx.cash, 0.8f); }
                return;
            }
            raceT += dt;
            if (raceT > 600f) { Stop("Yarış çok uzun sürdü, iptal."); return; }
            if (g.inCar && g.car != null && Util.FlatDist(g.car.transform.position, City.trackCps[cp]) < 20f)
            {
                cp++;
                Sfx.UI(Sfx.pickup, 0.5f);
                if (cp >= City.trackCps.Count)
                {
                    cp = 0; lap++;
                    if (lap >= Laps) { Finish(); return; }
                    g.Big("SON TUR!", new Color(1f, 0.85f, 0.2f), 1.2f);
                }
                MoveMarker();
            }
        }

        void Finish()
        {
            Game g = Game.I;
            myTime = raceT;
            state = 3;
            doneT = online ? 25f : 8f;
            if (marker != null) marker.SetActive(false);
            bool rec = Best <= 0f || myTime < Best;
            if (rec) PlayerPrefs.SetFloat("pist_rekor", myTime);
            int prize = online ? 0 : (rec ? 5000 : 1500);
            if (prize > 0) g.AddMoney(prize);
            g.Big("BİTİŞ  " + Fmt(myTime), new Color(1f, 0.85f, 0.2f), 3f);
            if (!online) g.Message((rec ? "YENİ REKOR! " : "Rekor: " + Fmt(Best) + "  ") + "+" + Util.Money(prize), 4f);
            if (online && Online.I != null) Online.I.RaceFinished(myTime);
            else AddResult(Account.I != null ? Account.I.username : "Sen", myTime);
        }

        public void AddResult(string who, float t)
        {
            for (int i = 0; i < results.Count; i++) if (results[i].Key == who) return;
            results.Add(new KeyValuePair<string, float>(who, t));
            results.Sort((a, b) => a.Value.CompareTo(b.Value));
            if (online && Online.I != null) Online.I.AddChat("[YARIŞ] " + results.Count + ". " + who + "  " + Fmt(t));
            if (state == 3) doneT = Mathf.Max(doneT, 12f);
        }

        public static string Fmt(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            float s = t - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.0");
        }
    }
}
