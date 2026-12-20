using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Gorevler (teslimat, sokak yarisi, taksi, polisten kacis) ve yerdeki paralar.</summary>
    public class Missions : MonoBehaviour
    {
        public static Missions I;
        public string objective = "";
        public float timeLeft;
        public bool hasTarget;
        public List<Vector3> raceCps;   // haritada gosterilecek yaris kontrol noktalari
        public int raceIdx;

        /// <summary>Yol izgarasinda (i,j) dugumunden 'dir' yonunde baslayan, geri donmeyen ve ayni dugume ugramayan rota.</summary>
        public static List<Vector3> RaceRoute(int i, int j, int dir, int count, System.Random rnd)
        {
            List<Vector3> r = new List<Vector3>();
            HashSet<int> seen = new HashSet<int> { i * 100 + j };
            int prev = dir;
            for (int s = 0; s < count; s++)
            {
                List<int> opts = new List<int>();
                for (int d = 0; d < 4; d++)
                {
                    if (s == 0 && d != dir) continue;
                    if (((d + 2) & 3) == prev) continue;
                    int di, dj; City.Step(d, out di, out dj);
                    if (!City.ValidNode(i + di, j + dj) || seen.Contains((i + di) * 100 + j + dj)) continue;
                    opts.Add(d);
                }
                if (opts.Count == 0)
                    for (int d = 0; d < 4; d++)
                    {
                        if (((d + 2) & 3) == prev) continue;
                        int di, dj; City.Step(d, out di, out dj);
                        if (City.ValidNode(i + di, j + dj)) opts.Add(d);
                    }
                if (opts.Count == 0) break;
                // duz gitmeyi biraz tercih et (daha akici yaris)
                int pick = opts.Contains(prev) && rnd.NextDouble() < 0.45 ? prev : opts[rnd.Next(opts.Count)];
                int ddi, ddj; City.Step(pick, out ddi, out ddj);
                i += ddi; j += ddj; prev = pick;
                seen.Add(i * 100 + j);
                r.Add(City.Node(i, j));
            }
            return r;
        }
        public Vector3 target;
        public readonly List<Vector3> startPoints = new List<Vector3>();
        public readonly List<string> startNames = new List<string>();
        public bool external;
        public bool Busy { get { return active != Kind.None; } }

        enum Kind { None, Delivery, Race, Taxi, Escape }
        static readonly string[] kindNames = { "", "TESLİMAT", "SOKAK YARIŞI", "TAKSİ", "POLİSTEN KAÇIŞ" };
        readonly List<Kind> startKinds = new List<Kind>();
        readonly List<GameObject> startMarkers = new List<GameObject>();
        readonly List<float> startCooldown = new List<float>();
        Kind active = Kind.None;
        int step, reward;
        readonly List<Vector3> cps = new List<Vector3>();
        GameObject marker;
        Hedef hedef;
        public Color markerColor = new Color(1f, 0.85f, 0.1f);
        public bool gpsDirect;          // hedef yol agi disinda: GPS duz cizgi / yon oku
        public string gpsLabel = "";    // GPS kutusunda gorev adi
        Pedestrian passenger;
        float offCarT;
        readonly List<GameObject> cash = new List<GameObject>();
        readonly List<Vector3> cashPos = new List<Vector3>();
        readonly List<float> cashRespawn = new List<float>();

        void Awake()
        {
            I = this;
        }

        public void Init(City c)
        {
            AddStart(new Vector3(City.BC(2), City.CURB, City.BC(2) - 30f), Kind.Delivery);
            AddStart(new Vector3(City.BC(4) + 30f, City.CURB, City.BC(4)), Kind.Race);
            AddStart(new Vector3(City.BC(3) - 30f, City.CURB, City.BC(1)), Kind.Taxi);
            AddStart(new Vector3(City.BC(1), City.CURB, City.BC(5) + 30f), Kind.Escape);
            AddStart(new Vector3(City.BC(5), City.CURB, City.BC(2) - 30f), Kind.Race);
            AddStart(new Vector3(City.BC(1) + 30f, City.CURB, City.BC(0)), Kind.Delivery);
            // daha fazla gorev noktasi: sehirde ve yeni bati bolgesinde
            AddStart(new Vector3(City.BC(0) + 30f, City.CURB, City.BC(3)), Kind.Taxi);
            AddStart(new Vector3(City.BC(6) - 30f, City.CURB, City.BC(4)), Kind.Delivery);
            AddStart(new Vector3(City.BC(2) + 30f, City.CURB, City.BC(6)), Kind.Escape);
            AddStart(new Vector3(City.BC(4), City.CURB, City.BC(0) + 30f), Kind.Race);
            AddStart(new Vector3(City.BC(6) - 30f, City.CURB, City.BC(1)), Kind.Taxi);
            AddStart(new Vector3(City.BC(0) + 30f, City.CURB, City.BC(5)), Kind.Escape);
            AddStart(new Vector3(-1100f, 0.05f, -22f), Kind.Delivery);
            AddStart(new Vector3(-1900f, 0.05f, -22f), Kind.Race);
            AddStart(new Vector3(-2700f, 0.05f, -22f), Kind.Taxi);
            AddStart(new Vector3(-3500f, 0.05f, -22f), Kind.Escape);
            hedef = Hedef.Build(transform);
            marker = hedef.gameObject;
            marker.SetActive(false);
            Material cm = Mats.Emit(new Color(0.2f, 0.9f, 0.3f), 1.1f);
            foreach (Vector3 p in c.cashSpots)
            {
                GameObject g = Prims.Part(PrimitiveType.Cube, transform, p, new Vector3(0.55f, 0.28f, 0.32f), cm);
                cash.Add(g);
                cashPos.Add(p);
                cashRespawn.Add(0f);
            }
        }

        void AddStart(Vector3 p, Kind k)
        {
            startPoints.Add(p);
            startNames.Add(kindNames[(int)k]);
            startKinds.Add(k);
            startCooldown.Add(0f);
            GameObject g = Prims.Part(PrimitiveType.Cylinder, transform, p + Vector3.up * 1.5f, new Vector3(2.4f, 1.5f, 2.4f), Mats.Fade(new Color(1f, 0.75f, 0.05f, 0.35f)));
            Prims.Part(PrimitiveType.Sphere, g.transform, new Vector3(0, 1.6f, 0), new Vector3(0.35f, 0.5f, 0.35f), Mats.Emit(new Color(1f, 0.8f, 0.1f), 1.5f));
            startMarkers.Add(g);
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing) return;
            float dt = Time.deltaTime;
            Vector3 pp = g.PlayerPos;
            // paralar
            for (int i = 0; i < cash.Count; i++)
            {
                GameObject c = cash[i];
                if (c.activeSelf)
                {
                    c.transform.Rotate(0, 140f * dt, 0, Space.World);
                    c.transform.position = cashPos[i] + Vector3.up * (0.15f * Mathf.Sin(Time.time * 3f + i));
                    if (Vector3.Distance(c.transform.position, pp + Vector3.up * 0.8f) < (g.inCar ? 3.2f : 1.7f))
                    {
                        int amt = 100 + g.rnd.Next(0, 9) * 50;
                        g.AddMoney(amt);
                        g.Message("+" + Util.Money(amt), 1.2f);
                        Sfx.UI(Sfx.pickup, 0.8f);
                        c.SetActive(false);
                        cashRespawn[i] = Time.time + 120f;
                    }
                }
                else if (Time.time > cashRespawn[i] && Util.FlatDist(cashPos[i], pp) > 60f) c.SetActive(true);
            }
            // isaretci animasyonu
            for (int i = 0; i < startMarkers.Count; i++)
            {
                bool on = active == Kind.None && !external && Time.time > startCooldown[i] && !Online.InRoom;
                if (startMarkers[i].activeSelf != on) startMarkers[i].SetActive(on);
                if (on && Util.FlatDist(startPoints[i], pp) < 3.2f)
                {
                    Begin(startKinds[i]);
                    startCooldown[i] = Time.time + 45f;
                }
            }
            if (external) return;
            if (active == Kind.None) { objective = ""; hasTarget = false; marker.SetActive(false); return; }
            Run(dt, pp);
        }

        public void ClearTarget()
        {
            hasTarget = false;
            gpsDirect = false; gpsLabel = ""; markerColor = new Color(1f, 0.85f, 0.1f);
            marker.SetActive(false);
        }

        public void HideMarker()
        {
            marker.SetActive(false);
        }

        public void SetTarget(Vector3 p, float radius)
        {
            target = p;
            hasTarget = true;
            marker.SetActive(radius > 0.1f);
            float gy = Roads.GroundAt(p);
            if (gy < -50f) gy = p.y;
            hedef.Set(new Vector3(p.x, gy, p.z), radius, markerColor);
        }

        /// <summary>Renkli, etiketli hedef. direct: yol agi disindaki alanlar (park, kurs, otopark) icin dogrudan GPS.</summary>
        public void SetTarget(Vector3 p, float radius, Color c, bool direct, string label)
        {
            markerColor = c; gpsDirect = direct; gpsLabel = label ?? "";
            SetTarget(p, radius);
        }

        Vector3 RandomSidewalkFar(Vector3 from, float minD, float maxD)
        {
            Game g = Game.I;
            for (int t = 0; t < 40; t++)
            {
                int bx = g.rnd.Next(0, City.N), bz = g.rnd.Next(0, City.N);
                int side = g.rnd.Next(0, 4);
                float u = ((float)g.rnd.NextDouble() - 0.5f) * 40f;
                Vector3 c = new Vector3(City.BC(bx), City.CURB, City.BC(bz));
                Vector3 p = side == 0 ? c + new Vector3(u, 0, 30.5f) : side == 1 ? c + new Vector3(u, 0, -30.5f) : side == 2 ? c + new Vector3(30.5f, 0, u) : c + new Vector3(-30.5f, 0, u);
                float d = Util.FlatDist(p, from);
                if (d >= minD && d <= maxD) return p;
            }
            return new Vector3(City.BC(3), City.CURB, City.BC(3) + 30.5f);
        }

        void Begin(Kind k)
        {
            Game g = Game.I;
            active = k;
            step = 0;
            offCarT = 0f;
            cps.Clear();
            Vector3 pp = g.PlayerPos;
            Sfx.UI(Sfx.pickup, 0.7f);
            g.Big(kindNames[(int)k], new Color(1f, 0.85f, 0.2f), 2.2f);
            markerColor = k == Kind.Delivery ? new Color(1f, 0.6f, 0.1f) : k == Kind.Race ? new Color(0.3f, 1f, 0.45f) : k == Kind.Taxi ? new Color(1f, 0.9f, 0.2f) : new Color(0.4f, 0.65f, 1f);
            gpsDirect = false; gpsLabel = kindNames[(int)k];
            switch (k)
            {
                case Kind.Delivery:
                    {
                        Vector3 t = RandomSidewalkFar(pp, 220f, 420f);
                        float d = Util.FlatDist(pp, t);
                        reward = 800 + Mathf.RoundToInt(d * 3f / 10f) * 10;
                        timeLeft = d / 11f + 25f;
                        objective = "Paketi hedefe götür! (Araba gerekli)";
                        SetTarget(t, 4f);
                        break;
                    }
                case Kind.Race:
                    {
                        int ni, nj;
                        City.NearestNode(pp, out ni, out nj);
                        Vector3 fw = g.inCar && g.car != null ? g.car.transform.forward : g.player.transform.forward;
                        int bestD = 0; float bdot = -9f;
                        for (int d = 0; d < 4; d++) { float dd = Vector3.Dot(City.Dir(d), fw); int a, b; City.Step(d, out a, out b); if (City.ValidNode(ni + a, nj + b) && dd > bdot) { bdot = dd; bestD = d; } }
                        cps.AddRange(RaceRoute(ni, nj, bestD, 8, g.rnd));
                        float len = Util.FlatDist(pp, cps[0]);
                        for (int s = 1; s < cps.Count; s++) len += Util.FlatDist(cps[s - 1], cps[s]);
                        reward = 2000 + Mathf.RoundToInt(len * 2f / 10f) * 10;
                        timeLeft = len / 17f + 18f;
                        objective = "Kontrol noktalarından geç! 1/" + cps.Count;
                        SetTarget(cps[0], 7f);
                        raceCps = cps; raceIdx = 0;
                        break;
                    }
                case Kind.Taxi:
                    {
                        Vector3 pick = RandomSidewalkFar(pp, 90f, 220f);
                        passenger = Pedestrian.Spawn(g.rnd, 0, 0, 0, 0f);
                        passenger.enabled = false;
                        passenger.keep = true;
                        passenger.transform.position = pick;
                        objective = "Yolcuyu al! (Araba gerekli)";
                        timeLeft = Util.FlatDist(pp, pick) / 10f + 30f;
                        SetTarget(pick, 4f);
                        break;
                    }
                case Kind.Escape:
                    {
                        objective = "3 yıldızla aranıyorsun: polisten kurtul!";
                        timeLeft = 0f;
                        hasTarget = false;
                        marker.SetActive(false);
                        reward = 3500;
                        Wanted.I.Crime(3.05f, pp);
                        break;
                    }
            }
        }

        void Run(float dt, Vector3 pp)
        {
            Game g = Game.I;
            if (timeLeft > 0f)
            {
                timeLeft -= dt;
                if (timeLeft <= 0f) { Fail("Süre doldu!"); return; }
            }
            bool needCar = active == Kind.Delivery || active == Kind.Race || active == Kind.Taxi;
            if (needCar && !g.inCar)
            {
                offCarT += dt;
                if (offCarT > 1f && offCarT - dt <= 1f) g.Message("Görev için bir arabaya bin!", 2f);
                if (offCarT > 25f) { Fail("Araç olmadan görev bitti."); return; }
            }
            else offCarT = 0f;
            float sp = g.inCar && g.car != null ? g.car.Speed : 0f;
            switch (active)
            {
                case Kind.Delivery:
                    if (g.inCar && Util.FlatDist(pp, target) < 6f && sp < 9f) Success();
                    break;
                case Kind.Race:
                    if (g.inCar && Util.FlatDist(pp, cps[step]) < 9f)
                    {
                        step++;
                        Sfx.UI(Sfx.pickup, 0.5f);
                        if (step >= cps.Count) { Success(); return; }
                        objective = "Kontrol noktalarından geç! " + (step + 1) + "/" + cps.Count;
                        SetTarget(cps[step], 7f);
                        raceIdx = step;
                        timeLeft += 2f;
                    }
                    break;
                case Kind.Taxi:
                    if (step == 0)
                    {
                        if (passenger != null && !passenger.knocked) passenger.transform.rotation = Quaternion.LookRotation(Util.Flat(pp - passenger.transform.position) + Vector3.forward * 0.001f);
                        if (passenger == null || passenger.knocked) { Fail("Yolcu yaralandı!"); return; }
                        if (g.inCar && Util.FlatDist(pp, target) < 7f && sp < 3f)
                        {
                            Destroy(passenger.gameObject);
                            passenger = null;
                            step = 1;
                            Vector3 dest = RandomSidewalkFar(pp, 200f, 400f);
                            float d = Util.FlatDist(pp, dest);
                            reward = 500 + Mathf.RoundToInt(d * 2f / 10f) * 10;
                            timeLeft = d / 10.5f + 25f;
                            objective = "Yolcuyu gideceği yere bırak!";
                            SetTarget(dest, 4f);
                            g.Message("Yolcu bindi.", 1.5f);
                        }
                    }
                    else if (g.inCar && Util.FlatDist(pp, target) < 6f && sp < 3f) Success();
                    break;
            }
        }

        public void OnEscaped(int maxStars)
        {
            if (active == Kind.Escape) Success();
        }

        public void OnPlayerDown()
        {
            if (active != Kind.None) Fail("Görev başarısız.");
        }

        void Success()
        {
            Game g = Game.I;
            g.AddMoney(reward);
            g.missionsDone++;
            g.Big("GÖREV TAMAM\n+" + Util.Money(reward), new Color(0.4f, 1f, 0.4f), 3f);
            Sfx.UI(Sfx.pass, 0.9f);
            End();
        }

        public void Abort() { if (Busy) Fail("Görev iptal edildi."); }

        void Fail(string why)
        {
            Game.I.Big("GÖREV BAŞARISIZ", new Color(1f, 0.35f, 0.3f), 2.5f);
            Game.I.Message(why, 2.5f);
            Sfx.UI(Sfx.fail, 0.8f);
            End();
        }

        void End()
        {
            active = Kind.None;
            raceCps = null;
            objective = "";
            hasTarget = false;
            gpsDirect = false; gpsLabel = ""; markerColor = new Color(1f, 0.85f, 0.1f);
            timeLeft = 0f;
            marker.SetActive(false);
            if (passenger != null) { Destroy(passenger.gameObject); passenger = null; }
        }
    }
}
