using UnityEngine;

namespace Kirvana
{
    /// <summary>Aranma seviyesi (0-5 yildiz), polis cagirma, yakalanma.</summary>
    public class Wanted : MonoBehaviour
    {
        public static Wanted I;
        public int stars;
        public float heat;
        public Vector3 lastSeen;
        public float unseenT, bustT;
        public bool seen;
        float spawnT;
        public int maxStarsThisRun;

        void Awake()
        {
            I = this;
        }

        public float SearchRadius { get { return 45f + stars * 20f; } }

        public void Crime(float amount, Vector3 where)
        {
            if (Game.I == null || Game.I.state != GameState.Playing) return;
            if (HaritaYap.Active && HaritaYap.I != null && HaritaYap.I.cur != null && !HaritaYap.I.cur.police) return;   // harita sahibi polisi kapatmis
            heat = Mathf.Min(5.99f, heat + amount);
            int s = Mathf.Clamp(Mathf.FloorToInt(heat), 0, 5);
            if (s > stars)
            {
                if (stars == 0) { lastSeen = where; unseenT = 0f; spawnT = 6f; }
                stars = s;
                maxStarsThisRun = Mathf.Max(maxStarsThisRun, stars);
                Game.I.Message(stars == 1 ? "Polis seni ariyor!" : "Aranma seviyesi: " + stars + " yildiz!", 2.5f);
            }
            if (stars > 0) lastSeen = where;
            // yakindaki devriye polisleri kovalamaya katilir
            for (int i = TrafficAI.All.Count - 1; i >= 0; i--)
            {
                TrafficAI a = TrafficAI.All[i];
                if (stars > 0 && a.v != null && a.v.isPolice && Util.FlatDist(a.transform.position, where) < 80f)
                {
                    GameObject go = a.gameObject;
                    if (go.GetComponent<PoliceAI>() != null) continue;
                    Destroy(a);
                    go.AddComponent<PoliceAI>().Begin();
                }
            }
        }

        public void SetStars(int n)
        {
            if (n <= 0) { Clear(); return; }
            Vector3 pp = Game.I.PlayerPos;
            if (stars == 0) { lastSeen = pp; unseenT = 0f; spawnT = 6f; }
            stars = Mathf.Max(stars, n);
            heat = stars + 0.05f;
            maxStarsThisRun = Mathf.Max(maxStarsThisRun, stars);
            lastSeen = pp;
            unseenT = 0f;
        }

        public void Clear()
        {
            stars = 0;
            heat = 0f;
            bustT = 0f;
            foreach (PoliceAI p in PoliceAI.All) p.Leave();
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing) return;
            float dt = Time.deltaTime;
            if (stars == 0)
            {
                heat = Mathf.Max(0f, heat - dt * 0.03f);
                bustT = 0f;
                return;
            }
            Vector3 pp = g.PlayerPos;
            seen = false;
            float nearD = 999f;
            Vehicle near = null;
            foreach (PoliceAI p in PoliceAI.All)
            {
                if (p.leaving || p.v == null) continue;
                float d = Util.FlatDist(p.transform.position, pp);
                if ((p.hasLos && d < 55f) || d < 15f) seen = true;
                if (d < nearD) { nearD = d; near = p.v; }
                // yakinda durunca polisler aractan iner
                if (!p.deployed && stars >= 2 && !g.inCar && d < 28f && p.v.Speed < 3f && CopsOnFoot() < 6)
                {
                    p.deployed = true;
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 sp = p.transform.TransformPoint(new Vector3(k == 0 ? -(p.v.width * 0.5f + 0.8f) : (p.v.width * 0.5f + 0.8f), 0.1f, 0.3f));
                        sp.y = Mathf.Max(0f, sp.y);
                        Gunman.Spawn(sp, Faction.Police, p.transform.eulerAngles.y);
                    }
                }
            }
            float footD = 999f;
            foreach (Gunman gm in Gunman.All)
            {
                if (gm == null || gm.dead || gm.faction != Faction.Police) continue;
                float d = Util.FlatDist(gm.transform.position, pp);
                if (d < 22f) seen = true;
                if (d < footD) footD = d;
            }
            if (seen) { lastSeen = pp; unseenT = 0f; }
            else unseenT += dt;
            bool outside = Util.FlatDist(pp, lastSeen) > SearchRadius;
            if (unseenT > (outside ? 4f : 9f) + stars * 1f)
            {
                stars--;
                heat = stars;
                unseenT = 0f;
                lastSeen = pp;
                if (stars == 0)
                {
                    Game.I.Message("Polisten kurtuldun!", 3f);
                    Sfx.UI(Sfx.pass, 0.6f);
                    foreach (PoliceAI p in PoliceAI.All) p.Leave();
                    Missions.I.OnEscaped(maxStarsThisRun);
                    maxStarsThisRun = 0;
                    return;
                }
            }
            // polis sayisini koru
            int alive = 0;
            foreach (PoliceAI p in PoliceAI.All) if (!p.leaving) alive++;
            int want = stars <= 2 ? stars : Mathf.Min(stars + 1, 6);
            spawnT -= dt;
            if (alive < want && spawnT <= 0f)
            {
                spawnT = 4f;
                SpawnPolice();
            }
            // yakalanma
            if (near != null)
            {
                if (g.inCar)
                {
                    if (g.car.Speed < 1.6f && nearD < 8f) bustT += dt; else bustT = Mathf.Max(0f, bustT - dt * 2f);
                    if (bustT > 3f) g.Busted();
                }
                else
                {
                    bool close = (nearD < 6.5f && near.Speed < 4f) || footD < 2.2f;
                    if (close && g.player.body.speed < 3.5f) bustT += dt; else bustT = Mathf.Max(0f, bustT - dt * 2f);
                    if (bustT > 1.6f) g.Busted();
                }
            }
            else if (!g.inCar && footD < 2.2f && g.player.body.speed < 3.5f)
            {
                bustT += dt;
                if (bustT > 1.6f) g.Busted();
            }
        }

        int CopsOnFoot()
        {
            int n = 0;
            foreach (Gunman gm in Gunman.All) if (gm != null && !gm.dead && gm.faction == Faction.Police) n++;
            return n;
        }

        void SpawnPolice()
        {
            Game g = Game.I;
            Vector3 pp = g.PlayerPos;
            for (int tries = 0; tries < 25; tries++)
            {
                int ti, tj, dir, lane;
                Vector3 pos;
                City.RandomLane(g.rnd, out ti, out tj, out dir, out lane, out pos);
                float d = Util.FlatDist(pos, pp);
                if (d < 85f || d > 170f) continue;
                if (Util.InView(g.cam, pos + Vector3.up, 0.05f) && d < 140f) continue;
                if (!Util.Free(pos, 2.4f)) continue;
                Vector3 to = Util.Flat(pp - pos);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                // yol yonune hizala
                Vector3 f = City.Dir(dir);
                if (Vector3.Dot(f, to) < 0) f = -f;
                yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                Vehicle v = CarLib.Spawn(CarLib.PoliceFor(stars, g.rnd), pos + Vector3.up * 0.35f, yaw);
                v.gameObject.AddComponent<PoliceAI>().Begin();
                return;
            }
        }
    }
}
