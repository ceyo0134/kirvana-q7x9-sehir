using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// BeamNG tarzi kayit: video (mp4) degil, oyunun kendisini kaydeder (arabalarin, insanlarin konumu, donusu, hizi,
    /// direksiyonu, animasyonu; saniyede 15 kare). Kayit acilinca oyun motoru ayni sahneyi "hayaletlerle" yeniden kurar,
    /// kamera serbest: sinematik yonetmen, takip, serbest ucus, kaput. Kayit izlerken oyuncu oldugu yerde durur ve korunur;
    /// online odadan atilmaz (ag baglantisi calismaya devam eder).
    /// Ayrica oyun sirasinda arabadayken "SİNEMA" dugmesiyle canli sinematik kamera acilir.
    /// </summary>
    public class Replay : MonoBehaviour
    {
        public static Replay I;
        public const int Hz = 15;
        public const float MaxLen = 300f;
        const float VehR = 260f, PedR = 150f;
        const int MaxEnts = 90;

        public static string Dir { get { return Path.Combine(Application.persistentDataPath, "Kayitlar"); } }

        // ---------------------------------------------------------------- veri
        public class Info { public int id; public byte type; public string model = "", mods = "", label = ""; }
        public struct Ent { public int id; public Vector3 p; public Quaternion r; public float spd, steer; public byte fl; }   // fl: 1 ben, 2 yerde, 4 silahli
        public class Frame { public float t; public Ent[] e; }
        public class Clip
        {
            public readonly Dictionary<int, Info> info = new Dictionary<int, Info>();
            public readonly List<Frame> frames = new List<Frame>();
            public string date = "";
            public bool online;
            public float Len { get { return frames.Count > 0 ? frames[frames.Count - 1].t : 0f; } }
        }
        public class Header { public string path, date; public float len; public bool online; public long kb; }

        // ---------------------------------------------------------------- kayit
        Clip rec;
        float recT, recAcc;
        readonly List<Ent> tmp = new List<Ent>();
        public bool Recording { get { return rec != null; } }
        public float RecTime { get { return recT; } }

        // ---------------------------------------------------------------- oynatma
        Clip play;
        public bool Playing { get { return play != null; } }
        public float playT, playSpeed = 1f;
        public bool paused;
        float lastPlayT;
        Transform ghostRoot;
        class Ghost { public GameObject go; public Vehicle v; public Person p; public Info info; public float animT; public string clip = ""; public LODGroup lod; public int lodState = -2; }
        readonly Dictionary<int, Ghost> ghosts = new Dictionary<int, Ghost>();
        readonly Dictionary<int, Ent> bmap = new Dictionary<int, Ent>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<Renderer> hidden = new List<Renderer>();
        float hideT;
        readonly System.Random rnd = new System.Random(7);

        // kamera
        public int camMode;            // 0 sinematik, 1 takip, 2 serbest, 3 kaput
        public static readonly string[] CamModes = { "SİNEMATİK", "TAKİP", "SERBEST", "KAPUT" };
        int targetId;
        bool followMe;
        readonly List<int> targetList = new List<int>();
        Vector3 tPos, tVel, tFwd; bool tCar; float tSize = 4.5f, tRoof = 1.4f; bool tValid;
        readonly Cine cine = new Cine();
        float oYaw, oPitch = 12f, oDist = 7f;
        Vector3 fPos; float fYaw, fPitch;
        int lookFinger = -1, moveFinger = -1;
        Vector2 moveStart, moveCur;
        Vector3 lastMouse;
        bool hideUI;
        float upHold;
        readonly List<Rect> ui = new List<Rect>();

        // canli sinematik kamera
        public bool liveCine;
        readonly Cine liveDir = new Cine();

        string msg = ""; float msgT;
        // kurucu duzenleme: kayittaki arabayi degistir
        string playPath;
        bool carPick, edited, liveSwap;
        float liveScroll;
        float carScroll;
        CarDef[] pickList;
        Texture2D white;

        void Awake()
        {
            I = this;
            white = new Texture2D(2, 2);
            white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            white.Apply();
        }

        void Say(string m, float t = 2.5f) { msg = Loc.T(m); msgT = t; }

        // ================================================================ KAYIT
        public string StartRec()
        {
            Game g = Game.I;
            if (g == null || g.player == null) return "Oyun hazır değil.";
            if (Playing) return "Kayıt izlerken yeni kayıt başlatılamaz.";
            if (rec != null) return null;
            rec = new Clip { date = DateTime.Now.ToString("dd.MM.yyyy HH:mm"), online = Online.InRoom };
            recT = 0f; recAcc = 1f;
            Say("Kayıt başladı. En fazla 5 dakika.");
            return null;
        }

        public string StopRec()
        {
            if (rec == null) return null;
            Clip c = rec;
            rec = null;
            if (c.frames.Count < Hz) { Say("Kayıt çok kısa, kaydedilmedi."); return "Kayıt çok kısa, kaydedilmedi."; }
            string path = Save(c);
            if (path == null) { Say("Kayıt kaydedilemedi."); return "Kayıt kaydedilemedi."; }
            headers.Remove(path);
            Say("Kayıt kaydedildi (" + Fmt(c.Len) + "). Telefon > Kayıtlar'dan izle.", 3.5f);
            return null;
        }

        void Capture()
        {
            Game g = Game.I;
            Vector3 c = g.PlayerPos;
            tmp.Clear();
            foreach (Vehicle v in Vehicle.All)
            {
                if (tmp.Count >= MaxEnts) break;
                if (v == null || v.def == null || !v.gameObject.activeInHierarchy) continue;
                bool me = g.inCar && v == g.car;
                if (!me && !v.remote && (v.transform.position - c).sqrMagnitude > VehR * VehR) continue;
                int id = v.GetInstanceID();
                if (!rec.info.ContainsKey(id))
                    rec.info[id] = new Info { id = id, type = 0, model = v.def.model, mods = ModsOf(v), label = LabelOf(v) };
                tmp.Add(new Ent
                {
                    id = id, p = v.transform.position, r = v.transform.rotation,
                    spd = v.remote ? v.netSpeed : v.ForwardSpeed, steer = v.SteerAngle, fl = (byte)(me ? 1 : 0)
                });
            }
            if (g.player != null && !g.inCar && !g.Riding && g.player.gameObject.activeInHierarchy) AddPerson(g.player.body, c, true, "Sen", false);
            foreach (Pedestrian p in Pedestrian.All) if (p != null) AddPerson(p.body, c, false, "", false);
            foreach (Gunman gm in Gunman.All) if (gm != null) AddPerson(gm.body, c, false, "", false);
            if (Online.InRoom)
                foreach (RemotePlayer r in Online.I.remotes.Values)
                    if (r.avatar != null && r.avatar.activeInHierarchy && r.body != null) AddPerson(r.body, c, false, r.name, true);
            rec.frames.Add(new Frame { t = recT, e = tmp.ToArray() });
        }

        void AddPerson(Person p, Vector3 c, bool me, string label, bool always)
        {
            if (p == null || tmp.Count >= MaxEnts || !p.gameObject.activeInHierarchy) return;
            Vector3 pos = p.transform.position;
            if (!me && !always && (pos - c).sqrMagnitude > PedR * PedR) return;
            int id = p.GetInstanceID();
            if (!rec.info.ContainsKey(id))
                rec.info[id] = new Info { id = id, type = 1, model = string.IsNullOrEmpty(p.prefabName) ? "oyuncu" : p.prefabName, label = label };
            byte fl = (byte)((me ? 1 : 0) | (p.down ? 2 : 0) | (p.armed ? 4 : 0));
            tmp.Add(new Ent { id = id, p = pos, r = p.transform.rotation, spd = p.speed, fl = fl });
        }

        static string ModsOf(Vehicle v)
        {
            try
            {
                if (v.remote && Online.InRoom)
                    foreach (RemotePlayer r in Online.I.remotes.Values) if (r.car == v) return r.mods ?? "";
                if (v.owned) return JsonUtility.ToJson(CarMods.Load(v.def.model));
            }
            catch (Exception) { }
            return "";
        }

        static string LabelOf(Vehicle v)
        {
            Game g = Game.I;
            if (g.inCar && v == g.car) return "Sen";
            if (v.remote && Online.InRoom)
                foreach (RemotePlayer r in Online.I.remotes.Values) if (r.car == v) return r.name;
            return v.def.name;
        }

        // ---------------------------------------------------------------- dosya
        static string Save(Clip c, string toPath = null)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string path = toPath ?? Path.Combine(Dir, "kayit_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".ckr");
                using (FileStream fs = File.Create(path))
                using (GZipStream gz = new GZipStream(fs, System.IO.Compression.CompressionLevel.Fastest))
                using (BinaryWriter w = new BinaryWriter(gz))
                {
                    w.Write("CKR1"); w.Write(Application.version); w.Write(c.date); w.Write(c.Len); w.Write(c.online);
                    w.Write(c.info.Count);
                    foreach (Info i in c.info.Values) { w.Write(i.id); w.Write(i.type); w.Write(i.model ?? ""); w.Write(i.mods ?? ""); w.Write(i.label ?? ""); }
                    w.Write(c.frames.Count);
                    foreach (Frame f in c.frames)
                    {
                        w.Write(f.t); w.Write((ushort)f.e.Length);
                        foreach (Ent e in f.e)
                        {
                            w.Write(e.id); w.Write(e.p.x); w.Write(e.p.y); w.Write(e.p.z);
                            Quaternion q = e.r; if (q.w < 0f) { q.x = -q.x; q.y = -q.y; q.z = -q.z; q.w = -q.w; }
                            w.Write(Q(q.x)); w.Write(Q(q.y)); w.Write(Q(q.z)); w.Write(Q(q.w));
                            w.Write((short)Mathf.Clamp(Mathf.RoundToInt(e.spd * 100f), -32767, 32767));
                            w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(e.steer), -127, 127));
                            w.Write(e.fl);
                        }
                    }
                }
                return path;
            }
            catch (Exception ex) { Debug.LogWarning("kayit yazilamadi: " + ex); return null; }
        }

        static short Q(float v) { return (short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32767, 32767); }
        static float UQ(short v) { return v / 32767f; }

        public static Clip Load(string path)
        {
            try
            {
                using (FileStream fs = File.OpenRead(path))
                using (GZipStream gz = new GZipStream(fs, CompressionMode.Decompress))
                using (BinaryReader r = new BinaryReader(gz))
                {
                    if (r.ReadString() != "CKR1") return null;
                    r.ReadString();
                    Clip c = new Clip { date = r.ReadString() };
                    r.ReadSingle();
                    c.online = r.ReadBoolean();
                    int ni = r.ReadInt32();
                    for (int k = 0; k < ni; k++)
                    {
                        Info i = new Info { id = r.ReadInt32(), type = r.ReadByte(), model = r.ReadString(), mods = r.ReadString(), label = r.ReadString() };
                        c.info[i.id] = i;
                    }
                    int nf = r.ReadInt32();
                    for (int k = 0; k < nf; k++)
                    {
                        Frame f = new Frame { t = r.ReadSingle() };
                        int ne = r.ReadUInt16();
                        f.e = new Ent[ne];
                        for (int j = 0; j < ne; j++)
                        {
                            Ent e = new Ent { id = r.ReadInt32(), p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) };
                            Quaternion q = new Quaternion(UQ(r.ReadInt16()), UQ(r.ReadInt16()), UQ(r.ReadInt16()), UQ(r.ReadInt16()));
                            e.r = Quaternion.Normalize(q);
                            e.spd = r.ReadInt16() / 100f;
                            e.steer = r.ReadSByte();
                            e.fl = r.ReadByte();
                            f.e[j] = e;
                        }
                        c.frames.Add(f);
                    }
                    return c;
                }
            }
            catch (Exception ex) { Debug.LogWarning("kayit okunamadi: " + ex); return null; }
        }

        readonly Dictionary<string, Header> headers = new Dictionary<string, Header>();

        /// <summary>Kayitlar (en yenisi basta).</summary>
        public List<Header> List()
        {
            List<Header> l = new List<Header>();
            try
            {
                if (!Directory.Exists(Dir)) return l;
                string[] fs = Directory.GetFiles(Dir, "*.ckr");
                Array.Sort(fs); Array.Reverse(fs);
                foreach (string p in fs)
                {
                    Header h;
                    if (!headers.TryGetValue(p, out h))
                    {
                        h = new Header { path = p, date = Path.GetFileNameWithoutExtension(p), kb = new FileInfo(p).Length / 1024 };
                        try
                        {
                            using (FileStream f = File.OpenRead(p))
                            using (GZipStream gz = new GZipStream(f, CompressionMode.Decompress))
                            using (BinaryReader r = new BinaryReader(gz))
                            {
                                if (r.ReadString() == "CKR1") { r.ReadString(); h.date = r.ReadString(); h.len = r.ReadSingle(); h.online = r.ReadBoolean(); }
                            }
                        }
                        catch (Exception) { }
                        headers[p] = h;
                    }
                    l.Add(h);
                }
            }
            catch (Exception) { }
            return l;
        }

        public void Delete(string path)
        {
            try { File.Delete(path); } catch (Exception) { }
            headers.Remove(path);
        }

        public static string Fmt(float s)
        {
            int t = Mathf.Max(0, Mathf.FloorToInt(s));
            return (t / 60) + ":" + (t % 60).ToString("00");
        }

        // ================================================================ OYNATMA
        public string Play(string path)
        {
            Game g = Game.I;
            if (g == null) return "Oyun hazır değil.";
            if (Wanted.I != null && Wanted.I.stars > 0) return "Polis seni ararken kayıt izleyemezsin.";
            if (Race.I != null && Race.I.Active) return "Yarış bitince izleyebilirsin.";
            if (Online.I != null && Online.I.PartyActive) return "Etkinlik bitince izleyebilirsin.";
            if (g.inCar && g.car != null && Mathf.Abs(g.car.ForwardSpeed) > 3f) return "Önce arabayı durdur.";
            if (Recording) StopRec();
            Clip c = Load(path);
            if (c == null || c.frames.Count < 2) return "Kayıt açılamadı.";
            play = c; playPath = path; carPick = false; edited = false;
            playT = 0f; lastPlayT = 0f; playSpeed = 1f; paused = false;
            ghostRoot = new GameObject("kayit_hayaletleri").transform;
            targetId = 0;
            followMe = false;
            foreach (Ent e in c.frames[0].e) if ((e.fl & 1) != 0) { targetId = e.id; followMe = true; break; }
            if (targetId == 0)
                foreach (Ent e in c.frames[0].e) { Info inf; if (c.info.TryGetValue(e.id, out inf) && inf.type == 0) { targetId = e.id; break; } }
            if (targetId == 0 && c.frames[0].e.Length > 0) targetId = c.frames[0].e[0].id;
            camMode = 0; cine.Reset(); hideUI = false;
            liveCine = false;
            g.rig.manual = true;
            g.SetState(GameState.Replay);
            HideScan();
            return null;
        }

        public void StopPlay()
        {
            Game g = Game.I;
            Cleanup();
            if (g != null)
            {
                g.rig.manual = false;
                g.cam.fieldOfView = Ayarlar.fov;
                g.rig.SnapBehind();
                if (g.state == GameState.Replay) g.SetState(GameState.Playing);
            }
        }

        void Cleanup()
        {
            if (ghostRoot != null) Destroy(ghostRoot.gameObject);
            ghostRoot = null;
            ghosts.Clear();
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            play = null;
        }

        /// <summary>Canli dunyayi (arabalar, insanlar, sen) gizle: sadece kaydin hayaletleri gorunsun.</summary>
        void HideScan()
        {
            Game g = Game.I;
            foreach (Vehicle v in Vehicle.All) if (v != null) HideUnder(v.gameObject);
            foreach (Pedestrian p in Pedestrian.All) if (p != null) HideUnder(p.gameObject);
            foreach (Gunman gm in Gunman.All) if (gm != null) HideUnder(gm.gameObject);
            if (g.player != null) HideUnder(g.player.gameObject);
            if (Online.InRoom) foreach (RemotePlayer r in Online.I.remotes.Values) if (r.avatar != null) HideUnder(r.avatar);
        }

        void HideUnder(GameObject go)
        {
            if (ghostRoot != null && go.transform.IsChildOf(ghostRoot)) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
        }

        Ghost GetGhost(int id)
        {
            Ghost gh;
            if (ghosts.TryGetValue(id, out gh)) return gh;
            Info inf;
            gh = new Ghost();
            ghosts[id] = gh;
            if (!play.info.TryGetValue(id, out inf)) return gh;
            gh.info = inf;
            try
            {
                if (inf.type == 0)
                {
                    CarDef d = CarLib.Find(inf.model);
                    if (d == null) return gh;
                    Vehicle v = CarLib.Spawn(d, new Vector3(0f, -500f, 0f), 0f);
                    v.remote = true;
                    if (v.rb != null) { v.rb.isKinematic = true; v.rb.detectCollisions = false; v.rb.interpolation = RigidbodyInterpolation.None; }
                    foreach (Collider c in v.GetComponentsInChildren<Collider>()) c.enabled = false;
                    if (!string.IsNullOrEmpty(inf.mods))
                    {
                        try { ModData m = JsonUtility.FromJson<ModData>(inf.mods); if (m != null) CarMods.Apply(v, m); }
                        catch (Exception) { }
                    }
                    foreach (AudioSource a in v.GetComponentsInChildren<AudioSource>()) a.enabled = false;
                    v.enabled = false;                       // fizik/ses yok; Vehicle.All'dan da cikar
                    Vehicle.All.Remove(v);
                    v.transform.SetParent(ghostRoot, true);
                    v.name = "hayalet_" + inf.model;
                    gh.go = v.gameObject; gh.v = v;
                    gh.lod = v.GetComponent<LODGroup>();
                }
                else
                {
                    GameObject h = new GameObject("hayalet_insan");
                    h.transform.SetParent(ghostRoot, false);
                    Person p = Person.CreateNamed(h.transform, inf.model, rnd);
                    if (p != null)
                    {
                        p.enabled = false;
                        foreach (Collider c in h.GetComponentsInChildren<Collider>()) c.enabled = false;
                        if (p.anim != null) foreach (AnimationState s in p.anim) s.speed = 0f;
                    }
                    gh.go = h; gh.p = p;
                }
            }
            catch (Exception ex) { Debug.LogWarning("hayalet: " + ex); }
            return gh;
        }

        void GhostAnim(Ghost gh, Ent e, float d)
        {
            Person p = gh.p;
            if (p == null) return;
            if (p.legacy != null) { p.legacy.speed = e.spd; p.legacy.down = (e.fl & 2) != 0; return; }
            Animation an = p.anim;
            if (an == null) return;
            bool down = (e.fl & 2) != 0, armed = (e.fl & 4) != 0;
            string c = down ? "Death" : e.spd < 0.25f ? (armed ? "Idle_Gun" : "Idle") : e.spd < 3.6f ? "Walk" : (armed && an["Run_Shoot"] != null ? "Run_Shoot" : "Run");
            if (an[c] == null) c = an["Idle"] != null ? "Idle" : c;
            AnimationState st = an[c];
            if (st == null) return;
            float rate = c == "Walk" ? Mathf.Clamp(e.spd / 1.45f, 0.5f, 2f) : (c == "Run" || c == "Run_Shoot") ? Mathf.Clamp(e.spd / 5.2f, 0.7f, 1.6f) : 1f;
            if (gh.clip != c) { gh.clip = c; gh.animT = 0f; }
            gh.animT += Mathf.Abs(d) * rate;
            foreach (AnimationState s in an) { bool on = s.name == c; s.enabled = on; s.weight = on ? 1f : 0f; s.speed = 0f; }
            st.time = c == "Death" ? Mathf.Min(gh.animT, st.length) : gh.animT;
            an.Sample();
        }

        static int FindFrame(List<Frame> f, float t)
        {
            int lo = 0, hi = f.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (f[mid].t <= t) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        void PlaybackTick(float dt)
        {
            float len = play.Len;
            if (!paused) playT += dt * playSpeed;
            if (playT >= len) { playT = len; paused = true; }
            if (playT < 0f) playT = 0f;
            float d = playT - lastPlayT;
            lastPlayT = playT;
            List<Frame> fr = play.frames;
            int i = FindFrame(fr, playT);
            Frame a = fr[i], b = fr[Mathf.Min(i + 1, fr.Count - 1)];
            float k = b.t > a.t ? Mathf.Clamp01((playT - a.t) / (b.t - a.t)) : 0f;
            bmap.Clear();
            foreach (Ent e in b.e) bmap[e.id] = e;
            // "ben" takip ediliyorsa ve araba kayit sirasinda degistiyse yeni arabaya gec
            if (followMe)
            {
                bool present = false; int meId = 0;
                foreach (Ent ea in a.e) { if (ea.id == targetId) present = true; if ((ea.fl & 1) != 0) meId = ea.id; }
                if (!present && meId != 0 && meId != targetId) { targetId = meId; cine.Reset(); }
            }
            seen.Clear();
            tCars.Clear(); tPeople.Clear();
            tValid = false;
            foreach (Ent ea in a.e)
            {
                Ent eb;
                Ent e = ea;
                Vector3 vel = Vector3.zero;
                if (bmap.TryGetValue(ea.id, out eb))
                {
                    if ((eb.p - ea.p).sqrMagnitude < 400f)
                    {
                        e.p = Vector3.Lerp(ea.p, eb.p, k);
                        e.r = Quaternion.Slerp(ea.r, eb.r, k);
                        e.spd = Mathf.Lerp(ea.spd, eb.spd, k);
                        e.steer = Mathf.Lerp(ea.steer, eb.steer, k);
                        if (b.t > a.t) vel = (eb.p - ea.p) / (b.t - a.t);
                    }
                    else if (k > 0.5f) e = eb;
                }
                Show(e, d, vel);
            }
            if (k > 0.5f) foreach (Ent eb in b.e) if (!seen.Contains(eb.id)) Show(eb, d, Vector3.zero);
            foreach (KeyValuePair<int, Ghost> kv in ghosts)
                if (kv.Value.go != null && !seen.Contains(kv.Key) && kv.Value.go.activeSelf) kv.Value.go.SetActive(false);
            targetList.Clear(); targetList.AddRange(tCars); targetList.AddRange(tPeople);
            if (!tValid && targetList.Count > 0) targetId = targetList[0];
        }

        readonly List<int> tCars = new List<int>(), tPeople = new List<int>();

        void Show(Ent e, float d, Vector3 vel)
        {
            seen.Add(e.id);
            Ghost gh = GetGhost(e.id);
            if (gh.go == null) return;
            if (!gh.go.activeSelf) gh.go.SetActive(true);
            if (gh.v != null)
            {
                gh.go.transform.SetPositionAndRotation(e.p, e.r);
                gh.v.GhostWheels(d, e.spd, e.steer);
                // kalite: izlenen araba ve kameraya yakin olanlar her zaman tam detay (sinematik dar acida dusuk modele gecmesin)
                if (gh.lod != null)
                {
                    Camera cam = Game.I.cam;
                    int want = (e.id == targetId || (cam != null && (cam.transform.position - e.p).sqrMagnitude < 120f * 120f)) ? 0 : -1;
                    if (want != gh.lodState) { gh.lod.ForceLOD(want); gh.lodState = want; }
                }
                if ((e.fl & 1) != 0) tCars.Insert(0, e.id); else tCars.Add(e.id);
            }
            else
            {
                gh.go.transform.SetPositionAndRotation(e.p, e.r);
                GhostAnim(gh, e, d);
                if ((e.fl & 1) != 0) tPeople.Insert(0, e.id); else tPeople.Add(e.id);
            }
            if (e.id == targetId)
            {
                tValid = true;
                tPos = e.p; tFwd = e.r * Vector3.forward; tVel = vel;
                tCar = gh.v != null;
                tSize = tCar ? Mathf.Max(3f, gh.v.length) : 1f;
                tRoof = tCar ? Mathf.Max(1f, gh.v.roofY) : 1.7f;
            }
        }

        public string DebugInfo() { int act = 0; foreach (Ghost gh in ghosts.Values) if (gh.go != null && gh.go.activeSelf) act++; return "t=" + playT.ToString("0.0") + "/" + (play != null ? play.Len.ToString("0.0") : "-") + " hayalet=" + ghosts.Count + " aktif=" + act + " gizli=" + hidden.Count + " hedef=" + TargetName() + " kamera=" + camMode + " cekim=" + cine.shot; }

        public string TargetName()
        {
            Info inf;
            if (play == null || !play.info.TryGetValue(targetId, out inf)) return "-";
            if (!string.IsNullOrEmpty(inf.label)) return inf.label;
            if (inf.type == 0) { CarDef d = CarLib.Find(inf.model); return d != null ? d.name : inf.model; }
            return "Yaya";
        }

        public void NextTarget(int dir)
        {
            if (targetList.Count == 0) return;
            int i = targetList.IndexOf(targetId);
            i = (i + dir + targetList.Count) % targetList.Count;
            targetId = targetList[i];
            followMe = false;
            cine.Reset();
        }

        public void Seek(float t)
        {
            if (play == null) return;
            playT = Mathf.Clamp(t, 0f, play.Len);
            cine.Reset();
        }

        // ================================================================ her kare
        void Update()
        {
            Game g = Game.I;
            if (g == null) return;
            if (msgT > 0f) msgT -= Time.unscaledDeltaTime;
            // kayit
            if (rec != null)
            {
                if (Time.timeScale > 0f && g.state != GameState.Replay && g.state != GameState.Title)
                {
                    recT += Time.deltaTime;
                    recAcc += Time.deltaTime;
                    if (recAcc >= 1f / Hz) { recAcc = Mathf.Min(recAcc - 1f / Hz, 1f / Hz); Capture(); }
                }
                if (recT >= MaxLen) StopRec();
            }
            // oynatma: disaridan baska bir duruma gecildiyse (olum, yaris...) temizle
            if (play != null && g.state != GameState.Replay) { Cleanup(); g.rig.manual = false; }
            if (play != null && ((Race.I != null && Race.I.Active) || (Online.I != null && Online.I.PartyActive))) { StopPlay(); Say("Etkinlik başladı, kayıt kapandı."); }
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.cam == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (play != null && g.state == GameState.Replay)
            {
                // sen oldugun yerde bekliyorsun (online'da dunya akmaya devam eder)
                if (g.inCar && g.car != null) { g.car.throttle = 0f; g.car.brake = 1f; g.car.handbrake = 1f; g.car.steer = 0f; }
                hideT -= dt;
                if (hideT <= 0f) { hideT = 0.5f; HideScan(); }
                PlaybackTick(dt);
                ReplayCamera(g.cam, dt);
                return;
            }
            // canli sinematik kamera (arabadayken)
            if (liveCine)
            {
                if (g.state != GameState.Playing || !g.inCar || g.car == null)
                {
                    if (g.state == GameState.Playing) { liveCine = false; g.rig.manual = false; g.rig.SnapBehind(); g.cam.fieldOfView = Ayarlar.fov; }
                    return;
                }
                Vehicle v = g.car;
                g.rig.manual = true;
                liveDir.Tick(g.cam, v.transform.position, v.rb != null ? v.rb.velocity : Vector3.zero, v.transform.forward, true, Mathf.Max(3f, v.length), Mathf.Max(1f, v.roofY), Time.deltaTime);
            }
        }

        public void ToggleLiveCine()
        {
            Game g = Game.I;
            liveCine = !liveCine;
            if (liveCine) { liveDir.Reset(); Say("Sinematik kamera açık. Kapatmak için tekrar bas."); }
            else { g.rig.manual = false; g.rig.SnapBehind(); g.cam.fieldOfView = Ayarlar.fov; }
        }

        bool OverUI(Vector2 guiPos)
        {
            foreach (Rect r in ui) if (r.Contains(guiPos)) return true;
            return false;
        }

        void ReplayCamera(Camera cam, float dt)
        {
            float W = Screen.width, H = Screen.height;
            Vector2 look = Vector2.zero, move = Vector2.zero;
            float pinch = 0f;
            int tc = Input.touchCount;
            for (int i = 0; i < tc; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 gp = new Vector2(t.position.x, H - t.position.y);
                if (t.phase == TouchPhase.Began && !OverUI(gp))
                {
                    if (camMode == 2 && t.position.x < W * 0.45f && moveFinger < 0) { moveFinger = t.fingerId; moveStart = t.position; moveCur = t.position; }
                    else if (lookFinger < 0) lookFinger = t.fingerId;
                }
                if (t.fingerId == lookFinger)
                {
                    if (t.phase == TouchPhase.Moved) look += t.deltaPosition;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                }
                if (t.fingerId == moveFinger)
                {
                    moveCur = t.position;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) moveFinger = -1;
                }
            }
            if (tc == 2 && camMode == 1)
            {
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                float now = (a.position - b.position).magnitude, prev = ((a.position - a.deltaPosition) - (b.position - b.deltaPosition)).magnitude;
                pinch = now - prev;
                look = Vector2.zero;
            }
            if (tc == 0)
            {
                lookFinger = -1; moveFinger = -1;
                if (!Application.isMobilePlatform)
                {
                    Vector2 gm = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y);
                    if (Input.GetMouseButton(0) && !OverUI(gm)) look += (Vector2)(Input.mousePosition - lastMouse);
                    pinch += Input.mouseScrollDelta.y * 40f;
                    move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                }
                lastMouse = Input.mousePosition;
            }
            if (moveFinger >= 0)
            {
                Vector2 dd = (moveCur - moveStart) / (90f * H / 720f);
                move = Vector2.ClampMagnitude(dd, 1f);
            }
            float k = 900f / Mathf.Max(1f, H) * 0.22f * Ayarlar.sens;
            if (!tValid && camMode != 2) { camMode = 2; fPos = cam.transform.position; fYaw = cam.transform.eulerAngles.y; fPitch = 10f; }
            switch (camMode)
            {
                case 0:
                    cine.Tick(cam, tPos, tVel, tFwd, tCar, tSize, tRoof, dt * Mathf.Max(0.25f, paused ? 0.3f : playSpeed));
                    break;
                case 1:
                    {
                        oYaw += look.x * k;
                        oPitch = Mathf.Clamp(oPitch - look.y * k, -10f, 80f);
                        oDist = Mathf.Clamp(oDist - pinch * 0.02f, tCar ? 3.5f : 1.5f, 40f);
                        Vector3 tg = tPos + Vector3.up * (tCar ? tRoof * 0.6f : 1.3f);
                        Vector3 back = Quaternion.Euler(oPitch, oYaw, 0f) * Vector3.back;
                        float allowed = oDist;
                        RaycastHit h;
                        if (Physics.SphereCast(tg, 0.25f, back, out h, oDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                            allowed = Mathf.Max(1f, h.distance);
                        Vector3 p = tg + back * allowed;
                        float gh = City.GroundHeight(p.x, p.z) + 0.3f; if (p.y < gh) p.y = gh;
                        cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(tg - p));
                        cam.fieldOfView = 55f;
                        break;
                    }
                case 2:
                    {
                        fYaw += look.x * k;
                        fPitch = Mathf.Clamp(fPitch - look.y * k, -85f, 85f);
                        Quaternion r = Quaternion.Euler(fPitch, fYaw, 0f);
                        float sp = 14f;
                        fPos += (r * Vector3.forward * move.y + r * Vector3.right * move.x) * sp * dt + Vector3.up * upHold * sp * 0.7f * dt;
                        float gh = City.GroundHeight(fPos.x, fPos.z) + 0.3f; if (fPos.y < gh) fPos.y = gh;
                        cam.transform.SetPositionAndRotation(fPos, r);
                        cam.fieldOfView = 60f;
                        break;
                    }
                default:
                    {
                        // kaput / goz kamerasi
                        Quaternion rot = Quaternion.LookRotation(Util.Flat(tFwd).sqrMagnitude > 0.01f ? tFwd : Vector3.forward);
                        Vector3 p = tCar ? tPos + rot * new Vector3(0f, tRoof * 0.82f, tSize * 0.12f) : tPos + Vector3.up * 1.62f + rot * Vector3.forward * 0.25f;
                        cam.transform.SetPositionAndRotation(p, rot);
                        cam.fieldOfView = tCar ? 68f : 62f;
                        break;
                    }
            }
        }

        public void SetCamMode(int m)
        {
            Game g = Game.I;
            if (m == 2) { fPos = g.cam.transform.position; fYaw = g.cam.transform.eulerAngles.y; fPitch = g.cam.transform.eulerAngles.x; if (fPitch > 180f) fPitch -= 360f; }
            if (m == 1) { oYaw = g.cam.transform.eulerAngles.y; oPitch = 14f; oDist = tCar ? 7f : 3.5f; }
            if (m == 0) cine.Reset();
            camMode = m;
        }

        // ================================================================ arayuz
        GUIStyle sBtn, sLab, sSmall, sSmallBtn;

        bool B(Rect r, string t, GUIStyle st = null)
        {
            ui.Add(r);
            return GUI.Button(r, Loc.T(t), st ?? sBtn);
        }

        void Box(Rect r, Color c)
        {
            GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white;
        }

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null) return;
            float W = Screen.width, H = Screen.height, S = H / 720f;
            if (sBtn == null || Event.current.type == EventType.Layout)
            {
                sBtn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(20 * S), fontStyle = FontStyle.Bold };
                sSmallBtn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(16 * S), fontStyle = FontStyle.Bold, wordWrap = true };
                sLab = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                sSmall = new GUIStyle(sLab) { fontSize = Mathf.RoundToInt(17 * S), fontStyle = FontStyle.Normal };
            }
            if (Event.current.type == EventType.Layout) ui.Clear();

            if (g.state == GameState.Replay && play != null) { ReplayUI(g, W, H, S); return; }

            // oyun icinde: kayit + sinema dugmeleri (mini haritanin altinda)
            if (g.state == GameState.Playing && !Hud.hideAll)
            {
                float bw = 150 * S, bh = 46 * S, x = 14 * S, y = H * 0.37f;
                Rect rr = new Rect(x, y, bw, bh);
                if (rec != null)
                {
                    Box(rr, new Color(0.75f, 0.05f, 0.05f, 0.85f));
                    if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Box(new Rect(rr.x + 10 * S, rr.y + bh / 2 - 8 * S, 16 * S, 16 * S), Color.white);
                    GUI.Label(new Rect(rr.x + 34 * S, rr.y, bw - 34 * S, bh), Loc.T("DURDUR ") + Fmt(recT), sLab);
                    if (GUI.Button(rr, "", GUIStyle.none)) StopRec();
                }
                else
                {
                    Box(rr, new Color(0f, 0f, 0f, 0.45f));
                    Box(new Rect(rr.x + 10 * S, rr.y + bh / 2 - 8 * S, 16 * S, 16 * S), new Color(1f, 0.2f, 0.2f));
                    GUI.Label(new Rect(rr.x + 34 * S, rr.y, bw - 34 * S, bh), Loc.T("KAYIT"), sLab);
                    if (GUI.Button(rr, "", GUIStyle.none)) { string e = StartRec(); if (e != null) Say(e); }
                }
                if (g.inCar && g.car != null)
                {
                    Rect cr = new Rect(x, y + bh + 8 * S, bw, bh);
                    Box(cr, liveCine ? new Color(0.95f, 0.65f, 0.1f, 0.9f) : new Color(0f, 0f, 0f, 0.45f));
                    GUI.Label(new Rect(cr.x + 14 * S, cr.y, bw - 14 * S, bh), Loc.T("SİNEMA"), sLab);
                    if (GUI.Button(cr, "", GUIStyle.none)) ToggleLiveCine();
                }
                // kurucuya ozel: kayit surerken arabayi aninda degistir (kayit durmaz)
                if (rec != null && g.inCar && g.car != null && Account.I != null && Account.I.IsFounder)
                {
                    Rect sr = new Rect(x, y + 2 * (bh + 8 * S), bw, bh);
                    Box(sr, liveSwap ? new Color(0.95f, 0.65f, 0.1f, 0.9f) : new Color(0.15f, 0.1f, 0.35f, 0.8f));
                    GUI.Label(new Rect(sr.x + 10 * S, sr.y, bw - 10 * S, bh), Loc.T("ARABA DEĞİŞ"), sLab);
                    if (GUI.Button(sr, "", GUIStyle.none)) { liveSwap = !liveSwap; }
                    if (liveSwap) LiveSwapPanel(g, W, H, S);
                }
                else liveSwap = false;
            }
            if (msgT > 0f && g.state != GameState.Title) Toast(W, H, S);
        }

        void Toast(float W, float H, float S)
        {
            Rect r = new Rect(W * 0.5f - 330 * S, H - 170 * S, 660 * S, 50 * S);
            Box(r, new Color(0f, 0f, 0f, 0.65f));
            GUIStyle c = new GUIStyle(sLab) { alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(1f, 0.9f, 0.4f);
            GUI.Label(r, msg, c);
            GUI.color = Color.white;
        }

        void ReplayUI(Game g, float W, float H, float S)
        {
            if (hideUI)
            {
                if (B(new Rect(W - 130 * S, 10 * S, 120 * S, 44 * S), "GÖSTER")) hideUI = false;
                return;
            }
            // ust: baslik + kapat
            Box(new Rect(0, 0, W, 64 * S), new Color(0f, 0f, 0f, 0.45f));
            GUI.Label(new Rect(16 * S, 0, 420 * S, 64 * S), Loc.T("KAYIT  ") + play.date + (Online.InRoom ? Loc.T("   •  online, sen yerinde bekliyorsun") : ""), sSmall);
            if (B(new Rect(W - 150 * S, 8 * S, 140 * S, 48 * S), "KAPAT")) { StopPlay(); return; }
            if (B(new Rect(W - 300 * S, 8 * S, 140 * S, 48 * S), "GİZLE")) hideUI = true;

            // kamera modlari
            float mx = 16 * S, my = 74 * S, mw = 150 * S, mh = 48 * S;
            for (int i = 0; i < CamModes.Length; i++)
            {
                Rect r = new Rect(mx, my + i * (mh + 6 * S), mw, mh);
                if (camMode == i) Box(new Rect(r.x - 4 * S, r.y - 4 * S, r.width + 8 * S, r.height + 8 * S), new Color(1f, 0.8f, 0.2f, 0.9f));
                if (B(r, CamModes[i])) SetCamMode(i);
            }
            // hedef secimi
            float ty = my + CamModes.Length * (mh + 6 * S) + 10 * S;
            Box(new Rect(mx, ty, mw, 34 * S), new Color(0f, 0f, 0f, 0.5f));
            GUI.Label(new Rect(mx + 6 * S, ty, mw - 6 * S, 34 * S), TargetName(), sSmall);
            if (B(new Rect(mx, ty + 38 * S, mw * 0.48f, 46 * S), "<")) NextTarget(-1);
            if (B(new Rect(mx + mw * 0.52f, ty + 38 * S, mw * 0.48f, 46 * S), ">")) NextTarget(1);
            // kurucuya ozel: kayittaki arabayi degistir + kaydet
            if (Account.I != null && Account.I.IsFounder)
            {
                Info tinf;
                bool tcar = play.info.TryGetValue(targetId, out tinf) && tinf.type == 0;
                float ey = ty + 92 * S;
                if (tcar && B(new Rect(mx, ey, mw, 50 * S), carPick ? "LİSTEYİ KAPAT" : "ARABAYI DEĞİŞTİR", sSmallBtn)) { carPick = !carPick; carScroll = 0f; }
                if (edited && B(new Rect(mx, ey + 56 * S, mw, 50 * S), "KAYDET", sSmallBtn))
                {
                    string savedTo = Save(play, playPath);
                    Say(savedTo != null ? "Kayıt kaydedildi." : "Kaydedilemedi.");
                    if (savedTo != null) edited = false;
                }
                if (carPick && tcar) CarPicker(tinf, W, H, S);
            }

            // serbest kamera: yukari/asagi
            upHold = 0f;
            if (camMode == 2)
            {
                Rect up = new Rect(W - 110 * S, H * 0.36f, 96 * S, 70 * S), dn = new Rect(W - 110 * S, H * 0.36f + 80 * S, 96 * S, 70 * S);
                ui.Add(up); ui.Add(dn);
                GUI.RepeatButton(up, Loc.T("YUKARI"), sBtn); GUI.RepeatButton(dn, Loc.T("AŞAĞI"), sBtn);
                UpDownHold(up, dn, H);
                GUI.Label(new Rect(W * 0.2f, 74 * S, W * 0.6f, 30 * S), Loc.T("Sol yarı: kaydır = hareket   •   Sağ: kaydır = bak"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
            }
            else if (camMode == 1)
            {
                GUI.Label(new Rect(W * 0.2f, 74 * S, W * 0.6f, 30 * S), Loc.T("Kaydır = döndür   •   İki parmak = yakınlaş"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
                if (B(new Rect(W - 110 * S, H * 0.36f, 96 * S, 64 * S), "+")) oDist = Mathf.Max(tCar ? 3.5f : 1.5f, oDist - 1.5f);
                if (B(new Rect(W - 110 * S, H * 0.36f + 72 * S, 96 * S, 64 * S), "−")) oDist = Mathf.Min(40f, oDist + 1.5f);
            }

            // alt: zaman cizelgesi
            float by = H - 118 * S;
            Box(new Rect(0, by - 8 * S, W, 126 * S), new Color(0f, 0f, 0f, 0.5f));
            float bx = 16 * S, bw = 124 * S, bh = 52 * S;
            if (B(new Rect(bx, by, bw, bh), "-5 SN")) Seek(playT - 5f);
            if (B(new Rect(bx + (bw + 8 * S), by, bw, bh), paused ? "OYNAT" : "DURAKLAT"))
            {
                if (paused && playT >= play.Len - 0.01f) Seek(0f);
                paused = !paused;
            }
            if (B(new Rect(bx + 2 * (bw + 8 * S), by, bw, bh), "+5 SN")) Seek(playT + 5f);
            string sp = playSpeed == 1f ? "1x" : playSpeed == 0.5f ? "0.5x" : playSpeed == 0.25f ? "0.25x" : playSpeed == 0.1f ? "0.1x" : "2x";
            if (B(new Rect(bx + 3 * (bw + 8 * S), by, bw, bh), Loc.T("HIZ ") + sp))
                playSpeed = playSpeed == 1f ? 0.5f : playSpeed == 0.5f ? 0.25f : playSpeed == 0.25f ? 0.1f : playSpeed == 0.1f ? 2f : 1f;
            GUI.Label(new Rect(bx + 4 * (bw + 8 * S) + 10 * S, by, 260 * S, bh), Fmt(playT) + " / " + Fmt(play.Len), sLab);
            Rect sl = new Rect(24 * S, by + bh + 14 * S, W - 48 * S, 40 * S);
            ui.Add(new Rect(sl.x - 10 * S, sl.y - 14 * S, sl.width + 20 * S, sl.height + 20 * S));
            GUIStyle track = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight = 22 * S };
            GUIStyle thumb = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedHeight = 34 * S, fixedWidth = 34 * S };
            float nt = GUI.HorizontalSlider(sl, playT, 0f, Mathf.Max(0.01f, play.Len), track, thumb);
            if (Mathf.Abs(nt - playT) > 0.001f) Seek(nt);
            if (msgT > 0f) Toast(W, H, S);
        }

        // test kancalari
        public void TestPick(bool on) { carPick = on; }
        public string TestSwap(string model)
        {
            Info inf; CarDef d = CarLib.Find(model);
            if (play == null || d == null || !play.info.TryGetValue(targetId, out inf) || inf.type != 0) return "yok";
            SwapCar(inf, d); carPick = false; return d.name;
        }
        public string TestSave() { return Save(play, playPath) != null ? "tamam" : "hata"; }

        void LiveSwapPanel(Game g, float W, float H, float S)
        {
            if (pickList == null)
            {
                pickList = CarLib.ForSale();
                System.Array.Sort(pickList, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            }
            Rect panel = new Rect(W * 0.5f - 230 * S, 70 * S, 460 * S, H * 0.62f);
            Box(panel, new Color(0.04f, 0.05f, 0.08f, 0.9f));
            GUI.Label(new Rect(panel.x + 12 * S, panel.y + 2 * S, panel.width - 24 * S, 40 * S), Loc.T("Kayıt sürüyor • arabayı seç"), sSmall);
            Rect view = new Rect(panel.x + 8 * S, panel.y + 44 * S, panel.width - 16 * S, panel.height - 52 * S);
            float rowH = 52 * S;
            float maxS = Mathf.Max(0f, pickList.Length * rowH - view.height);
            Event e = Event.current;
            if (e.type == EventType.MouseDrag && view.Contains(e.mousePosition)) { liveScroll = Mathf.Clamp(liveScroll - e.delta.y, 0f, maxS); e.Use(); }
            if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition)) { liveScroll = Mathf.Clamp(liveScroll + e.delta.y * 30f, 0f, maxS); e.Use(); }
            GUI.BeginGroup(view);
            int first = Mathf.Max(0, (int)(liveScroll / rowH));
            int last = Mathf.Min(pickList.Length, first + (int)(view.height / rowH) + 2);
            for (int i = first; i < last; i++)
            {
                CarDef d = pickList[i];
                Rect row = new Rect(0, i * rowH - liveScroll, view.width, rowH - 6 * S);
                bool cur = g.car != null && g.car.def != null && g.car.def.model == d.model;
                if (cur) Box(row, new Color(1f, 0.8f, 0.2f, 0.5f));
                if (GUI.Button(row, d.name, sSmallBtn) && !cur) { LiveSwap(d); liveSwap = false; }
            }
            GUI.EndGroup();
        }

        /// <summary>Kurucu: surulen arabayi ayni yer/yon/hizla baska arabayla degistirir. Kayit durmaz.</summary>
        public string LiveSwap(CarDef d)
        {
            Game g = Game.I;
            if (g == null || !g.inCar || g.car == null || d == null) return "yok";
            Vehicle old = g.car;
            Vector3 p = old.transform.position;
            Quaternion r = old.transform.rotation;
            Vector3 vel = old.rb != null ? old.rb.velocity : Vector3.zero, ang = old.rb != null ? old.rb.angularVelocity : Vector3.zero;
            foreach (Collider c in old.GetComponentsInChildren<Collider>()) c.enabled = false;
            old.SetPlayer(false);
            g.car = null; g.inCar = false;
            Vehicle nv = CarLib.Spawn(d, p + Vector3.up * 0.12f, r.eulerAngles.y);
            if (nv == null) { g.EnterCar(old); return "yok"; }
            nv.transform.rotation = r;
            nv.owned = Shops.Owned(d.model);
            if (nv.owned) { try { CarMods.Apply(nv, CarMods.Load(d.model)); } catch (Exception) { } }
            g.EnterCar(nv);
            nv.engineOn = true;
            if (nv.rb != null) { nv.rb.velocity = vel; nv.rb.angularVelocity = ang; }
            Destroy(old.gameObject);
            Say(d.name);
            return d.name;
        }

        void CarPicker(Info tinf, float W, float H, float S)
        {
            if (pickList == null)
            {
                pickList = CarLib.ForSale();
                System.Array.Sort(pickList, (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            }
            Rect panel = new Rect(W - 470 * S, 70 * S, 450 * S, H - 70 * S - 140 * S);
            ui.Add(panel);
            Box(panel, new Color(0.04f, 0.05f, 0.08f, 0.92f));
            GUI.Label(new Rect(panel.x + 12 * S, panel.y + 4 * S, panel.width - 24 * S, 40 * S), Loc.T("Kayıttaki araba: ") + TargetName(), sSmall);
            Rect view = new Rect(panel.x + 8 * S, panel.y + 48 * S, panel.width - 16 * S, panel.height - 56 * S);
            float rowH = 54 * S;
            float maxS = Mathf.Max(0f, pickList.Length * rowH - view.height);
            Event e = Event.current;
            if (e.type == EventType.MouseDrag && view.Contains(e.mousePosition)) { carScroll = Mathf.Clamp(carScroll - e.delta.y, 0f, maxS); e.Use(); }
            if (e.type == EventType.ScrollWheel && view.Contains(e.mousePosition)) { carScroll = Mathf.Clamp(carScroll + e.delta.y * 30f, 0f, maxS); e.Use(); }
            GUI.BeginGroup(view);
            int first = Mathf.Max(0, (int)(carScroll / rowH));
            int last = Mathf.Min(pickList.Length, first + (int)(view.height / rowH) + 2);
            for (int i = first; i < last; i++)
            {
                CarDef d = pickList[i];
                Rect row = new Rect(0, i * rowH - carScroll, view.width, rowH - 6 * S);
                bool cur = d.model == tinf.model;
                if (cur) Box(row, new Color(1f, 0.8f, 0.2f, 0.5f));
                if (GUI.Button(row, d.name, sSmallBtn) && !cur) SwapCar(tinf, d);
            }
            GUI.EndGroup();
        }

        void SwapCar(Info tinf, CarDef d)
        {
            string oldName = TargetName();
            tinf.model = d.model;
            tinf.mods = "";
            if (tinf.label == oldName) tinf.label = "";
            Ghost gh;
            if (ghosts.TryGetValue(tinf.id, out gh))
            {
                if (gh.go != null) Destroy(gh.go);
                ghosts.Remove(tinf.id);
            }
            edited = true;
            cine.Reset();
            Say("Araba değişti: " + d.name + "  (kalıcı olması için KAYDET)");
        }

        void UpDownHold(Rect up, Rect dn, float H)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 gp = new Vector2(t.position.x, H - t.position.y);
                if (up.Contains(gp)) upHold = 1f;
                if (dn.Contains(gp)) upHold = -1f;
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                Vector2 gm = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y);
                if (up.Contains(gm)) upHold = 1f;
                if (dn.Contains(gm)) upHold = -1f;
            }
        }

        // ================================================================ sinematik yonetmen
        /// <summary>Hedefi otomatik cekimlerle izler: alcak takip, yol kenari, helikopter, yan takip, onden, drone, teker.</summary>
        public class Cine
        {
            public int shot = -1;
            float shotT, shotDur;
            Vector3 anchor, camPos;
            Quaternion camRot = Quaternion.identity;
            float fov = 55f, orbit;
            int side = 1;
            bool init;
            readonly System.Random rnd = new System.Random();
            public static readonly string[] Names = { "Alçak takip", "Yol kenarı", "Helikopter", "Yan takip", "Önden", "Drone", "Teker" };

            public void Reset() { shot = -1; init = false; }

            float R() { return (float)rnd.NextDouble(); }

            public void Tick(Camera cam, Vector3 tp, Vector3 vel, Vector3 fwd, bool car, float size, float roof, float dt)
            {
                Vector3 f = Util.Flat(fwd); if (f.sqrMagnitude < 0.0001f) f = Vector3.forward; f.Normalize();
                Vector3 r = new Vector3(f.z, 0f, -f.x);
                Vector3 vd = Util.Flat(vel); float spd = vd.magnitude;
                Vector3 dir = spd > 1.5f ? vd / spd : f;
                Vector3 look = tp + Vector3.up * (car ? roof * 0.5f : 1.2f);
                shotT += dt;
                bool cut = shot < 0 || shotT > shotDur;
                if (shot == 1 && !cut && Vector3.Dot(tp - anchor, dir) > 0f && Util.FlatDist(tp, anchor) > 35f) cut = true;
                if (shot == 5 && !cut && Util.FlatDist(tp, anchor) > 90f) cut = true;
                if (cut) NewShot(tp, dir, f, r, car, spd);
                float s = car ? 1f : 0.45f;
                Vector3 want;
                float wantFov;
                switch (shot)
                {
                    case 0: want = tp - f * (4.5f + size) * s + Vector3.up * (car ? roof * 0.8f : 1.0f); look = tp + f * 4f * s + Vector3.up * (car ? roof * 0.45f : 1.2f); wantFov = 62f; break;
                    case 1:
                        {
                            want = anchor;
                            float d = Vector3.Distance(anchor, look);
                            wantFov = Mathf.Clamp(2f * Mathf.Atan2(size * 1.3f + 1.5f, d) * Mathf.Rad2Deg, 9f, 60f);
                            break;
                        }
                    case 2: orbit += dt * 14f; want = tp + Quaternion.Euler(0f, orbit, 0f) * Vector3.forward * (car ? 22f : 9f) + Vector3.up * (car ? 13f : 5f); wantFov = 50f; break;
                    case 3: want = tp + r * side * (car ? 6.5f : 2.8f) + f * (car ? 1.5f : 0.3f) + Vector3.up * (car ? 1.0f : 1.4f); wantFov = 48f; break;
                    case 4: want = tp + f * (5f + size) * s + r * side * 1.2f * s + Vector3.up * (car ? 0.8f : 1.3f); wantFov = 55f; break;
                    case 5: anchor += dir * spd * 0.5f * dt; want = anchor; wantFov = 45f; break;
                    default: want = tp + r * side * (size * 0.24f + 1.0f) - f * (size * 0.33f) + Vector3.up * 0.45f; look = tp + f * 14f + Vector3.up * 0.5f; wantFov = 72f; break;
                }
                // takip cekimlerinde duvara gomulme
                if (shot != 1 && shot != 5 && shot != 2)
                {
                    RaycastHit h;
                    Vector3 from = tp + Vector3.up * (car ? roof * 0.6f : 1.3f), to = want - from;
                    if (Physics.Raycast(from, to.normalized, out h, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null)
                        want = h.point - to.normalized * 0.4f;
                }
                float gh = City.GroundHeight(want.x, want.z) + 0.35f;
                if (want.y < gh) want.y = gh;
                bool hard = !init || (cut && !Ayarlar.CalmCamera);
                if (hard) { camPos = want; fov = wantFov; init = true; }
                else
                {
                    float k = (shot == 1 || shot == 5) ? 1f : 1f - Mathf.Exp(-dt * (shot == 6 ? 25f : 7f));
                    camPos = Vector3.Lerp(camPos, want, k);
                    fov = Mathf.Lerp(fov, wantFov, 1f - Mathf.Exp(-dt * 4f));
                }
                Vector3 lk = look - camPos;
                if (lk.sqrMagnitude < 0.01f) lk = f;
                Quaternion wr = Quaternion.LookRotation(lk);
                camRot = hard ? wr : Quaternion.Slerp(camRot, wr, 1f - Mathf.Exp(-dt * (shot == 6 ? 25f : 10f)));
                cam.transform.SetPositionAndRotation(camPos, camRot);
                cam.fieldOfView = fov;
            }

            void NewShot(Vector3 tp, Vector3 dir, Vector3 f, Vector3 r, bool car, float spd)
            {
                int[] carShots = { 0, 1, 2, 3, 4, 5, 6, 1, 3, 0 };
                int[] footShots = { 2, 3, 4, 0, 3 };
                int prev = shot;
                for (int k = 0; k < 8; k++)
                {
                    shot = car ? carShots[rnd.Next(carShots.Length)] : footShots[rnd.Next(footShots.Length)];
                    if (spd < 2f && (shot == 1 || shot == 5)) continue;   // durgunken gecis cekimleri anlamsiz
                    if (shot != prev) break;
                }
                shotT = 0f;
                shotDur = (3.5f + R() * 3f) * (Ayarlar.CalmCamera ? 1.6f : 1f);
                side = R() < 0.5f ? 1 : -1;
                if (shot == 1)
                {
                    anchor = tp + dir * Mathf.Clamp(spd * 2.2f, 18f, 45f) + new Vector3(dir.z, 0f, -dir.x) * side * (5f + R() * 4f);
                    anchor.y = City.GroundHeight(anchor.x, anchor.z) + 1.1f + R() * 1.5f;
                    shotDur = 9f;
                    if (Physics.Linecast(anchor, tp + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) shot = 3;
                }
                if (shot == 5)
                {
                    anchor = tp + dir * 30f + new Vector3(dir.z, 0f, -dir.x) * side * 12f + Vector3.up * 9f;
                    shotDur = 5.5f;
                }
                if (shot == 2) { orbit = Quaternion.LookRotation(-f).eulerAngles.y; shotDur = 6f; }
            }
        }
    }
}
