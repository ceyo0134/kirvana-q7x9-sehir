using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyuncu cevresinde trafik, yaya, park halindeki araclari dogurur/yok eder.</summary>
    public class Population : MonoBehaviour
    {
        public static Population I;
        public int trafficTarget = 24, pedTarget = 36;
        readonly List<Vector3> gangSpots = new List<Vector3>();
        readonly Dictionary<int, List<Gunman>> gangs = new Dictionary<int, List<Gunman>>();
        readonly Dictionary<int, float> gangCd = new Dictionary<int, float>();
        float tick;
        readonly Dictionary<int, Vehicle> parked = new Dictionary<int, Vehicle>();
        readonly Dictionary<int, Vehicle> heroes = new Dictionary<int, Vehicle>();
        readonly Dictionary<int, float> heroCooldown = new Dictionary<int, float>();
        public readonly List<Vehicle> loose = new List<Vehicle>();

        void Awake()
        {
            I = this;
        }

        /// <summary>Online: bu oyuncu baskasinin trafigini gorecek; kendi trafigini sil.</summary>
        public void ClearTraffic()
        {
            Game g = Game.I;
            for (int i = TrafficAI.All.Count - 1; i >= 0; i--)
            {
                TrafficAI a = TrafficAI.All[i];
                if (a == null || a.v == null || a.v.isPlayer || (g != null && a.v == g.car)) continue;
                if (Story.I != null && Story.I.Protected(a.v)) continue;
                Destroy(a.gameObject);
            }
        }

        public void Release(Vehicle v)
        {
            // oyuncunun biraktigi arac: park listelerinden cikar, serbest listeye ekle
            foreach (KeyValuePair<int, Vehicle> kv in parked) if (kv.Value == v) { parked.Remove(kv.Key); break; }
            foreach (KeyValuePair<int, Vehicle> kv in heroes) if (kv.Value == v) { heroes.Remove(kv.Key); heroCooldown[kv.Key] = Time.time + 90f; break; }
            if (!loose.Contains(v)) loose.Add(v);
        }

        readonly List<KeyValuePair<float, Vehicle>> lodTmp = new List<KeyValuePair<float, Vehicle>>();

        /// <summary>
        /// Ayni anda en fazla K araba tam modelde cizilir (en yakinlar); digerleri sade modele (LOD1) zorlanir.
        /// Kavsakta 15 araba yan yana gelince her biri 100-400 bin ucgenle ciziliyordu (15 FPS).
        /// </summary>
        void LodBudget(Camera cam)
        {
            if (cam == null) return;
            int q = Game.QualityLevel();
            int K = q == 0 ? 0 : (q == 1 ? 2 : (q == 2 ? 3 : 5));
            // oyuncunun arabasi: DUSUK/ORTA/YUKSEK'te sade model (250 bin ucgenlik kahraman arabalar telefonu 16 FPS'e dusuruyordu)
            Game gg = Game.I;
            if (gg != null && gg.inCar && gg.car != null && !gg.car.lodPinned && gg.car.lodGroup != null)
            {
                int pw = (q <= 2 && !CameraRig.inside && gg.state == GameState.Playing) ? 1 : -1;
                if (gg.car.lodForced != pw) { gg.car.lodGroup.ForceLOD(pw); gg.car.lodForced = pw; }
            }
            Vector3 cp = cam.transform.position;
            lodTmp.Clear();
            for (int i = 0; i < Vehicle.All.Count; i++)
            {
                Vehicle v = Vehicle.All[i];
                if (v == null || v.isPlayer || v.lodPinned || v.lodGroup == null) continue;
                float d2 = (v.transform.position - cp).sqrMagnitude;
                if (d2 > 55f * 55f)
                {
                    if (v.lodForced != -1) { v.lodGroup.ForceLOD(-1); v.lodForced = -1; }
                    continue;
                }
                lodTmp.Add(new KeyValuePair<float, Vehicle>(d2, v));
            }
            lodTmp.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < lodTmp.Count; i++)
            {
                Vehicle v = lodTmp[i].Value;
                int want = i < K ? -1 : 1;
                if (v.lodForced != want) { v.lodGroup.ForceLOD(want); v.lodForced = want; }
            }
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
            LodBudget(cam);

            // ---- trafik
            for (int i = TrafficAI.All.Count - 1; i >= 0; i--)
            {
                TrafficAI a = TrafficAI.All[i];
                if (a == null || a.v == null) continue;
                if (a.v.isPlayer || a.v == g.car) continue;
                if (Story.I != null && Story.I.Protected(a.v)) continue;
                // devriye: aranirken kovalamaya gecer
                if (a.v.isPolice && Wanted.I.stars > 0 && Util.FlatDist(a.transform.position, pp) < 130f)
                {
                    Vehicle pv = a.v;
                    Destroy(a);
                    pv.gameObject.AddComponent<PoliceAI>().Begin();
                    continue;
                }
                float d = Util.FlatDist(a.transform.position, pp);
                bool vis = Util.InView(cam, a.transform.position) && d < 140f;
                bool flipped = a.v.transform.up.y < 0.3f;
                // uzaklasan, gorunmeyen, sikisan, devrilen ya da yoldan cikan trafik silinir
                if (d > 150f || (d > 85f && !vis)
                    || (a.lost && (!vis || a.lostT > 12f))
                    || (flipped && (!vis || d > 40f))
                    || (a.blockedT > 10f && !vis) || (a.blockedT > 25f && d > 20f) || a.blockedT > 45f
                    || a.v.exploded && !vis)
                    Destroy(a.gameObject);
            }
            int spawned = 0;
            while (TrafficAI.All.Count < trafficTarget && spawned < 2)
            {
                spawned++;
                SpawnTraffic(pp, cam, false);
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
                SpawnPed(pp, cam, false);
            }
            Gangs(g, pp);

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
                    if (!Util.Free(c.parkSpots[s], 1.6f)) continue;
                    CarDef def = CarLib.RandomParked(g.rnd);
                    Vehicle nv = CarLib.Spawn(def, c.parkSpots[s] + Vector3.up * 0.3f, c.parkYaw[s] + (g.rnd.NextDouble() < 0.5 ? 0f : 180f));
                    nv.isParked = true;
                    nv.handbrake = 1f; nv.brake = 1f;
                    parked[s] = nv;
                }
                else if (has && v != g.car && (d > 170f || (d > 140f && !Util.InView(cam, v.transform.position)))) { Destroy(v.gameObject); parked.Remove(s); }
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
                    if (!Util.Free(c.heroSpots[s], 2f)) continue;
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
                if (d > 170f || (d > 110f && !Util.InView(cam, v.transform.position))) { Destroy(v.gameObject); loose.RemoveAt(i); }
            }
        }

        /// <summary>Oyun basinda cevreyi hemen doldurur (bos sehir gorunmesin).</summary>
        public void Warm()
        {
            Game g = Game.I;
            Vector3 pp = g.PlayerPos;
            for (int i = 0; i < 60 && Pedestrian.All.Count < pedTarget; i++) SpawnPed(pp, g.cam, true);
            for (int i = 0; i < 60 && TrafficAI.All.Count < trafficTarget; i++) SpawnTraffic(pp, g.cam, true);
        }

        void Gangs(Game g, Vector3 pp)
        {
            if (gangSpots.Count == 0)
            {
                for (int bx = 1; bx < City.N - 1; bx++)
                    gangSpots.Add(new Vector3(City.BC(bx) + (bx % 2 == 0 ? 12f : -12f), City.CURB, City.BC(0) + 30.4f));
                gangSpots.Add(new Vector3(City.BC(4) - 20f, City.CURB, City.BC(2) + 30.4f));
            }
            for (int s = 0; s < gangSpots.Count; s++)
            {
                List<Gunman> l;
                bool has = gangs.TryGetValue(s, out l);
                if (has)
                {
                    bool any = false;
                    foreach (Gunman gm in l) if (gm != null && !gm.dead) any = true;
                    if (!any) { gangs.Remove(s); gangCd[s] = Time.time + 150f; }
                    continue;
                }
                float cd;
                if (gangCd.TryGetValue(s, out cd) && Time.time < cd) continue;
                float d = Util.FlatDist(gangSpots[s], pp);
                if (d < 45f || d > 115f || (Story.I != null && Story.I.active)) continue;
                l = new List<Gunman>();
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.1f;
                    Vector3 p = gangSpots[s] + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f;
                    Gunman gm = Gunman.Spawn(p, Faction.Gang, Mathf.Atan2(gangSpots[s].x - p.x, gangSpots[s].z - p.z) * Mathf.Rad2Deg);
                    gm.hostile = false;
                    l.Add(gm);
                }
                gangs[s] = l;
            }
        }

        void SpawnTraffic(Vector3 pp, Camera cam, bool warm)
        {
            // sehir disinda (otoban, dag yolu, baglanti yollari) da trafik olsun
            float lim = City.R(City.N) + 120f;
            bool nearCity = Mathf.Abs(pp.x) < lim && Mathf.Abs(pp.z) < lim;
            if (!nearCity || Game.I.rnd.NextDouble() < 0.3)
            {
                if (SpawnRoadTraffic(pp, cam, warm)) return;
                if (!nearCity) return;
            }
            SpawnCityTraffic(pp, cam, warm);
        }

        readonly List<KeyValuePair<RoadPath, int>> roadCand = new List<KeyValuePair<RoadPath, int>>();

        bool SpawnRoadTraffic(Vector3 pp, Camera cam, bool warm)
        {
            Game g = Game.I;
            roadCand.Clear();
            float dmin = warm ? 22f : 55f;
            foreach (RoadPath r in City.outRoads)
            {
                if (r.track) continue;
                for (int i = 1; i < r.pts.Count - 1; i += 2)
                {
                    float d = Util.FlatDist(r.pts[i], pp);
                    if (d >= dmin && d <= 135f) roadCand.Add(new KeyValuePair<RoadPath, int>(r, i));
                }
            }
            if (roadCand.Count == 0) return false;
            for (int tries = 0; tries < 8; tries++)
            {
                KeyValuePair<RoadPath, int> c = roadCand[g.rnd.Next(roadCand.Count)];
                RoadPath r = c.Key; int i = c.Value, n = r.pts.Count;
                int sgn = g.rnd.NextDouble() < 0.5 ? 1 : -1;
                Vector3 t = Util.Flat(r.pts[(i + 1) % n] - r.pts[(i - 1 + n) % n]).normalized * sgn;
                float off = TrafficAI.LaneFor(r, g.rnd);
                Vector3 pos = r.pts[i] + new Vector3(t.z, 0f, -t.x) * off;
                float d = Util.FlatDist(pos, pp);
                if (!warm && Util.InView(cam, pos + Vector3.up, 0.05f) && d < 130f) continue;
                float fr = r == City.mountain ? 2f : 3.5f;
                if (!Util.Free(pos, fr) || !Util.Free(pos + t * 9f, Mathf.Min(fr, 2.5f))) continue;
                bool patrol = Wanted.I.stars == 0 && g.rnd.NextDouble() < 0.06;
                float spd = TrafficAI.SpeedFor(r, g.rnd);
                Vehicle v = CarLib.Spawn(patrol ? CarLib.PoliceFor(1, g.rnd) : CarLib.RandomTraffic(g.rnd), pos + Vector3.up * 0.4f, Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg);
                if (patrol) v.SetSiren(false);
                v.rb.velocity = t * (warm ? 0f : spd * 0.7f);
                v.gameObject.AddComponent<TrafficAI>().BeginRoad(r, i, sgn, off, spd);
                return true;
            }
            return false;
        }

        void SpawnCityTraffic(Vector3 pp, Camera cam, bool warm)
        {
            Game g = Game.I;
            for (int tries = 0; tries < 12; tries++)
            {
                int ti, tj, dir, lane;
                Vector3 pos;
                City.RandomLane(g.rnd, out ti, out tj, out dir, out lane, out pos);
                float d = Util.FlatDist(pos, pp);
                if (d < (warm ? 22f : 55f) || d > 130f) continue;
                if (!warm && Util.InView(cam, pos + Vector3.up, 0.05f) && d < 130f) continue;
                if (!Util.Free(pos, 4.5f) || !Util.Free(pos + City.Dir(dir) * 8f, 3f)) continue;
                Vector3 f = City.Dir(dir);
                bool patrol = Wanted.I.stars == 0 && g.rnd.NextDouble() < 0.07;
                Vehicle v = CarLib.Spawn(patrol ? CarLib.PoliceFor(1, g.rnd) : CarLib.RandomTraffic(g.rnd), pos + Vector3.up * 0.35f, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                if (patrol) v.SetSiren(false);
                v.rb.velocity = f * (warm ? 0f : 8f);
                v.gameObject.AddComponent<TrafficAI>().Begin(ti, tj, dir, lane);
                return;
            }
        }

        void SpawnPed(Vector3 pp, Camera cam, bool warm)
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
                if (d < (warm ? 8f : 28f) || d > 115f) continue;
                if (!warm && Util.InView(cam, pos + Vector3.up, 0f) && d < 48f) continue;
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
