using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Ceyo City hikaye modu: 8 bagli gorev, diyaloglar, karakterler.</summary>
    public class Story : MonoBehaviour
    {
        public static Story I;
        public int progress;
        public bool active;
        public string title = "";
        public string speaker = "", line = "";
        public bool talking, tapNext;
        public Vector3 giverPos;
        public string giverLetter = "";
        public Color giverColor = Color.white;
        public bool giverVisible;
        float cooldown, timer;
        bool timed;
        Func<string> failCheck;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly HashSet<Vehicle> prot = new HashSet<Vehicle>();
        GameObject giverMarker;
        Vector3 dynTarget;
        Transform dynFollow;

        public class Npc
        {
            public string name;
            public Color color;
            public Transform root;
            public Person body;
            public Vector3 home;
            public Quaternion homeRot;
            public float waveCd;
            public readonly List<GameObject> extras = new List<GameObject>();
        }
        public readonly List<Npc> npcs = new List<Npc>();
        Npc talkNpc;

        public const int Count = 10;
        static readonly string[] Titles = { "Yeni Başlangıç", "Objektif", "Borç Tahsilatı", "Hırsız", "Gece Yarışı", "Zırhlı Minibüs", "Pusu", "Son Hesap", "Drift Kralı", "Son Takip" };
        static readonly string[] Givers = { "B", "S", "K", "B", "S", "K", "D", "B", "S", "D" };

        void Awake() { I = this; }

        public static Color ColorOf(string who)
        {
            if (who.StartsWith("Baran")) return new Color(1f, 0.6f, 0.2f);
            if (who.StartsWith("Selin")) return new Color(1f, 0.45f, 0.8f);
            if (who.StartsWith("Kemal")) return new Color(1f, 0.3f, 0.25f);
            if (who.StartsWith("Komiser")) return new Color(0.4f, 0.6f, 1f);
            if (who.StartsWith("Ceyo")) return new Color(0.5f, 1f, 0.5f);
            return new Color(0.9f, 0.9f, 0.9f);
        }

        // ---------------------------------------------------------------- yerler
        static Vector3 Garage { get { return new Vector3(City.BC(4) - 30.3f, City.CURB, City.BC(1) + 12f); } }
        static Vector3 GarageDrop { get { return new Vector3(City.R(4) + 5.25f, 0f, City.BC(1) - 14f); } }
        static Vector3 SelinPos { get { return new Vector3(City.BC(1) + 6f, City.CURB, City.BC(4) + 30.3f); } }
        static Vector3 KemalPos { get { return new Vector3(City.BC(4) - 6f, City.CURB, City.BC(5) - 30.3f); } }
        static Vector3 KemalDepot { get { return new Vector3(City.BC(4) + 6f, 0f, City.R(5) + 5.25f); } }
        static Vector3 DemirPos { get { return new Vector3(City.BC(5) + 10f, City.CURB, City.BC(4) - 30.3f); } }

        Vector3 GiverPos(int i)
        {
            switch (Givers[Mathf.Clamp(i, 0, Count - 1)])
            {
                case "S": return SelinPos;
                case "K": return KemalPos;
                case "D": return DemirPos;
                default: return Garage;
            }
        }

        public void Init()
        {
            progress = PlayerPrefs.GetInt("hikaye", 0);
            giverMarker = Prims.Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(2.6f, 1.6f, 2.6f), Mats.Fade(new Color(1f, 1f, 1f, 0.3f)));
            Prims.Part(PrimitiveType.Sphere, giverMarker.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.3f, 0.45f, 0.3f), Mats.Emit(new Color(1f, 0.85f, 0.3f), 1.6f));
            giverMarker.SetActive(false);
            SpawnNpcs();
        }

        // ---------------------------------------------------------------- karakterler
        void SpawnNpcs()
        {
            AddNpc("Baran", Garage, "erkek_3", null);
            AddNpc("Selin", SelinPos, "kadin_4", null);
            Npc k = AddNpc("Kemal Reis", KemalPos, "erkek_4", null);
            AddNpc("Komiser Demir", DemirPos, "erkek_11", null);
            // Kemal'in korumalari
            for (int i = 0; i < 2; i++)
            {
                GameObject gd = new GameObject("koruma");
                gd.transform.SetParent(k.root, false);
                gd.transform.localPosition = new Vector3(i == 0 ? -1.6f : 1.6f, 0f, -0.6f);
                Person b = Person.CreateNamed(gd.transform, i == 0 ? "erkek_6" : "erkek_9", new System.Random(77 + i));
                b.armed = true;
                k.extras.Add(gd);
            }
        }

        Npc AddNpc(string name, Vector3 giver, string model, string extra)
        {
            int bx = Mathf.Clamp(Mathf.RoundToInt(giver.x / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
            int bz = Mathf.Clamp(Mathf.RoundToInt(giver.z / City.PITCH + (City.N - 1) / 2f), 0, City.N - 1);
            Vector3 c = new Vector3(City.BC(bx), 0f, City.BC(bz));
            Vector3 toB = Util.Flat(c - giver);
            toB = Mathf.Abs(toB.x) > Mathf.Abs(toB.z) ? new Vector3(Mathf.Sign(toB.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(toB.z));
            Vector3 p = giver + toB * 1.5f;
            p.y = City.CURB;
            GameObject go = new GameObject("karakter_" + name);
            go.transform.position = p;
            go.transform.rotation = Quaternion.LookRotation(-toB);
            CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.3f;
            // konusma kamerasi icin cevreyi ac: yakin agac/bank/cop kutularini gizle
            foreach (Collider c2 in Physics.OverlapSphere(p, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                string nm = c2.gameObject.name;
                if (nm.StartsWith("p_tree") || nm.StartsWith("p_bench") || nm.StartsWith("p_trash") || nm.StartsWith("p_firehydrant") || nm.StartsWith("r_tree") || nm.StartsWith("r_bench") || nm.StartsWith("r_trash") || nm.StartsWith("r_hydrant"))
                    c2.gameObject.SetActive(false);
            }
            Npc n = new Npc { name = name, color = ColorOf(name), root = go.transform, home = p, homeRot = go.transform.rotation };
            n.body = Person.CreateNamed(go.transform, model, new System.Random(name.GetHashCode()));
            npcs.Add(n);
            return n;
        }

        Npc FindNpc(string who)
        {
            if (string.IsNullOrEmpty(who)) return null;
            foreach (Npc n in npcs) if (who.StartsWith(n.name.Split(' ')[0])) return n;
            return null;
        }

        Npc NearestNpc(float r)
        {
            Npc best = null;
            float bd = r;
            Vector3 pp = Game.I.PlayerPos;
            foreach (Npc n in npcs)
            {
                if (n.root == null || !n.root.gameObject.activeSelf) continue;
                float d = Util.FlatDist(n.root.position, pp);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        void UpdateNpcs()
        {
            Game g = Game.I;
            Vector3 pp = g.PlayerPos;
            string cur = progress < Count ? Givers[progress] : "";
            foreach (Npc n in npcs)
            {
                if (n.root == null) continue;
                bool show = !(n.name.StartsWith("Kemal") && progress >= 6);
                if (n.root.gameObject.activeSelf != show) n.root.gameObject.SetActive(show);
                if (!show) continue;
                float d = Util.FlatDist(n.root.position, pp);
                Quaternion want = n.homeRot;
                if (d < 12f || (talking && n == talkNpc))
                {
                    Vector3 to = Util.Flat(pp - n.root.position);
                    if (to.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(to);
                }
                n.root.rotation = Quaternion.Slerp(n.root.rotation, want, Time.deltaTime * 4f);
                n.waveCd -= Time.deltaTime;
                bool giver = n.name.StartsWith(cur == "B" ? "Baran" : cur == "S" ? "Selin" : cur == "K" ? "Kemal" : cur == "D" ? "Komiser" : "#");
                if (giver && !active && d < 16f && d > 4f && n.waveCd <= 0f && n.body != null)
                {
                    n.waveCd = 9f;
                    n.body.Wave();
                }
            }
        }

        void CineCam(Vector3 look, Vector3 over, bool snap)
        {
            Game g = Game.I;
            Vector3 d = Util.Flat(look - over);
            if (d.sqrMagnitude < 0.01f) d = Vector3.forward;
            d.Normalize();
            Vector3 right = new Vector3(d.z, 0f, -d.x);
            Vector3 pos = over - d * 1.15f + right * 0.5f + Vector3.up * 0.1f;
            RaycastHit h;
            if (Physics.Linecast(look, pos, out h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null && h.collider.GetComponent<CapsuleCollider>() == null)
                pos = over - d * 1.15f - right * 0.5f + Vector3.up * 0.1f;
            Transform ct = g.cam.transform;
            float k = snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f);
            ct.position = Vector3.Lerp(ct.position, pos, k);
            ct.rotation = Quaternion.Slerp(ct.rotation, Quaternion.LookRotation(look - ct.position), k);
            g.cam.fieldOfView = Mathf.Lerp(g.cam.fieldOfView, 48f, k);
        }

        public bool Protected(Vehicle v) { return v != null && prot.Contains(v); }

        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            UpdateNpcs();
            giverVisible = !active && progress < Count && Time.time > cooldown && !Online.InRoom;
            if (giverVisible)
            {
                giverPos = GiverPos(progress);
                giverLetter = Givers[progress];
                giverColor = ColorOf(giverLetter == "B" ? "Baran" : giverLetter == "S" ? "Selin" : giverLetter == "K" ? "Kemal" : "Komiser");
                if (!giverMarker.activeSelf) giverMarker.SetActive(true);
                giverMarker.transform.position = giverPos + Vector3.up * 1.6f;
                if (g.state == GameState.Playing && Util.FlatDist(giverPos, g.PlayerPos) < (g.inCar ? 5f : 2.4f) && (!g.inCar || g.car.Speed < 4f) && Wanted.I.stars == 0 && !Missions.I.Busy)
                    Begin(progress);
                else if (g.state == GameState.Playing && Wanted.I.stars > 0 && Util.FlatDist(giverPos, g.PlayerPos) < 5f && Time.frameCount % 120 == 0)
                    g.Message("Polis peşindeyken görev başlamaz!", 1.5f);
            }
            else if (giverMarker.activeSelf) giverMarker.SetActive(false);

            if (!active) return;
            if (dynFollow != null)
            {
                dynTarget = dynFollow.position;
                Missions.I.target = dynTarget;
            }
            if (timed && g.state == GameState.Playing)
            {
                timer -= Time.deltaTime;
                Missions.I.timeLeft = Mathf.Max(0.01f, timer);
                if (timer <= 0f) { Fail("Süre doldu!"); return; }
            }
            if (failCheck != null)
            {
                string f = failCheck();
                if (f != null) Fail(f);
            }
        }

        void Begin(int i)
        {
            active = true;
            title = Titles[i];
            timed = false;
            failCheck = null;
            dynFollow = null;
            Missions.I.external = true;
            Game.I.Big(Loc.T(title).ToUpper(), new Color(1f, 0.85f, 0.25f), 2.5f);
            Sfx.UI(Sfx.pickup, 0.8f);
            IEnumerator e;
            switch (i)
            {
                case 0: e = M1(); break;
                case 1: e = M2(); break;
                case 2: e = M3(); break;
                case 3: e = M4(); break;
                case 4: e = M5(); break;
                case 5: e = M6(); break;
                case 6: e = M7(); break;
                case 7: e = M8(); break;
                case 8: e = M9(); break;
                default: e = M10(); break;
            }
            StartCoroutine(e);
        }

        // ---------------------------------------------------------------- yardimcilar
        IEnumerator Say(params string[] lines)
        {
            Game g = Game.I;
            talking = true;
            if (g.inCar && g.car != null) { g.car.throttle = 0f; g.car.brake = 1f; g.car.nitroIn = false; }
            g.SetState(GameState.Cutscene);
            talkNpc = NearestNpc(13f);
            if (talkNpc != null)
            {
                g.rig.manual = true;
                if (!g.inCar)
                {
                    Vector3 to = Util.Flat(talkNpc.root.position - g.player.transform.position);
                    if (to.sqrMagnitude > 0.01f) g.player.transform.rotation = Quaternion.LookRotation(to);
                }
            }
            bool first = true;
            foreach (string l in lines)
            {
                int c = l.IndexOf(':');
                speaker = c > 0 ? l.Substring(0, c) : "";
                line = c > 0 ? l.Substring(c + 1).Trim() : l;
                tapNext = false;
                float t = 0f, dur = 2.4f + line.Length * 0.055f;
                bool me = speaker.StartsWith("Ceyo");
                if (talkNpc != null && first && talkNpc.body != null) talkNpc.body.Wave();
                yield return null;
                while (!tapNext && t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    if (talkNpc != null)
                    {
                        Vector3 ph = g.PlayerPos + Vector3.up * (g.inCar ? 1.3f : 1.55f);
                        Vector3 nh = talkNpc.root.position + Vector3.up * 1.55f;
                        if (me) CineCam(ph, nh, first); else CineCam(nh, ph, first);
                        first = false;
                    }
                    yield return null;
                }
            }
            speaker = line = "";
            talking = false;
            if (talkNpc != null)
            {
                g.rig.manual = false;
                g.rig.SnapBehind();
                talkNpc = null;
            }
            if (g.state == GameState.Cutscene) g.SetState(GameState.Playing);
        }

        IEnumerator Until(Func<bool> cond)
        {
            while (!cond()) yield return null;
        }

        IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.deltaTime; yield return null; }
        }

        void Obj(string text, Vector3? target = null, float radius = 4f, float time = 0f)
        {
            Missions m = Missions.I;
            m.objective = text;
            dynFollow = null;
            if (target.HasValue) m.SetTarget(target.Value, radius);
            else m.ClearTarget();
            if (time > 0f) { timed = true; timer = time; m.timeLeft = time; }
            else { timed = false; m.timeLeft = 0f; }
        }

        /// <summary>Hedefi gunceller ama sureyi ellemez.</summary>
        void ObjKeep(string text, Vector3 target, float radius)
        {
            Missions m = Missions.I;
            m.objective = text;
            dynFollow = null;
            m.SetTarget(target, radius);
        }

        void Follow(string text, Transform t)
        {
            Obj(text, t.position, 0f, 0f);
            Missions.I.HideMarker();
            dynFollow = t;
        }

        static bool Near(Vector3 p, float r) { return Util.FlatDist(Game.I.PlayerPos, p) < r; }
        static bool InCar(Vehicle v) { return Game.I.inCar && Game.I.car == v && v != null; }

        void ClearArea(Vector3 p, float r)
        {
            foreach (Collider c in Physics.OverlapSphere(p + Vector3.up, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Rigidbody rb = c.attachedRigidbody;
                if (rb == null) continue;
                Vehicle v = rb.GetComponent<Vehicle>();
                if (v != null && v != Game.I.car && !prot.Contains(v)) Destroy(v.gameObject);
            }
        }

        Vehicle Car(string model, Vector3 p, float yaw)
        {
            ClearArea(p, 3.5f);
            CarDef d = CarLib.Find(model) ?? CarLib.Starter;
            Vehicle v = CarLib.Spawn(d, p + Vector3.up * 0.4f, yaw);
            v.isParked = true; v.handbrake = 1f; v.brake = 1f;
            prot.Add(v);
            spawned.Add(v.gameObject);
            return v;
        }

        Vehicle LaneCar(string model, float minD, float maxD)
        {
            Game g = Game.I;
            for (int t = 0; t < 60; t++)
            {
                int ti, tj, dir, lane;
                Vector3 pos;
                City.RandomLane(g.rnd, out ti, out tj, out dir, out lane, out pos);
                float d = Util.FlatDist(pos, g.PlayerPos);
                if (d < minD || d > maxD) continue;
                if (!Util.Free(pos, 2.4f)) continue;
                Vector3 f = City.Dir(dir);
                Vehicle v = Car(model, pos, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                v.isParked = false; v.handbrake = 0f; v.brake = 0f;
                TrafficAI ai = v.gameObject.AddComponent<TrafficAI>();
                ai.Begin(ti, tj, dir, lane);
                return v;
            }
            return Car(model, Game.I.PlayerPos + Vector3.forward * 80f, 0f);
        }

        List<Gunman> Gang(Vector3 c, int n, bool hostile, float radius)
        {
            List<Gunman> l = new List<Gunman>();
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + 0.3f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * (0.6f + 0.4f * (i % 2));
                Gunman gm = Gunman.Spawn(p, Faction.Gang, Mathf.Atan2(c.x - p.x, c.z - p.z) * Mathf.Rad2Deg);
                gm.mission = true;
                gm.hostile = hostile;
                l.Add(gm);
                spawned.Add(gm.gameObject);
            }
            return l;
        }

        static int Alive(List<Gunman> l)
        {
            int n = 0;
            foreach (Gunman g in l) if (g != null && !g.dead) n++;
            return n;
        }

        Pedestrian Extra(Vector3 p, float yaw)
        {
            Pedestrian ped = Pedestrian.Spawn(Game.I.rnd, 0, 0, 0, 0f);
            ped.enabled = false;
            ped.keep = true;
            ped.transform.position = p;
            ped.transform.rotation = Quaternion.Euler(0, yaw, 0);
            spawned.Add(ped.gameObject);
            return ped;
        }

        void EjectDriver(Vehicle v)
        {
            FleeAI f = v.GetComponent<FleeAI>(); if (f != null) Destroy(f);
            TrafficAI t = v.GetComponent<TrafficAI>(); if (t != null) Destroy(t);
            RaceAI r = v.GetComponent<RaceAI>(); if (r != null) Destroy(r);
            v.throttle = 0f; v.brake = 1f; v.handbrake = 1f;
            Vector3 dp = v.transform.TransformPoint(new Vector3(-(v.width * 0.5f + 0.9f), 0.2f, 0.4f));
            Pedestrian d = Pedestrian.Spawn(Game.I.rnd, 0, 0, 0, 0f);
            d.transform.position = new Vector3(dp.x, Mathf.Max(0f, dp.y), dp.z);
            d.Flee(v.transform.position);
        }

        bool Stopped(Vehicle v, ref float t)
        {
            if (v == null) return true;
            if (v.Speed < 1.5f && Util.FlatDist(v.transform.position, Game.I.PlayerPos) < 14f) t += Time.deltaTime; else t = 0f;
            return t > 1.8f || v.health < 200f || v.exploded || !v.engineOn;
        }

        void Complete(int reward, string extra = null)
        {
            Game g = Game.I;
            StopAllCoroutines();
            g.AddMoney(reward);
            g.missionsDone++;
            g.Big("GÖREV TAMAM\n+" + Util.Money(reward), new Color(0.4f, 1f, 0.4f), 3.5f);
            if (!string.IsNullOrEmpty(extra)) g.Message(extra, 4f);
            Sfx.UI(Sfx.pass, 1f);
            progress++;
            PlayerPrefs.SetInt("hikaye", progress);
            PlayerPrefs.Save();
            End(false);
            Invoke("NextCall", 5f);
        }

        /// <summary>Kurucu paneli: hikaye gorevlerini ve gorev sayacini sifirla (bastan basla).</summary>
        public void ResetAll()
        {
            StopAllCoroutines();
            CancelInvoke();
            if (active) End(false);
            progress = 0;
            PlayerPrefs.SetInt("hikaye", 0);
            if (Game.I != null) Game.I.missionsDone = 0;
            PlayerPrefs.Save();
            if (Account.I != null) Account.I.MarkDirty();
            if (Game.I != null) Game.I.Big("GÖREVLER SIFIRLANDI", new Color(1f, 0.6f, 0.3f), 3f);
        }

        /// <summary>Kurucu paneli: tum hikaye gorevlerini bitmis say.</summary>
        public void FinishAll()
        {
            StopAllCoroutines();
            CancelInvoke();
            if (active) End(false);
            progress = Count;
            PlayerPrefs.SetInt("hikaye", progress);
            PlayerPrefs.Save();
            Game.I.Big("TÜM GÖREVLER TAMAM", new Color(1f, 0.85f, 0.25f), 3f);
        }

        public void Fail(string why)
        {
            if (!active) return;
            StopAllCoroutines();
            Game.I.Big("GÖREV BAŞARISIZ", new Color(1f, 0.35f, 0.3f), 2.8f);
            Game.I.Message(why + "\nTekrar denemek için işaretli noktaya dön.", 3.5f);
            Sfx.UI(Sfx.fail, 0.9f);
            End(true);
        }

        public void OnPlayerDown()
        {
            if (active) Fail("Görev başarısız oldu.");
        }

        public void OnKill(Gunman g) { }

        /// <summary>Hikaye gorevindeki dusmanlara ates etmek polisi cagirmaz.</summary>
        public static bool MissionTarget(Transform t)
        {
            if (t == null || I == null || !I.active) return false;
            Gunman gm = t.GetComponentInParent<Gunman>();
            return gm != null && gm.mission;
        }

        void End(bool failed)
        {
            if (talkNpc != null) { Game.I.rig.manual = false; Game.I.rig.SnapBehind(); talkNpc = null; }
            active = false;
            talking = false;
            speaker = line = "";
            driftActive = false;
            if (photoHandler != null) { PhotoMode.OnPhoto -= photoHandler; photoHandler = null; }
            if (Missions.I != null) Missions.I.raceCps = null;
            timed = false;
            failCheck = null;
            dynFollow = null;
            cooldown = Time.time + (failed ? 4f : 8f);
            Missions m = Missions.I;
            m.external = false;
            m.objective = "";
            m.timeLeft = 0f;
            m.ClearTarget();
            if (Game.I.state == GameState.Cutscene) Game.I.SetState(GameState.Playing);
            Game g = Game.I;
            foreach (GameObject o in spawned)
            {
                if (o == null) continue;
                Vehicle v = o.GetComponent<Vehicle>();
                if (v != null && v == g.car) { Population.I.Release(v); continue; }
                if (v != null && !failed && Util.InView(g.cam, v.transform.position)) { Population.I.Release(v); RemoveAI(v); continue; }
                Destroy(o);
            }
            spawned.Clear();
            prot.Clear();
        }

        static void RemoveAI(Vehicle v)
        {
            FleeAI f = v.GetComponent<FleeAI>(); if (f != null) Destroy(f);
            RaceAI r = v.GetComponent<RaceAI>(); if (r != null) Destroy(r);
            v.throttle = 0f; v.brake = 1f;
        }

        // ================================================================ GOREVLER
        IEnumerator M1()
        {
            Game g = Game.I;
            yield return Say(
                "Baran: Ceyo! Kaç yıl oldu be? Gel bakalım!",
                "Ceyo: Uzun hikâye. İş lazım Baran, cebimde 500 lira var.",
                "Baran: O Bavaro'yu senin için hazırladım. Ama önce eski ellerin duruyor mu görelim.",
                "Baran: Şehrin içinden kontrol noktaları koydum. Süre dolmadan hepsinden geç!");
            Vehicle car = g.inCar ? g.car : null;
            if (car == null)
            {
                Vehicle near = null;
                float best = 40f;
                foreach (Collider c in Physics.OverlapSphere(g.PlayerPos, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Vehicle v = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Vehicle>() : null;
                    if (v == null || v.isPolice) continue;
                    float d = Util.FlatDist(v.transform.position, g.PlayerPos);
                    if (d < best) { best = d; near = v; }
                }
                car = near != null ? near : Car("bavaro_m", GarageDrop, 0f);
                Obj("Arabaya bin", car.transform.position, 3f);
                yield return Until(() => g.inCar);
            }
            List<Vector3> cps = Missions.RaceRoute(4, 1, 0, 6, g.rnd);
            float len = Util.FlatDist(g.PlayerPos, cps[0]);
            for (int i = 1; i < cps.Count; i++) len += Util.FlatDist(cps[i - 1], cps[i]);
            failCheck = () => !g.inCar ? "Arabadan indin!" : null;
            for (int c = 3; c > 0; c--) { g.Big(c.ToString(), Color.white, 0.9f); Sfx.UI(Sfx.pickup, 0.6f); yield return Wait(1f); }
            g.Big("BAŞLA!", new Color(0.4f, 1f, 0.4f), 1f);
            timed = true; timer = len / 13f + 25f;
            int pi = 0;
            while (pi < cps.Count)
            {
                if (Near(cps[pi], 10f)) { pi++; Sfx.UI(Sfx.pickup, 0.45f); if (pi >= cps.Count) break; }
                ObjKeep("Kontrol noktası " + (pi + 1) + "/" + cps.Count, cps[pi], 7f);
                Missions.I.raceCps = cps; Missions.I.raceIdx = pi;
                yield return null;
            }
            Missions.I.raceCps = null;
            timed = false; Missions.I.timeLeft = 0f;
            failCheck = null;
            Obj("Baran'ın garajına dön", GarageDrop, 5f);
            yield return Until(() => Near(GarageDrop, 7f) && (!g.inCar || g.car.Speed < 4f));
            yield return Say(
                "Baran: İşte bu! Hâlâ eski Ceyo'sun.",
                "Baran: Al bakalım payını. Bir arkadaşım Selin seni arayacak. İyi kızdır... çoğu zaman.");
            Complete(2500, "Telefonuna bak: Selin arayacak.");
        }

        Action<Camera> photoHandler;

        static bool Visible(Camera c, Vector3 p, float maxD)
        {
            if (c == null) return false;
            Vector3 vp = c.WorldToViewportPoint(p);
            if (vp.z <= 0f || vp.z > maxD || vp.x < 0.08f || vp.x > 0.92f || vp.y < 0.08f || vp.y > 0.92f) return false;
            RaycastHit h;
            if (Physics.Linecast(c.transform.position, p, out h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null && Vector3.Distance(h.point, p) > 2.5f)
                return false;
            return true;
        }

        IEnumerator M2()
        {
            Game g = Game.I;
            yield return Say(
                "Selin: Demek Baran'ın meşhur Ceyo'su sensin.",
                "Selin: Liman Çetesi'nin patronu yeni bir spor araba almış. Plakasını görmem lazım.",
                "Selin: Telefonunun kamerasıyla arabanın fotoğrafını çek. Sakın fark edilme.",
                "Ceyo: Fotoğrafçılık da öğrendik yani.");
            Vector3 spot = new Vector3(City.BC(2) + 8.5f, City.CURB, City.BC(4) + 14f);
            Vehicle tgt = Car("g_carbonizzare", spot, 180f);
            List<Gunman> guards = Gang(spot + new Vector3(-4f, 0f, -5f), 2, false, 2.2f);
            failCheck = () => tgt == null || tgt.exploded ? "Araba hurda oldu, fotoğraf işe yaramaz!" : null;
            Obj("Liman Çetesi'nin arabasını bul", spot, 4f);
            yield return Until(() => Near(spot, 45f));
            bool shot = false;
            photoHandler = (c) =>
            {
                if (tgt != null && Visible(c, tgt.transform.position + Vector3.up * 0.7f, 45f)) { shot = true; g.Message("Kare tamam! Plaka net görünüyor.", 2.5f); }
                else g.Message("Araba karede değil ya da çok uzak!", 2.2f);
            };
            PhotoMode.OnPhoto += photoHandler;
            Obj("Telefon > Kamera: arabanın fotoğrafını çek", spot, 4f);
            yield return Until(() => shot);
            PhotoMode.OnPhoto -= photoHandler;
            photoHandler = null;
            yield return Until(() => g.state == GameState.Playing);
            yield return Wait(0.6f);
            g.Big("FARK EDİLDİN!", new Color(1f, 0.4f, 0.3f), 1.8f);
            g.Message("Çeteci: Hey! Sen fotoğraf mı çekiyorsun?! Yakalayın şunu!", 3f);
            foreach (Gunman gm in guards) if (gm != null) gm.hostile = true;
            Obj("Çetecilerden kaç (150 m uzaklaş)");
            yield return Until(() => Util.FlatDist(g.PlayerPos, spot) > 150f);
            Obj("Fotoğrafı Selin'e götür (polis peşindeyken olmaz)", SelinPos, 3f);
            yield return Until(() => Near(SelinPos, 4f) && (!g.inCar || g.car.Speed < 3f) && Wanted.I.stars == 0);
            yield return Say(
                "Selin: Mükemmel kare! Plaka da net.",
                "Selin: Kemal Reis seninle tanışmak istiyor. Şehrin yarısı onun.",
                "Selin: Dikkatli ol Ceyo. Kemal kimseye borçlu kalmaz... ama herkesi borçlu bırakır.");
            Complete(6000, "Kemal Reis seni arayacak.");
        }

        IEnumerator M3()
        {
            Game g = Game.I;
            yield return Say(
                "Kemal Reis: Baran'ın çırağı... Otur bakalım.",
                "Kemal Reis: Liman Çetesi bana elli bin borçlu. Git, parayı al.",
                "Kemal Reis: Konuşarak olmazsa, al şunu. Kullanmayı bilirsin herhalde.");
            g.hasGun = true;
            g.ammo += 48;
            g.SaveGear();
            g.Message("Tabanca + 48 mermi! Yayayken ATEŞ tuşuyla ateş et.", 4f);
            Vector3 hang = new Vector3(City.BC(4), City.CURB, City.BC(2));
            ClearArea(hang, 9f);
            List<Gunman> gang = Gang(hang, 4, false, 5f);
            Obj("Liman Çetesi'nin otoparkına git", hang, 5f);
            yield return Until(() => Near(hang, 28f));
            foreach (Gunman gm in gang) if (gm != null) gm.hostile = true;
            yield return Say("Çeteci: Kemal'in köpeği mi geldi? Vurun şunu!");
            while (Alive(gang) > 0)
            {
                Obj("Çeteyi temizle (" + (4 - Alive(gang)) + "/4)");
                yield return null;
            }
            GameObject bag = Prims.Part(PrimitiveType.Cube, null, hang + Vector3.up * 0.5f, new Vector3(0.6f, 0.4f, 0.3f), Mats.Emit(new Color(0.2f, 0.9f, 0.3f), 1.2f));
            spawned.Add(bag);
            Obj("Para çantasını al", hang, 1.5f);
            yield return Until(() => Near(hang, g.inCar ? 3.5f : 2f));
            Destroy(bag);
            Sfx.UI(Sfx.cash, 0.8f);
            Obj("Parayı Kemal Reis'e götür (polis peşindeyken olmaz)", KemalPos, 3f);
            yield return Until(() => Near(KemalPos, 4.5f) && Wanted.I.stars == 0 && (!g.inCar || g.car.Speed < 4f));
            yield return Say(
                "Kemal Reis: Hepsi burada. İşini biliyorsun evlat.",
                "Kemal Reis: Daha büyük işler gelecek. Seni ararım.");
            Complete(10000, "Haritada B işaretine git: Baran");
        }

        IEnumerator M4()
        {
            Game g = Game.I;
            yield return Say(
                "Baran: Ceyo! Garajdan müşterinin Fiamma'sını çaldılar!",
                "Baran: Takip cihazı çalışıyor, hâlâ yakında. Durdur o herifi!");
            Vehicle thief = LaneCar("g_carbonizzare", 70f, 140f);
            TrafficAI ta = thief.GetComponent<TrafficAI>(); if (ta != null) Destroy(ta);
            thief.gameObject.AddComponent<FleeAI>().Begin(0.66f);
            thief.health = 700f;
            failCheck = () => thief == null ? "Hırsız kayboldu!" : null;
            Follow("Çalıntı Fiamma'yı durdur!", thief.transform);
            timed = true; timer = 160f;
            float st = 0f;
            yield return Until(() => Stopped(thief, ref st));
            timed = false; Missions.I.timeLeft = 0f;
            if (thief.exploded)
            {
                yield return Say("Baran: Araba yandı ama hırsızın da işi bitti. Neyse, sigorta öder!");
                Complete(4000, "Haritada S işaretine git: Selin");
                yield break;
            }
            EjectDriver(thief);
            thief.engineOn = true;
            thief.health = Mathf.Max(thief.health, 450f);
            failCheck = () => thief == null || thief.exploded ? "Fiamma hurda oldu!" : null;
            Obj("Fiamma'ya bin");
            dynFollow = thief.transform;
            yield return Until(() => InCar(thief));
            Obj("Fiamma'yı garaja geri getir", GarageDrop, 5f);
            yield return Until(() => InCar(thief) && Near(GarageDrop, 6f) && thief.Speed < 4f);
            yield return Say("Baran: Kardeşim sen var ya... Müşteri sana bayılacak.");
            Complete(8000, "Haritada S işaretine git: Selin");
        }

        IEnumerator M5()
        {
            Game g = Game.I;
            yield return Say(
                "Selin: Kemal'in yeğeni Tolga bu gece yarış düzenliyor.",
                "Selin: Kazanırsan Kemal'in gözüne girersin. Kaybedersen... kaybetme.");
            Vector3 start = City.Node(2, 1) + City.Dir(0) * 14f + City.RightOf(0) * 1.75f;
            Obj("Yarış başlangıcına arabayla gel", start, 6f);
            yield return Until(() => g.inCar && Near(start, 7f) && g.car.Speed < 6f);
            // rota
            List<Vector3> cps = Missions.RaceRoute(2, 1, 0, 10, g.rnd);
            List<RaceAI> rivals = new List<RaceAI>();
            string[] rm = { "g_dominator_gtx", "g_alpha" };
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = start + City.RightOf(0) * (k == 0 ? 3.5f : -3.5f) - City.Dir(0) * 5f;
                Vehicle rv = Car(rm[k], p, Mathf.Atan2(City.Dir(0).x, City.Dir(0).z) * Mathf.Rad2Deg);
                rv.isParked = false; rv.handbrake = 0f; rv.brake = 0f;
                RaceAI ai = rv.gameObject.AddComponent<RaceAI>();
                ai.Begin(cps, k == 0 ? 0.74f : 0.79f);
                rivals.Add(ai);
            }
            yield return Say("Tolga: Yeni çocuk sen misin? Arkamızdan toz yutarsın!");
            for (int c = 3; c > 0; c--) { g.Big(c.ToString(), Color.white, 0.9f); Sfx.UI(Sfx.pickup, 0.6f); yield return Wait(1f); }
            g.Big("BAŞLA!", new Color(0.4f, 1f, 0.4f), 1f);
            foreach (RaceAI r in rivals) r.go = true;
            int pi = 0;
            failCheck = () =>
            {
                foreach (RaceAI r in rivals) if (r != null && r.finished) return "Yarışı kaybettin!";
                return null;
            };
            while (pi < cps.Count)
            {
                if (g.inCar && Near(cps[pi], 10f)) { pi++; Sfx.UI(Sfx.pickup, 0.4f); if (pi >= cps.Count) break; }
                int rank = 1;
                foreach (RaceAI r in rivals)
                    if (r != null && (r.next > pi || (r.next == pi && Util.FlatDist(r.transform.position, cps[pi]) < Util.FlatDist(g.PlayerPos, cps[pi])))) rank++;
                Obj("Yarış: " + (pi + 1) + "/" + cps.Count + "   Sıra: " + rank + "/3", cps[pi], 7f);
                Missions.I.raceCps = cps; Missions.I.raceIdx = pi;
                yield return null;
            }
            failCheck = null;
            Missions.I.raceCps = null;
            foreach (RaceAI r in rivals) if (r != null) r.go = false;
            yield return Say(
                "Tolga: Hile yaptın! Kesin hile yaptın!",
                "Selin: Hile yok Tolga, adam senden iyi sürüyor. Kabul et.");
            Complete(12000, "Haritada K işaretine git: Kemal Reis");
        }

        IEnumerator M6()
        {
            Game g = Game.I;
            yield return Say(
                "Kemal Reis: Bankanın zırhlı minibüsü her gün aynı saatte çıkar.",
                "Kemal Reis: Önünü kes, minibüsü al ve depoma getir.",
                "Kemal Reis: Polis peşine düşecek. Hazırlıklı ol.");
            Vehicle van = LaneCar("merk_kurier", 90f, 170f);
            van.health = 2600f;
            failCheck = () => van == null || van.exploded ? "Minibüs patladı, para yandı!" : null;
            Follow("Zırhlı minibüsü bul", van.transform);
            yield return Until(() => van != null && Util.FlatDist(van.transform.position, g.PlayerPos) < 35f);
            TrafficAI ta = van.GetComponent<TrafficAI>(); if (ta != null) Destroy(ta);
            van.gameObject.AddComponent<FleeAI>().Begin(0.9f);
            g.Message("Minibüs kaçıyor! Durdur onu!", 2.5f);
            Follow("Minibüsü durdur!", van.transform);
            float st = 0f;
            yield return Until(() =>
            {
                if (van.Speed < 1.5f && Util.FlatDist(van.transform.position, g.PlayerPos) < 14f) st += Time.deltaTime; else st = 0f;
                return st > 1.8f || van.health < 1300f || !van.engineOn;
            });
            EjectDriver(van);
            van.engineOn = true;
            van.health = Mathf.Max(van.health, 900f);
            Obj("Minibüse bin");
            dynFollow = van.transform;
            yield return Until(() => InCar(van));
            Wanted.I.SetStars(2);
            Obj("Polisten kurtul");
            yield return Until(() => Wanted.I.stars == 0);
            Obj("Minibüsü Kemal'in deposuna götür", KemalDepot, 6f);
            yield return Until(() => InCar(van) && Near(KemalDepot, 7f) && van.Speed < 4f);
            yield return Say(
                "Kemal Reis: Hah! İşte benim adamım!",
                "Kemal Reis: Bu gece limanda büyük bir iş var. Seni çağıracağım...");
            Complete(25000, "Haritada D işaretine git: Komiser Demir");
        }

        IEnumerator M7()
        {
            Game g = Game.I;
            yield return Say(
                "Komiser Demir: Bak sen... Kemal'in yeni gözdesi.",
                "Komiser Demir: Sana bir sır vereyim: Kemal bu gece seni güneydoğudaki parkta temizleyecek.",
                "Ceyo: Neden bana söylüyorsun?",
                "Komiser Demir: Çünkü Kemal bana da borçlu. Al bu çelik yeleği. Git ve hayatta kal.");
            g.armor = 100f;
            g.SaveGear();
            Vector3 meet = new Vector3(City.BC(6), City.CURB, City.BC(0));
            Obj("Güneydoğu parkındaki buluşma noktasına git", meet, 4f);
            yield return Until(() => Near(meet, 20f));
            List<Gunman> gang = Gang(meet, 5, true, 13f);
            yield return Say("Ceyo: Tuzak! Demir haklıymış!");
            while (Alive(gang) > 0)
            {
                Obj("Pusudan sağ çık (" + (5 - Alive(gang)) + "/5)");
                yield return null;
            }
            Obj("Baran'ın garajına kaç", Garage, 4f);
            yield return Until(() => Near(Garage, 6f) && (!g.inCar || g.car.Speed < 4f));
            yield return Say(
                "Baran: Ceyo! Ne oldu sana böyle?!",
                "Ceyo: Kemal beni öldürmeye çalıştı. Bu iş burada bitmez.",
                "Baran: O zaman bitirelim. Hazırlan.");
            Complete(15000, "Haritada B işaretine git: Son Hesap");
        }

        IEnumerator M8()
        {
            Game g = Game.I;
            yield return Say(
                "Baran: Kemal kuzeybatıdaki malikanesinde, adamlarıyla saklanıyor.",
                "Baran: Sana fazladan mermi ve zırh ayarladım.",
                "Baran: Bu şehir artık onun değil Ceyo. Senin.",
                "Ceyo: Bitecek.");
            g.hasGun = true;
            g.ammo += 80;
            g.armor = 100f;
            g.SaveGear();
            Vector3 m = new Vector3(City.BC(0), City.CURB, City.BC(6));
            List<Gunman> guards = Gang(m, 6, false, 15f);
            Vehicle kc = Car("g_granger", new Vector3(City.R(1) - 5.25f, 0f, City.BC(6) + 12f), 180f);
            failCheck = () => kc == null ? "Kemal kayboldu!" : null;
            Obj("Kemal'in malikanesine git", m, 6f);
            yield return Until(() => Near(m, 34f));
            foreach (Gunman gm in guards) if (gm != null) gm.hostile = true;
            while (Alive(guards) > 0)
            {
                Obj("Korumaları etkisiz hale getir (" + (6 - Alive(guards)) + "/6)");
                yield return null;
            }
            kc.isParked = false; kc.handbrake = 0f; kc.brake = 0f;
            kc.health = 900f;
            kc.gameObject.AddComponent<FleeAI>().Begin(0.72f);
            g.Big("KEMAL KAÇIYOR!", new Color(1f, 0.35f, 0.25f), 2f);
            Follow("Kemal Reis'in arabasını durdur!", kc.transform);
            float st = 0f;
            yield return Until(() => Stopped(kc, ref st));
            Wanted.I.Clear();
            yield return Say(
                "Kemal Reis: Dur! Anlaşabiliriz Ceyo!",
                "Ceyo: Anlaşma bitti Kemal.",
                "Komiser Demir: (telsiz) Kemal Reis gözaltına alındı. Şehir sana emanet, Ceyo.",
                "Baran: Hoş geldin eve, kardeşim.");
            Complete(100000, "Kemal bitti. Selin seni arayacak.");
        }

        // ---------------------------------------------------------------- yeni gorevler (hikaye sonrasi)
        float driftTotal;
        bool driftActive;

        public void OnDrift(float score)
        {
            if (driftActive) driftTotal += score;
        }

        IEnumerator M9()
        {
            Game g = Game.I;
            yield return Say(
                "Selin: Kemal içeride ama yeğeni Tolga rahat durmuyor.",
                "Tolga: Yarışta şanslıydın. Bir de drift'te görelim seni!",
                "Tolga: İki dakikada 3000 drift puanı. Yapamazsan bu şehri terk edersin.",
                "Ceyo: Lastikleri ısıt Tolga. Duman yutacaksın.");
            if (!g.inCar)
            {
                Vehicle dc = Car("nisora_kaze", SelinPos + new Vector3(-6f, 0f, 0f), 90f);
                Obj("Arabaya bin", dc.transform.position, 3f);
                yield return Until(() => g.inCar);
            }
            const int goal = 3000;
            driftTotal = 0f;
            driftActive = true;
            g.Big("DRİFT KAPIŞMASI!", new Color(1f, 0.85f, 0.25f), 2f);
            timed = true; timer = 120f;
            failCheck = () => !g.inCar ? "Arabadan indin!" : null;
            while (true)
            {
                float cur = driftTotal + (g.inCar && g.car != null ? g.car.driftScore : 0f);
                if (cur >= goal) break;
                Missions.I.objective = Loc.T("Drift puanı: ") + Mathf.RoundToInt(cur) + " / " + goal + Loc.T("   (el freniyle kaydır)");
                Missions.I.ClearTarget();
                yield return null;
            }
            driftActive = false;
            timed = false; Missions.I.timeLeft = 0f;
            failCheck = null;
            yield return Say(
                "Tolga: Bu... bu imkânsız!",
                "Selin: Duman hâlâ havada Tolga. Kabul et, kaybettin.");
            Complete(20000, "Komiser Demir seni arayacak.");
        }

        IEnumerator M10()
        {
            Game g = Game.I;
            yield return Say(
                "Komiser Demir: Kemal'in sağ kolu Rüstem, kara parayla şehirden kaçıyor.",
                "Komiser Demir: Benim adamlarım onun arabasına yetişemez. Sen yetişirsin.",
                "Komiser Demir: Durdur onu, gerisini biz hallederiz.");
            Vehicle rc = LaneCar("taurino_furia", 90f, 170f);
            TrafficAI ta = rc.GetComponent<TrafficAI>(); if (ta != null) Destroy(ta);
            rc.gameObject.AddComponent<FleeAI>().Begin(0.7f);
            rc.health = 800f;
            failCheck = () => rc == null ? "Rüstem kaçtı!" : null;
            Follow("Rüstem'in Taurino'sunu durdur!", rc.transform);
            timed = true; timer = 180f;
            Calls.Make("Komiser Demir", null, "Komiser Demir: Telsizden takip ediyorum. Onu kaçırma Ceyo!");
            float st = 0f;
            yield return Until(() => Stopped(rc, ref st));
            timed = false; Missions.I.timeLeft = 0f;
            if (!rc.exploded) EjectDriver(rc);
            Wanted.I.Clear();
            yield return Say(
                "Komiser Demir: (telsiz) Rüstem yakalandı. Para da kurtarıldı.",
                "Komiser Demir: Geçmişini unuttum Ceyo. Bu şehir artık senin.");
            Complete(50000, "Hikâye bitti! Serbest dolaş, arabaları topla, drift yap.");
            g.Big("CEYO CITY\nHİKÂYE TAMAMLANDI", new Color(1f, 0.85f, 0.25f), 6f);
        }

        // ---------------------------------------------------------------- telefon aramalari
        /// <summary>Oyun ilk acildiginda Baran arar.</summary>
        public void Intro()
        {
            Game.I.Message("Ceyo City'ye hoş geldin!", 3f);
            Calls.Make("Baran", null,
                "Baran: Ceyo! Sonunda şehre geldin!",
                "Baran: Bavaro'n hemen yanında, anahtarı üstünde.",
                "Baran: Garaja gel, haritadaki B işareti. Sana bir iş ayarladım.");
        }

        void NextCall()
        {
            switch (progress)
            {
                case 1: Calls.Make("Selin", null, "Selin: Alo, Ceyo? Ben Selin. Baran numaranı verdi.", "Selin: Senin için temiz bir işim var. Haritadaki S işaretine gel."); break;
                case 2: Calls.Make("Kemal Reis", null, "Kemal Reis: Selin'in bahsettiği çocuk sen misin?", "Kemal Reis: Gel bir tanışalım. K işaretinde bekliyorum."); break;
                case 3: Calls.Make("Baran", null, "Baran: Ceyo! Garaja gel, acil bir durum var!"); break;
                case 4: Calls.Make("Selin", null, "Selin: Bu gece güzel bir yarış var. Gel, konuşalım."); break;
                case 5: Calls.Make("Kemal Reis", null, "Kemal Reis: Yine iş var evlat. Yanıma gel."); break;
                case 6: Calls.Make("Komiser Demir", null, "Komiser Demir: Ceyo... Ben Komiser Demir. Seninle yüz yüze konuşmamız lazım.", "Komiser Demir: D işaretine gel. Yalnız."); break;
                case 7: Calls.Make("Baran", null, "Baran: Ceyo, iyi misin? Garaja gel, bir planım var."); break;
                case 8: Calls.Make("Selin", null, "Selin: Kemal içeride ama Tolga rahat durmuyor.", "Selin: Seni drift kapışmasına çağırıyor. S işaretine gel."); break;
                case 9: Calls.Make("Komiser Demir", null, "Komiser Demir: Bir işim daha var Ceyo. Son bir iş.", "Komiser Demir: D işaretine gel."); break;
                case 10: Calls.Make("Baran", null, "Baran: Duydum Ceyo... Artık şehrin efsanesisin!", "Baran: Garaja uğra, kutlayalım!"); break;
            }
        }
    }
}

