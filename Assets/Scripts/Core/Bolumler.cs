using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Offline bolumler (45): Park etme (9), Zamana karsi (6), Drift puani (6), Kontrol noktasi (6), Polisten kacma (6),
    /// Teslimat (6), Rampa atlama (6). Basta sadece Park acik; 9 park bolumu bitince digerleri acilir, her kategori sirayla.
    /// Motor hasari acik: araba bozulursa bolum biter. 3 yildiz +%50 odul, tekrar oynayinca %20.
    /// </summary>
    public class Bolumler : MonoBehaviour
    {
        public static Bolumler I;
        public static readonly string[] Cats = { "Park etme", "Zamana karşı yarış", "Drift puanı", "Kontrol noktası", "Polisten kaçma", "Teslimat", "Rampa atlama" };
        public static readonly int[] Counts = { 9, 6, 6, 6, 6, 6, 6 };
        public static readonly Color[] CatColors = { new Color(0.3f, 0.75f, 1f), new Color(1f, 0.8f, 0.2f), new Color(1f, 0.35f, 0.6f), new Color(0.4f, 1f, 0.5f), new Color(0.3f, 0.45f, 1f), new Color(1f, 0.6f, 0.2f), new Color(0.75f, 0.45f, 1f) };
        public const int Total = 45;

        public bool active;
        public int cat, lvl;            // aktif bolum
        public float timeLeft, timeMax, goal, prog;
        public string objective = "";
        public bool showResult; public int resStars, resReward; public bool resPass; public string resWhy = "";
        Vehicle car;
        readonly List<Vector3> cps = new List<Vector3>();
        readonly List<GameObject> props = new List<GameObject>();
        int cpIdx;
        Vector3 parkBox; float parkYaw, parkW;
        float bestAir, startHealth;
        System.Random rnd;
        // her bolumde farkli zaman ve hava: sikici tekrarlari kirar
        static readonly string[] ThemeNames = { "Güneşli gün", "Gün batımı", "Gece", "Yağmurlu gün", "Sisli sabah", "Gece yağmuru" };
        static readonly int[] ThemeMin = { 13 * 60, 18 * 60 + 40, 23 * 60 + 30, 14 * 60, 8 * 60, 1 * 60 };
        static readonly int[] ThemeWeather = { 0, 0, 0, 2, 3, 2 };
        string themeName = "";

        void ApplyTheme()
        {
            int t = (lvl == 0 && cat == 0) ? 0 : (Global(cat, lvl) * 5 + cat * 2 + lvl) % ThemeNames.Length;
            if (cat == 6) t = (t == 3 || t == 5) ? 0 : t;   // rampada yagmur olmasin
            Gece.forceMin = ThemeMin[t]; Hava.forceState = ThemeWeather[t];
            themeName = ThemeNames[t];
        }

        void Awake() { I = this; }

        public static int Global(int c, int l) { int g = 0; for (int i = 0; i < c; i++) g += Counts[i]; return g + l + 1; }
        public static int Stars(int c, int l) { return PlayerPrefs.GetInt("bolum_" + c + "_" + l, 0); }
        public static bool Done(int c, int l) { return Stars(c, l) > 0; }
        public static bool ParkAll { get { for (int l = 0; l < Counts[0]; l++) if (!Done(0, l)) return false; return true; } }
        public static bool Unlocked(int c, int l)
        {
            if (c > 0 && !ParkAll) return false;
            return l == 0 || Done(c, l - 1);
        }
        public static int TotalStars { get { int s = 0; for (int c = 0; c < Cats.Length; c++) for (int l = 0; l < Counts[c]; l++) s += Stars(c, l); return s; } }
        public static int DoneCount { get { int s = 0; for (int c = 0; c < Cats.Length; c++) for (int l = 0; l < Counts[c]; l++) if (Done(c, l)) s++; return s; } }

        public static int Reward(int global)
        {
            if (global >= 45) return 100000;
            if (global <= 10) return Mathf.RoundToInt(Mathf.Lerp(1000, 5000, (global - 1) / 9f) / 100f) * 100;
            if (global <= 25) return Mathf.RoundToInt(Mathf.Lerp(6000, 15000, (global - 11) / 14f) / 100f) * 100;
            if (global <= 40) return Mathf.RoundToInt(Mathf.Lerp(16000, 35000, (global - 26) / 14f) / 100f) * 100;
            return Mathf.RoundToInt(Mathf.Lerp(40000, 75000, (global - 41) / 3f) / 100f) * 100;
        }

        // ---------------------------------------------------------------- baslat / bitir
        public string Begin(int c, int l)
        {
            Game g = Game.I;
            if (g == null) return "Oyun hazır değil.";
            if (!Unlocked(c, l)) return "Bu bölüm henüz kilitli.";
            if (Online.InRoom) return "Bölümler sadece offline oynanır.";
            Clean();
            cat = c; lvl = l; active = true; showResult = false;
            rnd = new System.Random(c * 100 + l * 7 + 3);
            if (g.state == GameState.Title) g.StartPlay();
            if (Wanted.I != null) Wanted.I.Clear();
            if (Isler.I != null) Isler.I.Quit();
            Missions.I.external = true;
            CarDef d = CarLib.Find(PlayerPrefs.GetString("ana_araba", "")) ?? CarLib.Starter;
            if (c == 0) d = CarLib.Find(l < 5 ? "t_kompakt" : "t_sedan") ?? d;
            Vector3 start; float yaw;
            ApplyTheme();
            Setup(out start, out yaw);
            if (g.inCar) { Vehicle old = g.car; g.ExitCar(true); if (old != null && !old.owned) Destroy(old.gameObject); }
            car = CarLib.Spawn(d, start + Vector3.up * 0.6f, yaw);
            g.EnterCar(car);
            car.health = 1000f; car.engineOn = true;
            startHealth = car.health;
            g.Big(Loc.T(Cats[c]).ToUpper() + "  " + (l + 1), CatColors[c], 2.5f);
            g.Message(Loc.T(themeName) + " · " + Loc.T(Objective0()), 4f);
            return null;
        }

        string Objective0() { return objective; }

        Vector3 RoadPoint(Vector3 near, float min, float max)
        {
            for (int k = 0; k < 30; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, dd = Mathf.Lerp(min, max, (float)rnd.NextDouble());
                Vector3 q = near + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * dd;
                if (!City.InWorld(q, -80f) || City.OnIsland(q) || q.z > 640f) continue;
                Vector3 p, dir; float hw;
                if (Roads.Nearest(q, 120f, out p, out dir, out hw, true)) { p.y = Roads.GroundAt(p); return p; }
            }
            return near;
        }

        GameObject Prop(PrimitiveType t, Vector3 p, Vector3 s, Color c)
        {
            GameObject o = Prims.Part(t, transform, p, s, Mats.Color(c), false);
            props.Add(o);
            return o;
        }

        void Setup(out Vector3 start, out float yaw)
        {
            Game g = Game.I;
            int d = lvl;
            cps.Clear(); cpIdx = 0; bestAir = 0f; prog = 0f;
            start = City.MeetC + new Vector3(-50f, 0f, 20f); yaw = 90f;
            switch (cat)
            {
                case 0:   // park etme
                    {
                        parkW = Mathf.Lerp(1.75f, 1.18f, d / 8f);
                        bool rev = d >= 5;
                        parkBox = City.MeetC + new Vector3(-30f + (d % 3) * 28f, 0f, 58f);
                        parkYaw = rev ? 180f : 0f;
                        float L = 2.9f;
                        foreach (Vector3 o in new[] { new Vector3(-parkW, 0, -L), new Vector3(parkW, 0, -L), new Vector3(-parkW, 0, L), new Vector3(parkW, 0, L), new Vector3(-parkW, 0, 0), new Vector3(parkW, 0, 0) })
                            Prop(PrimitiveType.Cylinder, parkBox + o + Vector3.up * 0.4f, new Vector3(0.4f, 0.4f, 0.4f), new Color(1f, 0.45f, 0.05f));
                        if (d >= 2) { Prop(PrimitiveType.Cube, parkBox + new Vector3(-parkW - 2.6f, 0.7f, 0), new Vector3(1.8f, 1.4f, 4.2f), new Color(0.3f, 0.3f, 0.35f)); Prop(PrimitiveType.Cube, parkBox + new Vector3(parkW + 2.6f, 0.7f, 0), new Vector3(1.8f, 1.4f, 4.2f), new Color(0.5f, 0.1f, 0.1f)); }
                        start = parkBox + new Vector3(0f, 0f, -26f - d * 2f); yaw = 0f;
                        timeMax = Mathf.Lerp(60f, 32f, d / 8f);
                        objective = rev ? "Arabayı geri geri koniler arasına park et ve dur" : "Arabayı koniler arasına düz park et ve dur";
                        goal = 1f;
                        foreach (GameObject p in props) foreach (Collider cl in p.GetComponents<Collider>()) Destroy(cl);
                        break;
                    }
                case 1:   // zamana karsi
                case 3:   // kontrol noktasi
                case 5:   // teslimat
                    {
                        start = RoadPoint(Vector3.zero, 0f, 260f);
                        int n = cat == 1 ? 3 + d : cat == 3 ? 6 + d * 2 : 1;
                        Vector3 cur = start; float total = 0f;
                        for (int i = 0; i < n; i++)
                        {
                            Vector3 nx = RoadPoint(cur, cat == 5 ? 600f + d * 300f : 180f, cat == 5 ? 800f + d * 350f : 380f);
                            total += Util.FlatDist(cur, nx);
                            // yol ortasinda bonus: +4 sn ve 250 Cenox
                            if (cat != 5 || i % 2 == 1)
                            {
                                Vector3 bp = RoadPoint((cur + nx) * 0.5f, 0f, 25f);
                                GameObject bo = Prop(PrimitiveType.Cube, bp + Vector3.up * 1.4f, new Vector3(0.9f, 0.9f, 0.9f), new Color(1f, 0.9f, 0.2f));
                                bo.name = "bonus"; bo.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
                                foreach (Collider bc in bo.GetComponents<Collider>()) Destroy(bc);
                            }
                            cps.Add(nx); cur = nx;
                        }
                        float spd = cat == 1 ? Mathf.Lerp(16f, 24f, d / 5f) : cat == 3 ? Mathf.Lerp(14f, 21f, d / 5f) : Mathf.Lerp(13f, 18f, d / 5f);
                        timeMax = total * 1.35f / spd + 10f;
                        objective = cat == 1 ? "Kontrol noktalarına süre bitmeden ulaş" : cat == 3 ? "Tüm kontrol noktalarından geç" : "Kırılgan yükü hasar vermeden teslim et";
                        goal = cat == 5 ? Mathf.Lerp(350f, 150f, d / 5f) : 0f;   // teslimat: izin verilen hasar
                        Vector3 p0, dir; float hw;
                        if (Roads.Nearest(start, 50f, out p0, out dir, out hw, true)) { Vector3 to = cps[0] - start; if (Vector3.Dot(dir, to) < 0) dir = -dir; yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }
                        break;
                    }
                case 2:   // drift puani
                    {
                        start = City.MeetC + new Vector3(-60f, 0f, 30f); yaw = 90f;
                        goal = 300f + d * 250f;
                        timeMax = 75f;
                        objective = "Süre bitmeden drift puanı topla (buluşma alanında)";
                        break;
                    }
                case 4:   // polisten kacma
                    {
                        start = RoadPoint(Vector3.zero, 0f, 200f);
                        timeMax = 40f + d * 12f;
                        goal = Mathf.Min(5, 2 + d / 2);
                        objective = "Polise yakalanmadan süre bitene kadar dayan";
                        break;
                    }
                case 6:   // rampa atlama
                    {
                        start = Akrobasi.Start + new Vector3(0f, 0f, -20f); yaw = Akrobasi.Yaw;
                        goal = 1.2f + d * 0.35f;
                        timeMax = 90f;
                        objective = "Akrobasi parkında rampadan atla ve havada kal";
                        break;
                    }
            }
            timeLeft = timeMax;
            if (cps.Count > 0) Missions.I.SetTarget(cps[0], 8f, CatColors[cat], false, Loc.T(Cats[cat]) + " 1/" + cps.Count);
            else if (cat == 0) Missions.I.SetTarget(parkBox, 1.6f, CatColors[0], true, Loc.T("Park yeri"));
            else Missions.I.ClearTarget();
            Missions.I.objective = Loc.T(objective);
        }

        public void OnDrift(float raw)
        {
            if (!active || cat != 2) return;
            prog += raw;
        }

        void Finish(bool pass, string why)
        {
            Game g = Game.I;
            active = false;
            int stars = 0;
            if (pass)
            {
                float f = timeMax > 0f ? timeLeft / timeMax : 0f;
                if (cat == 2) stars = prog >= goal * 1.8f ? 3 : prog >= goal * 1.35f ? 2 : 1;
                else if (cat == 4) stars = car != null && car.health > 700f ? 3 : car != null && car.health > 400f ? 2 : 1;
                else if (cat == 6) stars = bestAir >= goal * 1.6f ? 3 : bestAir >= goal * 1.25f ? 2 : 1;
                else stars = f > 0.5f ? 3 : f > 0.25f ? 2 : 1;
                int prev = Stars(cat, lvl);
                int rw = Reward(Global(cat, lvl));
                if (prev > 0) rw = Mathf.RoundToInt(rw * 0.2f);
                else if (stars == 3) rw = Mathf.RoundToInt(rw * 1.5f);
                if (prev == 0) { Basarim.Add("bolum", 1); }
                if (stars > prev) { Basarim.Add("yildiz", stars - prev); PlayerPrefs.SetInt("bolum_" + cat + "_" + lvl, stars); }
                g.money += rw;
                Basarim.AddXp(50 + stars * 20);
                resReward = rw;
                if (Account.I != null) Account.I.MarkDirty();
                PlayerPrefs.Save();
            }
            resPass = pass; resStars = stars; resWhy = why ?? "";
            showResult = true;
            Clean();
            if (Wanted.I != null) Wanted.I.Clear();
        }

        void Clean()
        {
            foreach (GameObject o in props) if (o != null) Destroy(o);
            props.Clear(); cps.Clear();
            Gece.forceMin = -1; Hava.forceState = -1;
            Missions m = Missions.I;
            if (m != null) { m.external = false; m.objective = ""; m.timeLeft = 0f; m.ClearTarget(); }
        }

        public void Quit()
        {
            if (!active) return;
            active = false;
            Clean();
            if (Wanted.I != null) Wanted.I.Clear();
        }

        void Update()
        {
            if (!active) return;
            Game g = Game.I;
            if (g == null) return;
            if (g.state == GameState.Busted) { Finish(cat == 4 ? false : false, "polise yakalandın"); return; }
            if (g.state == GameState.Dead) { Finish(false, "öldün"); return; }
            if (g.state != GameState.Playing) return;
            if (!g.inCar || g.car != car || car == null) { Finish(false, "arabadan indin"); return; }
            if (!car.engineOn || car.health <= 0f) { Finish(false, "motor bozuldu"); return; }
            timeLeft -= Time.deltaTime;
            Missions.I.timeLeft = timeLeft;
            Vector3 p = car.transform.position;
            switch (cat)
            {
                case 0:
                    {
                        float ang = Mathf.Abs(Mathf.DeltaAngle(car.transform.eulerAngles.y, parkYaw));
                        float tol = Mathf.Lerp(12f, 6f, lvl / 8f);
                        foreach (GameObject o in props) if (o != null && o.activeSelf && Util.FlatDist(o.transform.position, p) < (o.transform.localScale.x > 1f ? 1.6f : 1.05f)) { Finish(false, "çarptın"); return; }
                        if (Util.FlatDist(p, parkBox) < 0.9f && ang < tol && car.Speed < 0.25f) { Finish(true, null); return; }
                        break;
                    }
                case 1:
                case 3:
                case 5:
                    if (cat == 5 && startHealth - car.health > goal) { Finish(false, "yük kırıldı"); return; }
                    if (Util.FlatDist(p, cps[cpIdx]) < 9f)
                    {
                        cpIdx++;
                        Sfx.UI(Sfx.pass, 0.6f);
                        if (cpIdx >= cps.Count) { Finish(true, null); return; }
                        Missions.I.SetTarget(cps[cpIdx], 8f, CatColors[cat], false, Loc.T(Cats[cat]) + " " + (cpIdx + 1) + "/" + cps.Count);
                    }
                    foreach (GameObject bo in props)
                        if (bo != null && bo.activeSelf && bo.name == "bonus")
                        {
                            bo.transform.Rotate(0f, 160f * Time.deltaTime, 0f, Space.World);
                            if (Util.FlatDist(bo.transform.position, p) < 4f) { bo.SetActive(false); timeLeft += 4f; Game.I.money += 250; Sfx.UI(Sfx.pickup, 0.8f); Game.I.Message("+4 sn  +" + Util.Money(250), 1.5f); }
                        }
                    Missions.I.objective = Loc.T(objective) + (cps.Count > 1 ? "  (" + cpIdx + "/" + cps.Count + ")" : "");
                    break;
                case 2:
                    Missions.I.objective = Loc.T("Drift puanı:") + " " + Mathf.RoundToInt((prog + car.driftScore) * 10f) + " / " + Mathf.RoundToInt(goal * 10f);
                    if (prog + car.driftScore >= goal && timeLeft > 0f && car.driftScore <= 0f) { Finish(true, null); return; }
                    if (prog >= goal) { Finish(true, null); return; }
                    break;
                case 4:
                    if (Wanted.I != null && Wanted.I.stars < goal) Wanted.I.SetStars((int)goal);
                    if (timeLeft <= 0f) { Finish(true, null); return; }
                    break;
                case 6:
                    bestAir = Mathf.Max(bestAir, car.airT);
                    Missions.I.objective = Loc.T("Havada kalma:") + " " + bestAir.ToString("0.0") + " / " + goal.ToString("0.0") + " sn";
                    if (bestAir >= goal && car.airT <= 0f) { Finish(true, null); return; }
                    break;
            }
            if (timeLeft <= 0f && cat != 4) Finish(false, "süre doldu");
        }

        // ---------------------------------------------------------------- sonuc paneli
        GUIStyle bs, ts, ls;

        void OnGUI()
        {
            if (!showResult) return;
            Game g = Game.I;
            if (g == null || g.state == GameState.Title) { showResult = false; return; }
            float S = Screen.height / 720f, W = Screen.width, H = Screen.height;
            if (bs == null || bs.fontSize != (int)(22 * S))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(22 * S), fontStyle = FontStyle.Bold };
                ts = new GUIStyle(GUI.skin.label) { fontSize = (int)(44 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                ls = new GUIStyle(GUI.skin.label) { fontSize = (int)(22 * S), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            }
            Rect r = new Rect(W * 0.5f - 320 * S, H * 0.14f, 640 * S, 420 * S);
            GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.94f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.color = resPass ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f);
            GUI.Label(new Rect(r.x, r.y + 16 * S, r.width, 60 * S), resPass ? Loc.T("BÖLÜM GEÇİLDİ!") : Loc.T("BAŞARISIZ"), ts);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y + 80 * S, r.width, 34 * S), Loc.T(Cats[cat]) + " " + (lvl + 1), ls);
            if (resPass)
            {
                GUIStyle st = new GUIStyle(ts) { fontSize = (int)(60 * S) };
                for (int i = 0; i < 3; i++)
                {
                    GUI.color = i < resStars ? new Color(1f, 0.82f, 0.15f) : new Color(1, 1, 1, 0.2f);
                    GUI.Label(new Rect(r.center.x - 120 * S + i * 80 * S, r.y + 120 * S, 80 * S, 80 * S), "★", st);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + 205 * S, r.width, 34 * S), "+" + Util.Money(resReward), ls);
            }
            else GUI.Label(new Rect(r.x + 20 * S, r.y + 140 * S, r.width - 40 * S, 80 * S), Loc.T(resWhy), ls);
            float bw = (r.width - 60 * S) / 3f, by = r.yMax - 90 * S;
            if (GUI.Button(new Rect(r.x + 20 * S, by, bw, 70 * S), Loc.T("TEKRAR"), bs)) { showResult = false; Begin(cat, lvl); }
            bool next = lvl + 1 < Counts[cat] && Unlocked(cat, lvl + 1);
            int nc = cat, nl = lvl + 1;
            if (!next && cat == 0 && ParkAll) { next = true; nc = 1; nl = 0; }
            if (next && GUI.Button(new Rect(r.x + 30 * S + bw, by, bw, 70 * S), Loc.T("SONRAKİ"), bs)) { showResult = false; Begin(nc, nl); }
            if (GUI.Button(new Rect(r.x + 40 * S + bw * 2, by, bw, 70 * S), Loc.T("KAPAT"), bs)) showResult = false;
        }
    }
}
