using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyuncu cevresinde trafik, yaya, park halindeki araclari dogurur/yok eder.</summary>
    public class Population : MonoBehaviour
    {
        public static Population I;
        public int trafficTarget = 16, pedTarget = 22;
        float tick;
        readonly Dictionary<int, Vehicle> parked = new Dictionary<int, Vehicle>();
        readonly Dictionary<int, Vehicle> heroes = new Dictionary<int, Vehicle>();
        readonly Dictionary<int, float> heroCooldown = new Dictionary<int, float>();
        public readonly List<Vehicle> loose = new List<Vehicle>();

        void Awake()
        {
            I = this;
        }

        public void Release(Vehicle v)
        {
            // oyuncunun biraktigi arac: park listelerinden cikar, serbest listeye ekle
            foreach (KeyValuePair<int, Vehicle> kv in parked) if (kv.Value == v) { parked.Remove(kv.Key); break; }
            foreach (KeyValuePair<int, Vehicle> kv in heroes) if (kv.Value == v) { heroes.Remove(kv.Key); heroCooldown[kv.Key] = Time.time + 90f; break; }
            if (!loose.Contains(v)) loose.Add(v);
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            tick -= Time.deltaTime;
            if (tick > 0f) return;
            tick = 0.35f;
            Vector3 pp = g.PlayerPos;
            Camera cam = g.cam;

            // ---- trafik
            for (int i = TrafficAI.All.Count - 1; i >= 0; i--)
            {
                TrafficAI a = TrafficAI.All[i];
                if (a == null || a.v == null) continue;
                if (a.v.isPlayer || a.v == g.car) continue;
                if (Story.I != null && Story.I.Protected(a.v)) continue;
                float d = Util.FlatDist(a.transform.position, pp);
                bool vis = Util.InView(cam, a.transform.position) && d < 170f;
                if (d > 230f || (d > 150f && !vis) || (a.lost && (!vis || a.lostT > 25f)) || (a.v.transform.up.y < 0.2f && !vis))
                    Destroy(a.gameObject);
            }
            int spawned = 0;
            while (TrafficAI.All.Count < trafficTarget && spawned < 2)
            {
                spawned++;
                SpawnTraffic(pp, cam);
            }

            // ---- polis temizligi
            for (int i = PoliceAI.All.Count - 1; i >= 0; i--)
            {
                PoliceAI p = PoliceAI.All[i];
                if (p == null || p.v == null || p.v.isPlayer) continue;
                float d = Util.FlatDist(p.transform.position, pp);
                bool vis = Util.InView(cam, p.transform.position) && d < 170f;
                if (d > 260f || (p.leaving && (!vis || p.leaveT > 25f)) || (d > 170f && !vis))
                    Destroy(p.gameObject);
            }

            // ---- silahli yayalar (polis/cete)
            for (int i = Gunman.All.Count - 1; i >= 0; i--)
            {
                Gunman gm = Gunman.All[i];
                if (gm == null || gm.mission) continue;
                float d = Util.FlatDist(gm.transform.position, pp);
                bool vis = Util.InView(cam, gm.transform.position) && d < 90f;
                if (d > 160f || (gm.dead && (gm.deadT > 15f && !vis || gm.deadT > 45f)) || (gm.leaving && (!vis || gm.leaveT > 20f)))
                    Destroy(gm.gameObject);
            }

            // ---- yayalar
            for (int i = Pedestrian.All.Count - 1; i >= 0; i--)
            {
                Pedestrian p = Pedestrian.All[i];
                if (p == null || p.keep) continue;
                float d = Util.FlatDist(p.transform.position, pp);
                bool vis = Util.InView(cam, p.transform.position) && d < 90f;
                if (d > 140f || (p.knocked && ((p.knockT > 12f && !vis) || p.knockT > 40f)) || p.transform.position.y < -10f)
                    Destroy(p.gameObject);
            }
            spawned = 0;
            while (Pedestrian.All.Count < pedTarget && spawned < 2)
            {
                spawned++;
                SpawnPed(pp, cam);
            }

            // ---- park halindeki araclar
            City c = g.city;
            for (int s = 0; s < c.parkSpots.Count; s++)
            {
                float d = Util.FlatDist(c.parkSpots[s], pp);
                Vehicle v;
                bool has = parked.TryGetValue(s, out v);
                if (has && v == null) { parked.Remove(s); has = false; }
                if (!has && d < 130f && d > 25f && g.rnd.NextDouble() < 0.6)
                {
                    if (Physics.CheckSphere(c.parkSpots[s] + Vector3.up * 1.2f, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    CarDef def = CarLib.RandomParked(g.rnd);
                    Vehicle nv = CarLib.Spawn(def, c.parkSpots[s] + Vector3.up * 0.3f, c.parkYaw[s] + (g.rnd.NextDouble() < 0.5 ? 0f : 180f));
                    nv.isParked = true;
                    nv.handbrake = 1f; nv.brake = 1f;
                    parked[s] = nv;
                }
                else if (has && d > 190f && v != g.car) { Destroy(v.gameObject); parked.Remove(s); }
            }
            for (int s = 0; s < c.heroSpots.Count; s++)
            {
                float d = Util.FlatDist(c.heroSpots[s], pp);
                Vehicle v;
                bool has = heroes.TryGetValue(s, out v);
                if (has && v == null) { heroes.Remove(s); has = false; }
                float cd;
                if (!has && d < 160f && d > 60f && (!heroCooldown.TryGetValue(s, out cd) || Time.time > cd))
                {
                    heroCooldown[s] = Time.time + 240f;
                    if (g.rnd.NextDouble() > 0.3) continue;
                    if (Physics.CheckSphere(c.heroSpots[s] + Vector3.up * 1.2f, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    CarDef def = CarLib.Heroes[g.rnd.Next(CarLib.Heroes.Length)];
                    Vehicle nv = CarLib.Spawn(def, c.heroSpots[s] + Vector3.up * 0.3f, c.heroYaw[s]);
                    nv.isParked = true;
                    nv.handbrake = 1f; nv.brake = 1f;
                    heroes[s] = nv;
                }
                else if (has && d > 230f && v != g.car) { Destroy(v.gameObject); heroes.Remove(s); }
            }
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                Vehicle v = loose[i];
                if (v == null) { loose.RemoveAt(i); continue; }
                if (v == g.car) continue;
                float d = Util.FlatDist(v.transform.position, pp);
                if (d > 200f && !Util.InView(cam, v.transform.position)) { Destroy(v.gameObject); loose.RemoveAt(i); }
            }
        }

        void SpawnTraffic(Vector3 pp, Camera cam)
        {
            Game g = Game.I;
            for (int tries = 0; tries < 12; tries++)
            {
                int ti, tj, dir, lane;
                Vector3 pos;
                City.RandomLane(g.rnd, out ti, out tj, out dir, out lane, out pos);
                float d = Util.FlatDist(pos, pp);
                if (d < 55f || d > 160f) continue;
                if (Util.InView(cam, pos + Vector3.up, 0.05f) && d < 130f) continue;
                if (Physics.CheckSphere(pos + Vector3.up * 1.2f, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                Vector3 f = City.Dir(dir);
                Vehicle v = CarLib.Spawn(CarLib.RandomTraffic(g.rnd), pos + Vector3.up * 0.35f, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                v.rb.velocity = f * 8f;
                v.gameObject.AddComponent<TrafficAI>().Begin(ti, tj, dir, lane);
                return;
            }
        }

        void SpawnPed(Vector3 pp, Camera cam)
        {
            Game g = Game.I;
            int pbx = Mathf.Clamp(Mathf.RoundToInt(pp.x / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
            int pbz = Mathf.Clamp(Mathf.RoundToInt(pp.z / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
            for (int tries = 0; tries < 10; tries++)
            {
                int bx = Mathf.Clamp(pbx + g.rnd.Next(-2, 3), 0, City.N - 1), bz = Mathf.Clamp(pbz + g.rnd.Next(-2, 3), 0, City.N - 1);
                int corner = g.rnd.Next(0, 4);
                float t = (float)g.rnd.NextDouble();
                float sx = (corner == 2 || corner == 3) ? 1f : -1f, sz = (corner == 1 || corner == 2) ? 1f : -1f;
                Vector3 pos = new Vector3(City.BC(bx) + sx * 29.6f, City.CURB, City.BC(bz) + sz * 29.6f);
                float d = Util.FlatDist(pos, pp);
                if (d < 30f || d > 115f) continue;
                if (Util.InView(cam, pos + Vector3.up, 0f) && d < 70f) continue;
                Pedestrian.Spawn(g.rnd, bx, bz, corner, t);
                return;
            }
        }

        public void ClearAll()
        {
            for (int i = TrafficAI.All.Count - 1; i >= 0; i--) if (TrafficAI.All[i] != null && TrafficAI.All[i].v != Game.I.car) Destroy(TrafficAI.All[i].gameObject);
            for (int i = PoliceAI.All.Count - 1; i >= 0; i--) if (PoliceAI.All[i] != null) Destroy(PoliceAI.All[i].gameObject);
            for (int i = Gunman.All.Count - 1; i >= 0; i--) if (Gunman.All[i] != null && !Gunman.All[i].mission) Destroy(Gunman.All[i].gameObject);
        }
    }
}
