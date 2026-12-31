using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Otomatik test turu: oyun "-tour" ile acilinca sehri gezip ekran goruntusu alir ve teshis kaydi yazar.
    /// Sanal makinede (xvfb) calistirilir; telefonda devreye girmez.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class TourBot : MonoBehaviour
    {
        public static bool Active;
        bool second;     // "-tour2": ayni makinedeki ikinci oyuncu (online testi)
        bool bot;        // "-bot": oyuncunun odasina giren uzaktan yonetilen oyuncu (ceyobot)
        string botCode = "", botPass = "";
        bool spoilerOnly, kitOnly, worldOnly, logoOnly, newOnly, modOnly, ceyoOnly, gorOnly, mapOnly, hyOnly, arbOnly, kayitOnly, kalOnly, pcOnly, perfOnly;                   // "-spoyler": sadece tum araba x tum spoyler fotograf testi
        bool botHost;                       // "-host": bot kendi (sifreli) odasini kurar — test sunucusu
        string botRoom = "Test Sunucusu", botOnly = "";
        float botTime = 1800f;
        string dir;
        readonly StringBuilder log = new StringBuilder();
        public bool drive, braking;
        bool tOn; float tThr, tBrk, tStr;   // fizik testi girdileri

        public static bool TryStart(GameObject host)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            bool on = false, two = false;
            string d = null;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "-tour") on = true;
                if (a[i] == "-tour2") { on = true; two = true; }
                if (a[i] == "-bot") { on = true; }
                if (a[i] == "-shotdir" && i + 1 < a.Length) d = a[i + 1];
            }
            if (!on) return false;
            // test botu sadece test derlemelerinde (3.1, 2.9) ve Linux sunucusunda calisir: oyunculara giden surumde -tour/-bot ile hile yapilamasin
            string[] vp = Application.version.Split('.');
            int vn;
            if (Application.platform != RuntimePlatform.LinuxPlayer && !Application.isEditor && int.TryParse(vp[vp.Length - 1], out vn) && vn >= 100) return false;
            Active = true;
            TourBot t = host.AddComponent<TourBot>();
            t.second = two;
            for (int i = 0; i + 1 < a.Length; i++)
            {
                if (a[i] == "-bot") t.bot = true;
                if (a[i] == "-kod") t.botCode = a[i + 1];
                if (a[i] == "-sifre") t.botPass = a[i + 1];
                if (a[i] == "-oda") t.botRoom = a[i + 1];
                if (a[i] == "-sadece") t.botOnly = a[i + 1];
                if (a[i] == "-sure") { float v; if (float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) t.botTime = v; }
            }
            if (System.Array.IndexOf(a, "-bot") >= 0) t.bot = true;
            if (System.Array.IndexOf(a, "-host") >= 0) t.botHost = true;
            if (System.Array.IndexOf(a, "-spoyler") >= 0) t.spoilerOnly = true;
            if (System.Array.IndexOf(a, "-kit") >= 0) t.kitOnly = true;
            if (System.Array.IndexOf(a, "-logo") >= 0) t.logoOnly = true;
            if (System.Array.IndexOf(a, "-yeni") >= 0) t.newOnly = true;
            if (System.Array.IndexOf(a, "-modifiye") >= 0) t.modOnly = true;
            if (System.Array.IndexOf(a, "-ceyo") >= 0) t.ceyoOnly = true;
            if (System.Array.IndexOf(a, "-gorunum") >= 0) t.gorOnly = true;
            if (System.Array.IndexOf(a, "-harita") >= 0) t.mapOnly = true;
            if (System.Array.IndexOf(a, "-haritayap") >= 0) t.hyOnly = true;
            if (System.Array.IndexOf(a, "-arabalar") >= 0) t.arbOnly = true;
            if (System.Array.IndexOf(a, "-kayit") >= 0) t.kayitOnly = true;
            if (System.Array.IndexOf(a, "-dunya") >= 0) t.worldOnly = true;
            if (System.Array.IndexOf(a, "-perf") >= 0) t.perfOnly = true;
            if (System.Array.IndexOf(a, "-kalite") >= 0) t.kalOnly = true;
            if (System.Array.IndexOf(a, "-reklam") >= 0) t.rekOnly = true;
            if (System.Array.IndexOf(a, "-pctur") >= 0) { t.pcOnly = true; Hud.pcZorla = true; }
            t.dir = d ?? Path.Combine(Application.persistentDataPath, "shots");
            Directory.CreateDirectory(t.dir);
            return true;
        }

        void Start()
        {
            if (bot) { StartCoroutine(Bot()); return; }
            if (second) { StartCoroutine(Second()); return; }
            PlayerPrefs.DeleteAll();
            StartCoroutine(Run());
        }

        /// <summary>Ikinci oyuncu: birinci kopyanin kurdugu odaya kodla girer, modifiyeli arabayla yanina gelir, selam yazar.</summary>
        IEnumerator Second()
        {
            Game g = Game.I;
            while (!g.Loaded) yield return null;
            L("ikinci oyuncu basladi");
            if (Story.I != null) Story.I.FinishAll();
            string cf = Path.Combine(dir, "oda_kodu.txt");
            float t = 0f;
            while (!File.Exists(cf) && t < 840f) { t += Time.unscaledDeltaTime; yield return null; }
            if (!File.Exists(cf)) { L("oda kodu gelmedi"); Application.Quit(); yield break; }
            yield return W(0.5f);
            string code = File.ReadAllText(cf).Trim();
            L("oda kodu: " + code);
            Account ac = Account.I;
            t = 0f;
            while (!ac.ready && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            ac.SignIn("ceyo.test2", "Test1234.");
            t = 0f; yield return null;
            while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
            if (!ac.signedIn)
            {
                ac.SignUp("ceyo.test2", "Test1234.");
                t = 0f; yield return null;
                while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
            }
            L("ikinci hesap: " + ac.signedIn + " " + ac.username + " / " + ac.status);
            Online o = Online.I;
            o.Join(null, code, "7215");
            t = 0f; yield return null;
            while (t < 40f && (!Online.InRoom || !AnyPlaced(o))) { t += Time.unscaledDeltaTime; yield return null; }
            L("ikinci online: odada=" + Online.InRoom + " uzak=" + o.remotes.Count + " / " + o.status);
            if (Online.InRoom && AnyPlaced(o))
            {
                RemotePlayer h = null;
                foreach (RemotePlayer r in o.remotes.Values) { h = r; break; }
                Vector3 hp = h.pos;
                Vector3 f = Util.Flat(h.rot * Vector3.forward);
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                f.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, f);
                Vector3 sp = hp + f * 9f + Vector3.up * 1.2f;
                Vector3[] tries = { hp + f * 9f, hp - f * 9f, hp + right * 5f, hp - right * 5f, hp + f * 15f };
                foreach (Vector3 c in tries) if (Util.Free(c, 2.6f)) { sp = c + Vector3.up * 1.2f; break; }
                PlayerPrefs.SetString("mod_taurino_furia", JsonUtility.ToJson(new ModData { paint = 7, finish = 3, spoiler = 4, spoilerMat = 1, neon = 7, rim = 5, plate = "IKINCI", number = 22 }));
                Vehicle v = CarLib.Spawn(CarLib.Find("taurino_furia"), sp, Mathf.Atan2(-f.x, -f.z) * Mathf.Rad2Deg);
                Population.I.Release(v);
                CarMods.ApplySaved(v);
                g.EnterCar(v);
                yield return W(2f);
                o.Say("Selam! Ben ikinci oyuncu.");
                Transform vt = v.transform;
                Cam(vt.position - vt.forward * 6f + Vector3.up * 2.5f, hp + Vector3.up * 1f);
                yield return W(1.5f);
                yield return Shot("43_ikinci_oyuncu_gorus");
                g.rig.manual = false;
                yield return W(6f);
                L("ikinci ortak trafik: takipci=" + o.TrafficFollower + " hayalet araba=" + o.GhostCount + " kendi trafik=" + TrafficAI.All.Count);
                yield return Shot("43_ikinci_oyuncu_son");
                // yolcu koltugu
                t = 0f;
                while (t < 30f && !File.Exists(Path.Combine(dir, "ev_sahibi_arabada.txt"))) { t += Time.unscaledDeltaTime; yield return null; }
                yield return W(2f);
                RemotePlayer hr = null;
                foreach (RemotePlayer r in o.remotes.Values) if (r.id == 0) hr = r;
                if (hr != null && hr.car != null)
                {
                    g.ExitCar(true);
                    yield return W(0.5f);
                    Transform ht = hr.car.transform;
                    g.player.Teleport(ht.TransformPoint(new Vector3(hr.car.width * 0.5f + 1.2f, 0.3f, 0f)), 0f);
                    yield return W(0.6f);
                    L("yolcu: yakindaki arkadas arabasi=" + (g.nearRemote != null) + " normal araba=" + (g.nearCar != null ? g.nearCar.name : "yok"));
                    if (g.nearRemote != null) g.StartRide(g.nearRemote); else g.StartRide(hr.car);
                    yield return W(3f);
                    L("yolcu: biniyor=" + g.Riding + " koltuk-araba mesafe=" + Vector3.Distance(g.player.transform.position, hr.car.transform.position).ToString("0.0"));
                    yield return Shot("43b_yolcu_koltugu");
                    g.StopRide(null);
                    yield return W(1f);
                    L("yolcu: indi, biniyor=" + g.Riding);
                }
                else L("yolcu: ev sahibinin arabasi yok");
                // oto pazari: arabami 1. park yerine cek, ilana koy, arabadan in; ev sahibi alsin
                PlayerPrefs.SetInt("own_taurino_furia", 1);
                int m0 = g.money;
                Vehicle sv = g.lastCar != null ? g.lastCar : v;
                if (!g.inCar) g.EnterCar(sv);
                sv.Teleport(City.StallCenter(0) + Vector3.up * 0.5f, Quaternion.identity);
                yield return W(1.5f);
                string sr = Market.Sell(g.car, City.StallAt(g.car.transform.position, 0f), 12345, "Temiz, boyasız, ilk sahibinden");
                L("pazar: ilana koyma " + (sr ?? "tamam") + " park yeri=" + City.StallAt(g.car.transform.position, 0f));
                g.ExitCar(true);
                yield return W(1f);
                Hud.hideAll = false;
                Cam(City.StallCenter(0) + new Vector3(-8f, 4f, -14f), City.StallCenter(0) + Vector3.up * 1.5f);
                yield return W(0.8f);
                yield return Shot("44_pazar_ilan");
                g.rig.manual = false;
                L("pazar: indikten sonra ilan sayisi=" + Market.list.Count);
                t = 0f;
                while (t < 20f && Shops.Owned("taurino_furia")) { t += Time.unscaledDeltaTime; yield return null; }
                L("pazar sonuc (satici): hala sahip=" + Shops.Owned("taurino_furia") + " para " + m0 + " -> " + g.money);
                // cikip ayni sifreyle tekrar gir
                o.Leave();
                yield return W(2f);
                o.Join(null, code, "7215");
                t = 0f; yield return null;
                while (t < 35f && !(Online.InRoom && o.Connected)) { t += Time.unscaledDeltaTime; yield return null; }
                L("tekrar giris (sifreli): odada=" + Online.InRoom + " bagli=" + o.Connected + " / " + o.status);
                yield return W(2f);
                // baglanti kopmasi (arka plan gibi): odadan atilmadan geri baglanmali
                o.TestReconnect();
                yield return W(1f);
                t = 0f;
                while (t < 40f && !(Online.InRoom && o.Connected)) { t += Time.unscaledDeltaTime; yield return null; }
                L("kopma sonrasi geri baglanma: odada=" + Online.InRoom + " bagli=" + o.Connected + " uzak=" + o.remotes.Count + " / " + o.status);
                yield return W(2f);
                File.WriteAllText(Path.Combine(dir, "ikinci_bitti.txt"), "1");
                o.Leave();
                yield return W(3f);
            }
            L("ikinci oyuncu bitti");
            Application.Quit();
        }

        // ---------------------------------------------------------------- ceyobot: oyuncuyla oynayan uzaktan yonetilen oyuncu
        readonly List<string> chatLog = new List<string>();
        bool follow = true;
        int cmdSeen, brainSeen, chatN;

        IEnumerator Bot()
        {
            Game g = Game.I;
            while (!g.Loaded) yield return null;
            L("ceyobot basladi, kod=" + botCode);
            // sunucuda islemciyi yapay zekaya birak: dusuk kare hizi ve kalite
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = botHost ? 20 : 30;
            if (Story.I != null) Story.I.FinishAll();
            Online.OnChat += s => { chatLog.Add(System.DateTime.UtcNow.ToString("HH:mm:ss") + " " + s); };
            // gelen oyuncu mesajlari yapay zeka beynine: sohbet.txt satirlari "n|kim|mesaj"
            Online.OnChatMsg += (who, text) =>
            {
                chatN++;
                string clean = (text ?? "").Replace('\n', ' ').Replace('\r', ' ').Replace('|', '/');
                try { File.AppendAllText(Path.Combine(dir, "sohbet.txt"), chatN + "|" + who + "|" + clean + "\n"); } catch { }
            };
            if (!string.IsNullOrEmpty(botOnly)) Online.OnlyName = botOnly;
            Account ac = Account.I;
            float t = 0f;
            while (!ac.ready && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            ac.SignIn("ceyobot", "Ceyo1234.");
            t = 0f; yield return null;
            while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
            if (!ac.signedIn)
            {
                ac.SignUp("ceyobot", "Ceyo1234.");
                t = 0f; yield return null;
                while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
            }
            L("hesap: " + ac.signedIn + " " + ac.username + " / " + ac.status);
            Online o = Online.I;
            if (botHost)
            {
                for (int attempt = 0; attempt < 5 && !Online.InRoom; attempt++)
                {
                    o.Create(botRoom, botPass, 2, 0);
                    t = 0f; yield return null;
                    while (t < 40f && !Online.InRoom && o.state != 0) { t += Time.unscaledDeltaTime; yield return null; }
                    L("oda kurma denemesi " + attempt + ": odada=" + Online.InRoom + " / " + o.status);
                    if (!Online.InRoom) yield return W(10f);
                }
            }
            for (int attempt = 0; attempt < 6 && !Online.InRoom && !botHost; attempt++)
            {
                o.Join(null, botCode, botPass);
                t = 0f; yield return null;
                while (t < 30f && !Online.InRoom && o.state != 0) { t += Time.unscaledDeltaTime; yield return null; }
                t = 0f;
                while (t < 15f && Online.InRoom && !AnyPlaced(o)) { t += Time.unscaledDeltaTime; yield return null; }
                L("katilma denemesi " + attempt + ": odada=" + Online.InRoom + " / " + o.status);
                if (!Online.InRoom) yield return W(10f);
            }
            WriteBotState("baslangic");
            if (!Online.InRoom) { L("odaya girilemedi"); yield return W(3f); Application.Quit(); yield break; }
            try { File.WriteAllText(Path.Combine(dir, "hazir.txt"), o.roomName + "|" + o.roomCode); } catch { }
            // modifiyeli araba ile yanina gel
            RemotePlayer h = Host(o);
            Vector3 hp = h != null ? h.pos : g.PlayerPos;
            PlayerPrefs.SetString("mod_g_entity", JsonUtility.ToJson(new ModData { paint = 10, finish = 3, spoiler = 5, spoilerMat = 1, neon = 7, rim = 2, rimColor = 15, caliper = 3, plate = "CEYOBOT", number = 7, exhaust = 2, smoke = 11 }));
            Vehicle car = CarLib.Spawn(CarLib.Find("g_entity"), hp + Vector3.up * 2f, 0f);
            Population.I.Release(car);
            CarMods.ApplySaved(car);
            g.EnterCar(car);
            TeleportNear(car, h);
            yield return W(1.5f);
            if (!botHost) o.Say("Selam! Ben ceyobot, geldim!");
            float stateT = 0f, shotT = 5f, stuckT = 0f;
            float end = Time.unscaledTime + botTime;
            bool met = false, warn5 = false, warn1 = false;
            while (Online.InRoom && Time.unscaledTime < end)
            {
                float dt = Time.unscaledDeltaTime;
                h = Host(o);
                if (botHost && h != null && !met)
                {
                    met = true; follow = true;
                    yield return W(1f);
                    TeleportNear(car, h);
                    int mins = Mathf.CeilToInt((end - Time.unscaledTime) / 60f);
                    o.Say("Hoş geldin " + h.name + "! Burası test sunucusu. Ben ceyobot, benimle yazışabilirsin. Sunucu " + mins + " dakika sonra kapanacak.");
                }
                if (h == null) met = false;
                float left = end - Time.unscaledTime;
                if (!warn5 && left < 300f && botTime > 600f) { warn5 = true; o.Say("Test sunucusu 5 dakika sonra kapanıyor."); }
                if (!warn1 && left < 60f) { warn1 = true; o.Say("Test sunucusu 1 dakika sonra kapanıyor!"); }
                ReadCommands(o, car, h, "komut.txt", ref cmdSeen);
                ReadCommands(o, car, h, "beyin.txt", ref brainSeen);
                if (g.car != car || car == null)
                {
                    if (car == null || car.exploded) { car = CarLib.Spawn(CarLib.Find("g_entity"), g.PlayerPos + Vector3.up * 2f, 0f); CarMods.ApplySaved(car); }
                    if (g.inCar && g.car != car) g.ExitCar(true);
                    g.EnterCar(car);
                }
                if (h != null && follow) Drive(car, h, dt, ref stuckT);
                else { car.throttle = 0f; car.brake = 1f; car.steer = 0f; }
                stateT -= dt; shotT -= dt;
                if (stateT <= 0f) { stateT = 4f; WriteBotState("oyunda"); }
                if (shotT <= 0f && h != null)
                {
                    shotT = 15f;
                    Vector3 tp = o.TagPos(h);
                    g.rig.manual = true;
                    Vector3 from = car.transform.position + Vector3.up * 2.5f - Util.Flat(tp - car.transform.position).normalized * 4f;
                    g.cam.transform.position = from;
                    g.cam.transform.rotation = Quaternion.LookRotation(tp - from);
                    yield return Shot("bot_goruntu");
                    g.rig.manual = false;
                }
                yield return null;
            }
            WriteBotState("bitti");
            if (Online.InRoom) { o.Say(botHost ? "Test sunucusu kapandı. Görüşürüz!" : "Ben kaçtım, görüşürüz!"); yield return W(1.5f); o.Leave(); }
            yield return W(3f);
            L("ceyobot bitti");
            Application.Quit();
        }

        static RemotePlayer Host(Online o)
        {
            RemotePlayer best = null;
            foreach (RemotePlayer r in o.remotes.Values) { if (r.lastT <= 0f) continue; if (best == null || r.id == 0) best = r; }
            return best;
        }

        void TeleportNear(Vehicle car, RemotePlayer h)
        {
            if (h == null || car == null) return;
            Vector3 f = Util.Flat(h.rot * Vector3.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            f.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, f);
            Vector3[] tries = { h.pos - f * 9f, h.pos + right * 4f - f * 6f, h.pos - right * 4f - f * 6f, h.pos + f * 9f, h.pos - f * 15f };
            Vector3 p = h.pos - f * 9f;
            foreach (Vector3 c in tries) if (Util.Free(c, 2.4f)) { p = c; break; }
            car.transform.SetPositionAndRotation(p + Vector3.up * 1.2f, Quaternion.LookRotation(f));
            car.rb.velocity = Vector3.zero; car.rb.angularVelocity = Vector3.zero;
        }

        void Drive(Vehicle car, RemotePlayer h, float dt, ref float stuckT)
        {
            Vector3 hf = Util.Flat(h.rot * Vector3.forward).normalized;
            Vector3 target = h.inCar ? h.pos - hf * 8f : h.pos - hf * 5f;
            Vector3 lp = car.transform.InverseTransformPoint(target);
            float dist = Util.FlatDist(car.transform.position, target);
            float ang = Mathf.Atan2(lp.x, lp.z) * Mathf.Rad2Deg;
            if (dist > 70f) { TeleportNear(car, h); stuckT = 0f; return; }
            float hs = h.vel.magnitude;
            float want = dist < 6f ? 0f : Mathf.Clamp(hs + (dist - 8f) * 0.8f, 3f, 45f);
            float sp = car.ForwardSpeed;
            car.steer = Mathf.Clamp(ang / 30f, -1f, 1f);
            car.handbrake = 0f;
            if (Mathf.Abs(ang) > 110f && dist < 25f) { car.throttle = -0.7f; car.brake = 0f; car.steer = -car.steer; }
            else if (sp < want - 1f) { car.throttle = 1f; car.brake = 0f; }
            else if (sp > want + 3f) { car.throttle = 0f; car.brake = 0.8f; }
            else { car.throttle = 0.3f; car.brake = 0f; }
            if (dist < 6f && hs < 1f) { car.throttle = 0f; car.brake = 1f; }
            if (Mathf.Abs(sp) < 1f && car.throttle > 0.5f) stuckT += dt; else stuckT = 0f;
            if (stuckT > 4f) { TeleportNear(car, h); stuckT = 0f; }
            car.nitroIn = dist > 35f;
        }

        void ReadCommands(Online o, Vehicle car, RemotePlayer h, string file, ref int seen)
        {
            string f = Path.Combine(dir, file);
            if (!File.Exists(f)) return;
            string[] lines;
            try { lines = File.ReadAllLines(f); } catch { return; }
            foreach (string ln in lines)
            {
                int bar = ln.IndexOf('|');
                if (bar <= 0) continue;
                int n;
                if (!int.TryParse(ln.Substring(0, bar), out n) || n <= seen) continue;
                seen = n;
                string c = ln.Substring(bar + 1);
                if (c == "/gel") { TeleportNear(car, h); follow = true; }
                else if (c == "/takip") follow = true;
                else if (c == "/dur") follow = false;
                else if (c == "/drift") StartCoroutine(Drift(car));
                else if (c == "/korna") StartCoroutine(Horn(car));
                else o.Say(c);
                L(file + " " + n + ": " + c);
            }
        }

        IEnumerator Drift(Vehicle car)
        {
            bool f0 = follow; follow = false;
            float t = 0f;
            while (t < 3f && car != null) { car.throttle = 1f; car.handbrake = 1f; car.steer = 1f; car.brake = 0f; t += Time.deltaTime; yield return null; }
            if (car != null) car.handbrake = 0f;
            follow = f0;
        }

        IEnumerator Horn(Vehicle car)
        {
            for (int i = 0; i < 3; i++) { Hud.horn = true; yield return W(0.25f); Hud.horn = false; yield return W(0.15f); }
        }

        void WriteBotState(string phase)
        {
            Game g = Game.I;
            Online o = Online.I;
            StringBuilder b = new StringBuilder();
            b.AppendLine("durum " + phase + " " + System.DateTime.UtcNow.ToString("HH:mm:ss"));
            b.AppendLine("odada " + Online.InRoom + " kod " + o.roomCode + " " + o.status);
            b.AppendLine("ben " + g.PlayerPos.ToString("F0") + " arabada " + g.inCar + " hiz " + (g.car != null ? (g.car.Speed * 3.6f).ToString("0") : "-"));
            foreach (RemotePlayer r in o.remotes.Values)
                b.AppendLine("oyuncu " + r.name + " id " + r.id + " konum " + r.pos.ToString("F0") + " arabada " + r.inCar + " model " + r.model + " hiz " + (r.vel.magnitude * 3.6f).ToString("0") + " uzaklik " + Util.FlatDist(r.pos, g.PlayerPos).ToString("0"));
            b.AppendLine("--- sohbet");
            int s0 = Mathf.Max(0, chatLog.Count - 30);
            for (int i = s0; i < chatLog.Count; i++) b.AppendLine(chatLog[i]);
            try { File.WriteAllText(Path.Combine(dir, "durum.txt"), b.ToString()); } catch { }
        }

        static bool AnyPlaced(Online o)
        {
            foreach (RemotePlayer r in o.remotes.Values) if (r.lastT > 0f) return true;
            return false;
        }

        void L(string s)
        {
            log.AppendLine("[" + Time.realtimeSinceStartup.ToString("0.0") + "] " + s);
            File.WriteAllText(Path.Combine(dir, bot ? "bot_log.txt" : (second ? "tour2.txt" : "tour.txt")), log.ToString());
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            t.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(82));
            Destroy(t);
            L("goruntu: " + name + "  fps~" + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("0.0"));
        }

        void Stats(string tag)
        {
            int vis = 0, draws = 0, statics = 0;
            long tris = 0;
            int skinned = 0;
            foreach (Renderer r in FindObjectsOfType<Renderer>())
            {
                if (!r.enabled || !r.isVisible) continue;
                vis++;
                draws += r.sharedMaterials.Length;
                if (r.isPartOfStaticBatch) { statics++; continue; }
                Mesh m = null;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null) m = mf.sharedMesh;
                SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
                if (sk != null) { m = sk.sharedMesh; skinned++; }
                if (m != null) for (int i = 0; i < m.subMeshCount; i++) tris += m.GetIndexCount(i) / 3;
            }
            L("ISTATISTIK " + tag + ": gorunur renderer=" + vis + " (statik " + statics + ", iskeletli " + skinned + ")  malzeme cizimi~" + draws + "  dinamik ucgen=" + tris);
        }

        IEnumerator W(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // ---------------------------------------------------------------- sehir disi dunya testi
        void PutCar(Vehicle v, Vector3 p, Vector3 fwd)
        {
            fwd = Util.Flat(fwd);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            RaycastHit h;
            float y = p.y;
            if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out h, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) y = h.point.y;
            v.Teleport(new Vector3(p.x, y + 0.6f, p.z), Quaternion.LookRotation(fwd.normalized));
        }

        IEnumerator ChaseShot(string name, Vehicle v, Vector3 p, Vector3 fwd)
        {
            Game g = Game.I;
            PutCar(v, p, fwd);
            g.rig.manual = false;
            yield return W(0.4f);
            g.rig.SnapBehind();
            yield return W(1.2f);
            L(name + ": araba=" + v.transform.position.ToString("0.0") + " zemin=" + City.GroundHeight(p.x, p.z).ToString("0.0"));
            yield return Shot(name);
            Stats(name);
        }

        // ---------------------------------------------------------------- NFS tarzi arcade drift
        string DriftLog(Vehicle v, float t)
        {
            Vector3 fv = Util.Flat(v.rb.velocity);
            float slip = fv.magnitude > 1f ? Vector3.SignedAngle(Util.Flat(v.transform.forward), fv, Vector3.up) : 0f;
            return "t=" + t.ToString("0.0") + " hiz=" + Mathf.RoundToInt(fv.magnitude * 3.6f) + "km/s kayma=" + slip.ToString("0") + " drift=" + v.Drifting + " aci=" + v.DriftAngle.ToString("0") + " yon=" + Mathf.RoundToInt(Mathf.Atan2(fv.x, fv.z) * Mathf.Rad2Deg);
        }

        IEnumerator DriftTest(Vehicle v)
        {
            Game g = Game.I;
            if (!g.inCar || g.car != v) { g.EnterCar(v); yield return W(0.5f); }
            v.health = 1000f; v.engineOn = true;
            // 0) 100 km/s'de serit degistirme: kisa sol, kisa sag (drift OLMAMALI, kayma kucuk kalmali)
            Vector3 start = new Vector3(0f, 0f, 700f);
            PutCar(v, start, Vector3.right);
            yield return W(0.6f);
            v.rb.velocity = v.transform.forward * 28f;
            float t = 0f, next = 0f; bool shot = false;
            while (t < 2.4f)
            {
                v.throttle = 1f; v.brake = 0f; v.handbrake = 0f; v.steer = t < 0.35f ? -1f : (t > 0.9f && t < 1.25f ? 1f : 0f);
                if (t >= next) { L("serit degistir: " + DriftLog(v, t)); next += 0.3f; }
                t += Time.deltaTime; yield return null;
            }
            // 0b) 100 km/s'de gaz + tam direksiyon, el freni YOK: normal viraj (drift olmamali)
            PutCar(v, start, Vector3.right);
            yield return W(0.6f);
            v.rb.velocity = v.transform.forward * 28f;
            t = 0f; next = 0f;
            while (t < 2f)
            {
                v.throttle = 1f; v.brake = 0f; v.handbrake = 0f; v.steer = 1f;
                if (t >= next) { L("normal viraj: " + DriftLog(v, t)); next += 0.4f; }
                t += Time.deltaTime; yield return null;
            }
            // 1) 100 km/s'de el freni (0.3 sn) + tam sag direksiyon: drift
            PutCar(v, start, Vector3.right);
            yield return W(0.6f);
            v.rb.velocity = v.transform.forward * 28f;
            t = 0f; next = 0f;
            while (t < 3.4f)
            {
                v.throttle = 1f; v.brake = 0f; v.handbrake = t < 0.3f ? 1f : 0f; v.steer = 1f;
                if (t >= next) { L("drift el freni 100: " + DriftLog(v, t)); next += 0.3f; }
                if (!shot && t > 1.5f) { shot = true; yield return Shot("drift_01_nfs_kayma"); }
                t += Time.deltaTime; yield return null;
            }
            // 2) direksiyonu birak: duzelip cikmali (360 atmadan)
            t = 0f; next = 0f;
            while (t < 1.6f)
            {
                v.throttle = 1f; v.brake = 0f; v.handbrake = 0f; v.steer = 0f;
                if (t >= next) { L("drift birak: " + DriftLog(v, t)); next += 0.4f; }
                t += Time.deltaTime; yield return null;
            }
            // 3) el freni ile giris 60 km/s, sonra ters yone gecis
            PutCar(v, start + Vector3.forward * 60f, Vector3.right);
            yield return W(0.6f);
            v.rb.velocity = v.transform.forward * 17f;
            t = 0f; next = 0f; shot = false;
            while (t < 3.2f)
            {
                v.throttle = 1f; v.brake = 0f; v.handbrake = t < 0.3f ? 1f : 0f; v.steer = t < 1.6f ? -1f : 1f;
                if (t >= next) { L("drift el freni+gecis: " + DriftLog(v, t)); next += 0.4f; }
                if (!shot && t > 2.4f) { shot = true; yield return Shot("drift_02_yon_degistirme"); }
                t += Time.deltaTime; yield return null;
            }
            v.throttle = 0f; v.steer = 0f; v.brake = 1f;
            yield return W(1.5f);
            v.brake = 0f;
        }

        // ---------------------------------------------------------------- kayit (replay) ve sinematik kamera
        IEnumerator KayitTest(Vehicle v)
        {
            Game g = Game.I;
            if (!g.inCar || g.car != v) { g.EnterCar(v); yield return W(0.5f); }
            PutCar(v, City.Node(2, 3) + Vector3.right * 3.5f, Vector3.forward);
            yield return W(1f);
            string e = Replay.I.StartRec();
            L("kayit basla: " + (e ?? "tamam"));
            float t0 = Time.time;
            while (Time.time - t0 < 6f) { v.rb.velocity = v.transform.forward * 13f; yield return null; }
            yield return Shot("kayit_00_kayit_suruyor");
            e = Replay.I.StopRec();
            System.Collections.Generic.List<Replay.Header> l = Replay.I.List();
            L("kayit dur: " + (e ?? "tamam") + " dosya=" + l.Count + (l.Count > 0 ? " uzunluk=" + l[0].len.ToString("0.0") + " boyut=" + l[0].kb + "KB" : ""));
            v.rb.velocity = Vector3.zero;
            yield return W(2f);
            if (l.Count == 0) yield break;
            e = Replay.I.Play(l[0].path);
            L("oynat: " + (e ?? "tamam") + " durum=" + g.state);
            yield return W(1.5f);
            L("oynatma 1: " + Replay.I.DebugInfo());
            yield return Shot("kayit_01_sinematik");
            yield return W(2.5f);
            yield return Shot("kayit_02_sinematik");
            Replay.I.SetCamMode(1); yield return W(1f); yield return Shot("kayit_03_takip");
            Replay.I.SetCamMode(2); yield return W(0.5f); yield return Shot("kayit_04_serbest");
            Replay.I.SetCamMode(3); yield return W(0.8f); yield return Shot("kayit_05_kaput");
            Replay.I.NextTarget(1); Replay.I.SetCamMode(1); yield return W(0.8f);
            L("hedef degisti: " + Replay.I.DebugInfo());
            yield return Shot("kayit_06_baska_hedef");
            Replay.I.NextTarget(-1);
            Replay.I.SetCamMode(0); Replay.I.Seek(1f); Replay.I.playSpeed = 0.25f; Replay.I.paused = false;
            yield return W(2f);
            L("yavas: " + Replay.I.DebugInfo());
            yield return Shot("kayit_07_yavas_cekim");
            Replay.I.StopPlay();
            yield return W(1f);
            L("kayittan cikis: durum=" + g.state + " arabada=" + g.inCar + " araba gorunur=" + (g.car != null && g.car.GetComponentInChildren<Renderer>() != null && g.car.GetComponentInChildren<Renderer>().enabled));
            yield return Shot("kayit_08_cikis");
            // canli sinematik kamera
            Replay.I.ToggleLiveCine();
            t0 = Time.time;
            int k = 0;
            while (Time.time - t0 < 7f)
            {
                v.rb.velocity = v.transform.forward * 14f;
                if (Time.time - t0 > 2.5f * (k + 1) && k < 2) { k++; yield return Shot("kayit_09_canli_sinema_" + k); }
                yield return null;
            }
            Replay.I.ToggleLiveCine();
            v.rb.velocity = Vector3.zero;
            yield return W(0.5f);
        }

        // ---------------------------------------------------------------- dag yerleri, sehir disi trafik, dusme kurtarma, cekici, dag yarisi
        IEnumerator DagTest(Vehicle v)
        {
            Game g = Game.I;
            v.health = 1000f; v.engineOn = true;
            L("dag yerleri: " + City.mtnSites.Count + "  dag yarisi izgara=" + City.mtnGrid.Count + " cp=" + City.mtnCps.Count + "  para noktasi=" + g.city.cashSpots.Count + "  park yeri=" + g.city.parkSpots.Count);
            Hud.hideAll = true;
            g.cam.farClipPlane = 3000f;
            for (int k = 0; k < City.mtnSites.Count; k++)
            {
                City.MtnSite ms = City.mtnSites[k];
                L("yer " + ms.name + ": merkez=" + ms.c.ToString("0") + " r=" + ms.r + " y=" + ms.y.ToString("0.0") + " zemin=" + City.GroundHeight(ms.c.x, ms.c.z).ToString("0.0"));
                Cam(ms.c - ms.fwd * (ms.r + 30f) + Vector3.up * (ms.y + 30f), new Vector3(ms.c.x, ms.y, ms.c.z));
                yield return W(0.6f);
                yield return Shot("dag_yer_" + k + "_" + ms.kind);
            }
            Hud.hideAll = false;
            g.rig.manual = false;
            foreach (City.MtnSite ms in City.mtnSites)
                if (ms.kind == City.SiteDrift) { yield return ChaseShot("dag_drift_parki", v, ms.c - ms.fwd * 20f, ms.fwd); break; }

            // sehir disi trafik: otoban ve dag yolu
            List<Vector3> hp = City.outRoads[0].pts;
            PutCar(v, hp[hp.Count / 3], hp[hp.Count / 3 + 2] - hp[hp.Count / 3]);
            yield return W(5f);
            int far = 0; foreach (TrafficAI a in TrafficAI.All) if (a != null && Util.FlatDist(a.transform.position, Vector3.zero) > 420f) far++;
            L("otoban trafik: toplam=" + TrafficAI.All.Count + " sehir disi=" + far);
            yield return Shot("dag_otoban_trafik");
            List<Vector3> mp = City.mountain.pts;
            int mi = mp.Count / 3;
            PutCar(v, mp[mi], mp[mi + 3] - mp[mi]);
            yield return W(5f);
            int onM = 0; foreach (TrafficAI a in TrafficAI.All) if (a != null && Util.FlatDist(a.transform.position, mp[mi]) < 150f) onM++;
            L("dag yolu trafik: yakinda=" + onM + " toplam=" + TrafficAI.All.Count);
            yield return Shot("dag_yolu_trafik");

            // dusme kurtarma: arazinin altina ve harita disina
            Vector3 under = mp[mi] + new Vector3(60f, 0f, 0f);
            under.y = City.GroundHeight(under.x, under.z) - 25f;
            v.Teleport(under, Quaternion.identity);
            yield return W(1.5f);
            Vector3 rp, rd; float rh;
            Roads.Nearest(v.transform.position, 500f, out rp, out rd, out rh);
            L("kurtarma (arazi alti): araba=" + v.transform.position.ToString("0.0") + " zemin=" + City.GroundHeight(v.transform.position.x, v.transform.position.z).ToString("0.0") + " yola uzaklik=" + Util.FlatDist(rp, v.transform.position).ToString("0.0"));
            v.Teleport(new Vector3(1398f, 260f, 1200f), Quaternion.identity);
            yield return W(1.5f);
            L("kurtarma (harita disi): araba=" + v.transform.position.ToString("0.0"));
            yield return Shot("dag_kurtarma");

            // cekici: dag yolunda yaya iken kendi arabani cagir
            PlayerPrefs.SetInt("own_" + CarLib.Starter.model, 1);
            PutCar(v, mp[mp.Count / 2], mp[mp.Count / 2 + 3] - mp[mp.Count / 2]);
            yield return W(0.8f);
            g.ExitCar(true);
            yield return W(0.5f);
            v.Teleport(v.transform.position + Vector3.right * 400f + Vector3.up * 5f, Quaternion.identity);
            yield return W(0.5f);
            string cr = Shops.I.CallCar(CarLib.Starter);
            yield return W(1f);
            Vehicle called = null; float cd = 1e9f;
            foreach (Vehicle cv in Vehicle.All) if (cv != null && cv.def == CarLib.Starter) { float dd = Util.FlatDist(cv.transform.position, g.PlayerPos); if (dd < cd) { cd = dd; called = cv; } }
            L("cekici (dag): sonuc=" + (cr ?? "tamam") + " araba uzaklik=" + cd.ToString("0.0"));
            yield return Shot("dag_cekici");
            if (called != null) { g.EnterCar(called); v = called; }
            yield return W(0.5f);

            // dag yarisi
            if (Race.CourseReady(Race.CourseMountain))
            {
                PutCar(v, City.mtnGrid[0], City.mtnGridDir[0]);
                yield return W(0.5f);
                Race.I.Begin(false, 0, Race.CourseMountain);
                yield return W(1.5f);
                yield return Shot("dag_yarisi_geri_sayim");
                yield return W(3f);
                int guard = 0;
                while (Race.I.state == 2 && guard++ < 30)
                {
                    Vector3 c = Race.I.NextCp;
                    int bi = 0; float bd = 1e9f;
                    for (int i = 0; i < mp.Count; i++) { float d = (mp[i] - c).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
                    Vector3 f = mp[Mathf.Min(mp.Count - 1, bi + 1)] - mp[Mathf.Max(0, bi - 1)];
                    PutCar(v, mp[Mathf.Max(0, bi - 6)], f);
                    yield return W(0.3f);
                    if (guard == 4) yield return Shot("dag_yarisi_yolda");
                    PutCar(v, c, f);
                    yield return W(0.3f);
                }
                L("dag yarisi sonu: durum=" + Race.I.state + " sure=" + Race.I.myTime.ToString("0.0") + " cp=" + Race.I.cp);
                yield return Shot("dag_yarisi_bitis");
                Race.I.Stop(null);
            }
            g.SetState(GameState.Map);
            yield return W(0.8f);
            yield return Shot("dag_harita");
            g.SetState(GameState.Playing);
        }

        // ---------------------------------------------------------------- cikartma, galeri vitrini, garaj
        IEnumerator YeniTest(Vehicle v)
        {
            Game g = Game.I;
            g.SetState(GameState.Playing);
            g.money = 500000;
            // cikartmalar
            List<Decal> dl = new List<Decal> {
                new Decal { shape = 1, color = new Color(1f, 0.4f, 0.05f), side = 0, u = 0.35f, v = -0.1f, size = 0.7f, aspect = 2.2f },
                new Decal { shape = 1, color = new Color(1f, 0.4f, 0.05f), side = 1, u = 0.35f, v = -0.1f, size = 0.7f, aspect = 2.2f },
                new Decal { shape = 3, color = Color.white, side = 2, u = 0f, v = 0f, size = 0.9f, aspect = 6f, rot = 90f },
                new Decal { shape = 0, color = new Color(0.2f, 0.6f, 1f), side = 0, u = -0.45f, v = 0.1f, size = 0.45f },
                new Decal { shape = 13, color = Color.black, side = 4, u = 0.3f, v = 0.1f, size = 0.3f } };
            ModData md = CarMods.Load(v.def.model);
            md.paint = 3;
            md.decals = Decals.Join(dl);
            CarMods.Save(v.def.model, md);
            CarMods.ApplySaved(v);
            yield return W(0.5f);
            Transform cr = null;
            foreach (Transform t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "cikartmalar") cr = t;
            int nm = 0, nv = 0;
            if (cr != null) foreach (MeshFilter mf in cr.GetComponentsInChildren<MeshFilter>()) { nm++; nv += mf.sharedMesh.vertexCount; }
            L("cikartma: kod uzunlugu=" + md.decals.Length + " mesh=" + nm + " kose=" + nv + " / json=" + JsonUtility.ToJson(md).Length);
            Hud.hideAll = true;
            Transform vt = v.transform;
            PutCar(v, new Vector3(-905f + 40f, 0f, -405f), Vector3.forward);
            yield return W(0.6f);
            vt = v.transform;
            Cam(vt.position - vt.right * 6.5f + Vector3.up * 1.4f, vt.position + Vector3.up * 0.6f);
            yield return W(0.4f);
            yield return Shot("yeni_01_cikartma_sol");
            Cam(vt.position + vt.right * 6.5f + Vector3.up * 1.4f, vt.position + Vector3.up * 0.6f);
            yield return W(0.4f);
            yield return Shot("yeni_02_cikartma_sag");
            Cam(vt.position - vt.forward * 5f + Vector3.up * 6f, vt.position);
            yield return W(0.4f);
            yield return Shot("yeni_03_cikartma_ust_arka");
            Hud.hideAll = false;
            g.rig.manual = false;
            // modifiye dukkaninda cikartma editoru
            int mi = Shops.I.kinds.IndexOf(ShopKind.Modifiye);
            Shops.I.open = mi;
            g.SetState(GameState.Shop);
            ModShop.Begin(v);
            ModShop.cat = System.Array.IndexOf(ModShop.Cats, "ÇIKARTMA");
            ModShop.decalSel = 0;
            yield return W(1.2f);
            yield return Shot("yeni_04_cikartma_editoru");
            // dokunmatik studyo: dokunarak ekle, surukle, bayrak
            DecalStudio.Open();
            yield return W(1.4f);
            DecalStudio.shape = 17; DecalStudio.color = new Color(0.9f, 0.04f, 0.09f);
            bool a1 = DecalStudio.AddAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.47f));
            L("studyo ekle (hilal+yildiz): " + a1 + " " + DecalStudio.lastHit + " adet=" + DecalStudio.list.Count);
            yield return W(0.5f);
            float u0 = a1 ? DecalStudio.list[DecalStudio.sel].u : 0f;
            bool a2 = DecalStudio.DragTo(new Vector2(Screen.width * 0.40f, Screen.height * 0.50f));
            L("studyo surukle: " + a2 + " u " + u0.ToString("0.00") + " -> " + (DecalStudio.sel >= 0 ? DecalStudio.list[DecalStudio.sel].u.ToString("0.00") : "-") + " " + DecalStudio.lastHit);
            DecalStudio.shape = 18;
            bool a3 = DecalStudio.AddAt(new Vector2(Screen.width * 0.60f, Screen.height * 0.50f));
            DecalStudio.shape = 16; DecalStudio.color = Color.white;
            bool a4 = DecalStudio.AddAt(new Vector2(Screen.width * 0.47f, Screen.height * 0.40f));
            DecalStudio.Commit(true);
            L("studyo bayrak=" + a3 + " hilal=" + a4 + " toplam=" + DecalStudio.list.Count + " sepet=" + ModShop.Total());
            yield return W(1f);
            yield return Shot("yeni_06_studyo");
            DecalStudio.sel = -1; DecalStudio.yaw = 150f; DecalStudio.pitch = 30f;
            yield return W(1.4f);
            yield return Shot("yeni_07_studyo_aci");
            DecalStudio.Close();
            yield return W(0.3f);
            Shops.I.Close();
            yield return W(0.5f);
            // oto pazari alani (havadan + yerden)
            Hud.hideAll = false;
            Cam(City.LotCenter + new Vector3(0f, 28f, -42f), City.LotCenter + Vector3.up * 1f);
            yield return W(0.8f);
            yield return Shot("yeni_05_oto_pazari");
            g.rig.manual = false;
            // galeri vitrini
            int gi2 = Shops.I.kinds.IndexOf(ShopKind.Galeri);
            Shops.I.open = gi2;
            g.SetState(GameState.Shop);
            Shops.I.GalleryShow(CarLib.Find("taurino_furia") ?? CarLib.Heroes[0]);
            yield return W(1.5f);
            yield return Shot("yeni_10_galeri_vitrin");
            Shops.I.GalleryShow(CarLib.Find("t_coupe") ?? CarLib.Heroes[1]);
            yield return W(1f);
            yield return Shot("yeni_11_galeri_vitrin2");
            Shops.I.Close();
            yield return W(0.5f);
            // garaj: satin al, arabayi koy, iceri gir, arabayla cik
            string br = Garages.I.Buy(0);
            L("garaj satin alma: " + (br ?? "tamam") + " para=" + g.money);
            PlayerPrefs.SetInt("own_t_coupe", 1); PlayerPrefs.SetInt("own_g_alpha", 1);
            PlayerPrefs.SetString("garaj_0", "t_coupe,g_alpha");
            if (!g.inCar) g.EnterCar(v);
            Garages.I.Enter(0, true);
            yield return W(1.5f);
            L("garaj ici: icerde=" + Garages.I.inside + " kayitli=" + string.Join(",", Garages.Stored(0).ToArray()) + " oyuncu=" + g.PlayerPos.ToString("0.0"));
            Hud.hideAll = true;
            Cam(Garages.Room + new Vector3(21f, 3.2f, 0f), Garages.Room + new Vector3(-6f, 0.5f, 0f));
            yield return W(0.6f);
            yield return Shot("yeni_20_garaj_ici");
            Hud.hideAll = false;
            g.rig.manual = false;
            Vehicle gc = null;
            foreach (Vehicle cv in FindObjectsOfType<Vehicle>()) if (Garages.I.InRoom(cv.transform.position) && cv.def != null && cv.def.model == "g_alpha") gc = cv;
            if (gc != null)
            {
                g.EnterCar(gc);
                yield return W(0.5f);
                gc.Teleport(Garages.Room + new Vector3(23f, 0.5f, 0f), Quaternion.LookRotation(Vector3.right));
                yield return W(1f);
                L("garajdan cikis: arabada=" + g.inCar + " konum=" + g.PlayerPos.ToString("0.0") + " icerde=" + Garages.I.inside + " kayitli=" + string.Join(",", Garages.Stored(0).ToArray()));
                yield return Shot("yeni_21_garajdan_cikis");
            }
            else L("garaj: g_alpha icerde bulunamadi");
            yield return OzelTest();
        }

        /// <summary>Kurucuya ozel karakter (ceyo0134): model yuklendi mi, animasyonlar oynuyor mu.</summary>
        IEnumerator OzelTest()
        {
            Game g = Game.I;
            if (g.inCar) g.ExitCar(true);
            if (Garages.I != null && Garages.I.inside >= 0) { g.player.transform.position = new Vector3(-189.8f, 0.1f, -140f); }
            yield return W(0.8f);
            Account.testFounder = true;
            yield return W(0.6f);
            Person pb = g.player.body;
            int verts = 0, clips = 0; float hgt = 0f;
            foreach (SkinnedMeshRenderer r in pb.GetComponentsInChildren<SkinnedMeshRenderer>()) { verts += r.sharedMesh != null ? r.sharedMesh.vertexCount : 0; hgt = Mathf.Max(hgt, r.bounds.max.y - pb.transform.position.y); }
            if (pb.anim != null) foreach (AnimationState st in pb.anim) clips++;
            L("ozel karakter: var=" + Person.HasOzel + " kose=" + verts + " animasyon=" + clips + " boy~" + hgt.ToString("0.00"));
            g.player.enabled = false;
            Vector3 p = g.player.transform.position;
            Vector3 f = g.player.transform.forward; f.y = 0f; f.Normalize();
            Vector3 rt = Vector3.Cross(Vector3.up, f);
            Hud.hideAll = true;
            string[] poz = { "dur", "yuru", "kos", "silah" };
            float[] hiz = { 0f, 1.4f, 5f, 0f };
            for (int i = 0; i < poz.Length; i++)
            {
                pb.armed = poz[i] == "silah";
                pb.speed = hiz[i];
                Vector3 cp = i % 2 == 0 ? p + f * 3.3f + Vector3.up * 1.15f : p + (f + rt).normalized * 3.3f + Vector3.up * 1.15f;
                Cam(cp, p + Vector3.up * 0.9f);
                yield return W(i == 0 ? 1.2f : 0.55f);
                yield return Shot("ozel_" + (i + 1) + "_" + poz[i]);
            }
            pb.armed = false; pb.speed = 0f;
            g.player.enabled = true;
            g.rig.manual = false;
            Hud.hideAll = false;
            Account.testFounder = false;
            yield return W(0.6f);
            L("ozel karakter (test bitti): normal oyuncuya dondu=" + (g.player.body != pb));
        }

        IEnumerator WorldTest()
        {
            Game g = Game.I;
            yield return W(4f);
            if (Story.I != null) Story.I.FinishAll();
            L("dunya testi: yol sayisi=" + City.outRoads.Count + " pist cp=" + City.trackCps.Count + " zirve=" + City.summit.ToString("0.0"));
            foreach (RoadPath rp in City.outRoads)
            {
                float len = 0f, maxG = 0f;
                for (int i = 1; i < rp.pts.Count; i++)
                {
                    float d = Util.FlatDist(rp.pts[i - 1], rp.pts[i]);
                    len += d;
                    if (d > 0.1f) maxG = Mathf.Max(maxG, Mathf.Abs(rp.pts[i].y - rp.pts[i - 1].y) / d);
                }
                L("yol " + rp.name + ": nokta=" + rp.pts.Count + " uzunluk=" + len.ToString("0") + "m en dik egim=%" + (maxG * 100f).ToString("0"));
            }
            Vehicle v = CarLib.Spawn(CarLib.Starter, g.PlayerPos + Vector3.right * 4f, 0f);
            v.owned = true;
            g.EnterCar(v);
            yield return W(1f);
            // havadan genel bakislar
            Hud.hideAll = true;
            float fov0 = g.cam.fieldOfView;
            g.cam.farClipPlane = 3000f;
            float fogS = RenderSettings.fogStartDistance, fogE = RenderSettings.fogEndDistance;
            RenderSettings.fogStartDistance = 1500f; RenderSettings.fogEndDistance = 4000f;
            Cam(new Vector3(0f, 1500f, -300f), new Vector3(0f, 0f, 0f));
            g.cam.fieldOfView = 60f;
            yield return W(1f);
            yield return Shot("dunya_00_havadan_tum");
            Cam(new Vector3(470f, 70f, -40f), new Vector3(300f, 0f, 39f));
            yield return W(0.6f);
            yield return Shot("dunya_01_sehir_cikisi");
            Cam(new Vector3(0f, 380f, 350f), new Vector3(-50f, 90f, 1050f));
            yield return W(0.6f);
            yield return Shot("dunya_02_dag_havadan");
            Cam(new Vector3(790f, 120f, 71f), new Vector3(1010f, 0f, 71f));
            yield return W(0.6f);
            yield return Shot("dunya_03_kasaba_havadan");
            Cam(new Vector3(0f, 300f, -620f), new Vector3(0f, 0f, -1030f));
            yield return W(0.6f);
            yield return Shot("dunya_04_pist_havadan");
            RenderSettings.fogStartDistance = fogS; RenderSettings.fogEndDistance = fogE;
            g.cam.fieldOfView = fov0;
            Hud.hideAll = false;
            // yer seviyesinden (arabayla)
            List<Vector3> hp = City.outRoads[0].pts;
            yield return ChaseShot("dunya_10_otoban", v, hp[hp.Count / 8] + City.outRoads[0].halfW * 0.3f * Vector3.zero, hp[hp.Count / 8 + 2] - hp[hp.Count / 8]);
            List<Vector3> mp = City.mountain.pts;
            int[] idx = { mp.Count / 10, mp.Count / 4, mp.Count * 2 / 5, mp.Count * 3 / 4 };
            for (int i = 0; i < idx.Length; i++)
                yield return ChaseShot("dunya_1" + (i + 1) + "_dag_yolu", v, mp[idx[i]], mp[idx[i] + 3] - mp[idx[i]]);
            // zirvede durup asagi bak
            yield return ChaseShot("dunya_15_zirve", v, City.summit, Vector3.left);
            // dag yolunda surus: fizik araba yola oturuyor mu
            PutCar(v, mp[mp.Count / 3], mp[mp.Count / 3 + 3] - mp[mp.Count / 3]);
            yield return W(2.5f);
            float off = 1e9f;
            foreach (Vector3 q in mp) off = Mathf.Min(off, Util.FlatDist(q, v.transform.position));
            L("dag yolunda 2.5 sn bekleme: y=" + v.transform.position.y.ToString("0.00") + " yola uzaklik=" + off.ToString("0.0") + " hiz=" + v.Speed.ToString("0.0"));
            yield return ChaseShot("dunya_20_kasaba", v, new Vector3(City.TownR(0) - 40f, 0f, City.TownZ(1) - 3f), Vector3.right);
            yield return ChaseShot("dunya_21_kasaba_ici", v, new Vector3(City.TownR(1) - 20f, 0f, City.TownZ(2) - 3f), Vector3.right);
            yield return ChaseShot("dunya_22_liman", v, new Vector3(City.TownR(3) + 10f, 0f, City.TownZ(1) + 30f), Vector3.right);
            // pist + yaris
            yield return ChaseShot("dunya_30_pist_giris", v, new Vector3(39f, 0f, -720f), Vector3.back);
            g.rig.manual = false;
            Race.I.Begin(false, 0);
            yield return W(1.5f);
            yield return Shot("dunya_31_yaris_geri_sayim");
            yield return W(3f);
            L("yaris durum=" + Race.I.state + " cp=" + Race.I.cp + " tur=" + Race.I.lap);
            int guard = 0;
            while (Race.I.state == 2 && guard++ < 40)
            {
                Vector3 c = Race.I.NextCp;
                List<Vector3> tp = City.track.pts;
                int bi = 0; float bd = 1e9f;
                for (int i = 0; i < tp.Count; i++) { float d = (tp[i] - c).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
                Vector3 f = tp[(bi + 1) % tp.Count] - tp[(bi - 1 + tp.Count) % tp.Count];
                PutCar(v, tp[(bi - 6 + tp.Count) % tp.Count], f);
                yield return W(0.3f);
                if (guard == 3) yield return Shot("dunya_32_yaris_pistte");
                PutCar(v, c, f);
                yield return W(0.3f);
            }
            L("yaris sonu: durum=" + Race.I.state + " sure=" + Race.I.myTime.ToString("0.0") + " sonuc=" + Race.I.results.Count + " tur=" + Race.I.lap);
            yield return W(0.5f);
            yield return Shot("dunya_33_yaris_bitis");
            // GPS: sehirden zirveye, kasabaya, piste rota yollari izlemeli
            Race.I.Stop(null);
            PutCar(v, City.Node(3, 3) + new Vector3(0f, 0f, 20f), Vector3.forward);
            Vector3[] gt = { City.summit, City.townCenter + new Vector3(-32f, 0f, 0f), new Vector3(-150f, 0f, -800f) };
            string[] gn = { "zirve", "kasaba", "pist" };
            for (int q = 0; q < gt.Length; q++)
            {
                g.waypoint = gt[q]; g.hasWaypoint = true;
                yield return W(1.2f);
                float worst = 0f;
                foreach (Vector3 rp in Gps.route)
                {
                    float best = 1e9f;
                    foreach (RoadPath r in City.outRoads) foreach (Vector3 pp in r.pts) best = Mathf.Min(best, Util.FlatDist(pp, rp));
                    if (Mathf.Abs(rp.x) < 285f && Mathf.Abs(rp.z) < 285f) best = 0f;
                    if (rp.x > City.TownR(0) - 8f && rp.x < City.TownR(3) + 8f && rp.z > City.TownZ(0) - 8f && rp.z < City.TownZ(3) + 8f) best = 0f;
                    worst = Mathf.Max(worst, best);
                }
                L("GPS " + gn[q] + ": nokta=" + Gps.route.Count + " uzunluk=" + Gps.total.ToString("0") + "m yoldan en uzak nokta=" + worst.ToString("0.0") + "m ipucu=" + Gps.hint);
                g.SetState(GameState.Map);
                yield return W(0.8f);
                yield return Shot("dunya_4" + (5 + q) + "_gps_" + gn[q]);
                g.SetState(GameState.Playing);
            }
            g.hasWaypoint = false;
            // haritalar
            g.SetState(GameState.Map);
            yield return W(0.8f);
            yield return Shot("dunya_40_harita");
            g.SetState(GameState.Playing);
            PutCar(v, mp[mp.Count / 5], mp[mp.Count / 5 + 3] - mp[mp.Count / 5]);
            yield return W(1f);
            yield return Shot("dunya_41_minimap_dag");
            // telefonla tamirci
            v.health = 250f;
            v.engineOn = false;
            g.money = Mathf.Max(g.money, 10000);
            Hud.phonePage = 8;
            g.SetState(GameState.Phone);
            yield return W(0.8f);
            yield return Shot("dunya_50_tamirci_telefon");
            int m0 = g.money;
            string res = Shops.I.PhoneRepair();
            L("telefon tamir: sonuc=" + (res ?? "tamam") + " para " + m0 + " -> " + g.money + " can=" + v.health + " motor=" + v.engineOn);
            yield return W(0.5f);
            yield return Shot("dunya_51_tamir_sonrasi");
            yield return DagTest(v);
            if (g.inCar && g.car != null) v = g.car;
            yield return KayitTest(v);
            if (g.inCar && g.car != null) v = g.car;
            yield return DriftTest(v);
            yield return YeniTest(v);
            L("dunya testi bitti");
        }

        /// <summary>Her araba icin her spoyler: yandan (arka yari) ve arkadan-ustten fotograf + olcum satiri.</summary>
        IEnumerator SpoilerTest()
        {
            Game g = Game.I;
            yield return W(4f);
            if (Story.I != null) Story.I.FinishAll();
            Vector3 basePos = g.PlayerPos + Vector3.up * 70f;
            Hud.hideAll = true;   // HUD gizli
            float fov0 = g.cam.fieldOfView;
            List<CarDef> all = new List<CarDef>(CarLib.Heroes);
            all.AddRange(CarLib.Civil);
            L("spoyler testi: " + all.Count + " araba x " + (CarMods.SpoilerKeys.Length - 1) + " spoyler");
            for (int i = 0; i < all.Count; i++)
            {
                CarDef d = all[i];
                Vehicle v = CarLib.Spawn(d, basePos, 0f);
                v.rb.isKinematic = true;
                v.transform.position = basePos;
                v.transform.rotation = Quaternion.identity;
                Population.I.Release(v);
                yield return W(0.3f);
                CarMods.Geo geo = CarMods.Measure(v);
                L("araba " + d.model + ": uzunluk=" + geo.length.ToString("0.00") + " gen=" + geo.width.ToString("0.00") + " guverte z=" + geo.deckZ.ToString("0.00") + " gen=" + geo.deckW.ToString("0.00") + " bagaj y=" + geo.trunkY.ToString("0.00") + " minZ=" + geo.minZ.ToString("0.00") + " maxY=" + geo.maxY.ToString("0.00"));
                if (CarMods.NoSpoiler(d.model)) { Destroy(v.gameObject); yield return null; continue; }
                for (int k = 0; k <= CarMods.SpoilerKeys.Length - 1; k++)
                {
                    CarMods.Apply(v, new ModData { paint = 3, spoiler = k, spoilerMat = 2 });
                    yield return W(0.15f);
                    Transform vt = v.transform;
                    float hgt = geo.maxY - geo.minY;
                    Vector3 rear = vt.TransformPoint(new Vector3(0f, geo.minY + hgt * 0.75f, geo.minZ + geo.length * 0.22f));
                    float camD = Mathf.Max(7.5f, hgt * 5.2f);
                    g.cam.fieldOfView = 22f;
                    Cam(rear + vt.right * camD + Vector3.up * 0.15f, rear + Vector3.up * 0.1f);
                    yield return W(0.12f);
                    yield return Shot("sp_" + d.model + "_" + k + "_yan");
                    g.cam.fieldOfView = 30f;
                    Cam(rear - vt.forward * (4.2f + hgt * 1.2f) + vt.right * 1.6f + Vector3.up * (1.6f + hgt * 0.6f), rear + Vector3.up * 0.1f);
                    yield return W(0.12f);
                    yield return Shot("sp_" + d.model + "_" + k + "_arka");
                    if (k > 0) SpoilerReport(v, geo, d.model, k);
                }
                g.cam.fieldOfView = fov0;
                Destroy(v.gameObject);
                yield return null;
            }
            Hud.hideAll = false;
            L("spoyler testi bitti");
        }

        /// <summary>Marka logosu kontrolu: her araba (ve ozel kiti) tam onden ve tam arkadan yakin fotograf.</summary>
        /// <summary>54 yeni ozelligin ekran goruntusu turu (sesli arama haric).</summary>
        IEnumerator NewFeatureTest()
        {
            Game g = Game.I;
            int errs = 0;
            Application.logMessageReceived += (c, st, tp) => { if (tp == LogType.Exception || tp == LogType.Error) { errs++; if (errs < 40) L("HATA: " + c + " | " + (st.Length > 300 ? st.Substring(0, 300) : st)); } };
            Ayarlar.epiAsked = true;
            yield return W(3f);
            yield return Shot("n01_ana_menu");
            Hud.menuPage = 6; yield return W(0.6f); yield return Shot("n02_bolumler");
            Hud.menuPage = 7; yield return W(0.6f); yield return Shot("n03_garaj");
            Hud.menuPage = 0;
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            // telefon
            Hud.phonePage = 0; g.SetState(GameState.Phone); yield return W(0.6f); yield return Shot("n04_telefon");
            int[] pages = { 14, 15, 21, 22, 23, 10, 11, 12, 13, 18 };
            foreach (int pg in pages) { Hud.phonePage = pg; yield return W(0.4f); yield return Shot("n05_tel_" + pg); }
            Bildirim.Push("mesaj", "Test", "Bildirim perdesi denemesi", 12);
            Hud.phonePage = 0; yield return W(0.3f);
            g.SetState(GameState.Playing); yield return W(0.5f); yield return Shot("n06_bildirim_afis");
            // ehliyet kursu + yikama islevsel test
            g.player.Teleport(Atolye.KursC + new Vector3(3f, 0.5f, 0f), 0f); yield return W(1.5f);
            string kr = Atolye.I.StartKurs();
            L("kurs: baslat=" + (kr ?? "ok") + " stage=" + Atolye.I.kursStage + " inCar=" + g.inCar);
            yield return W(1.5f);
            L("kurs: 1.5sn sonra stage=" + Atolye.I.kursStage + " inCar=" + g.inCar + " poz=" + g.PlayerPos);
            yield return Shot("n20_kurs");
            if (g.inCar) g.ExitCar(true);
            yield return W(0.5f);
            {
                Vector3 sp2 = City.WashIn - Vector3.forward * 10f;
                Vehicle wc = CarLib.Spawn(CarLib.Civil[0], sp2 + Vector3.up * 0.5f, 0f);
                if (g.inCar) g.ExitCar(true);
                g.EnterCar(wc); yield return W(1f);
                wc.dirt = 1f;
                Mekanlar.I.TestWash();
                L("yikama: basladi dirt=" + wc.dirt.ToString("0.00"));
                yield return W(2f); yield return Shot("n21_yikama_ici");
                yield return W(4.5f);
                L("yikama: bitti washing=" + Mekanlar.I.Washing + " dirt=" + wc.dirt.ToString("0.00") + " poz=" + g.PlayerPos);
                yield return Shot("n22_yikama_sonra");
                g.ExitCar(true); Destroy(wc.gameObject);
            }
            // ---- 90 yeni ozellik
            {
                YeniHarita yh = YeniHarita.I;
                if (yh != null && !yh.built) yh.Build();
                L("yeni harita: " + (yh != null ? yh.pois.Count : -1) + " nokta");
                if (yh != null)
                {
                    System.Collections.Generic.Dictionary<string, int> cnt = new System.Collections.Generic.Dictionary<string, int>();
                    foreach (YeniHarita.Poi po in yh.pois) { string k = po.kind.ToString(); int c0; cnt.TryGetValue(k, out c0); cnt[k] = c0 + 1; }
                    string sl = ""; foreach (var kv in cnt) sl += kv.Key + "=" + kv.Value + " ";
                    L("yeni harita turleri: " + sl);
                }
                for (int t = 0; t < 3; t++) { Hud.yTab = t; Hud.phonePage = 24; g.SetState(GameState.Phone); yield return W(0.6f); yield return Shot("n40_yenilik_" + t); }
                g.SetState(GameState.Playing);
                Yeni.SetFlag("panel", true); Yeni.SetFlag("yakit", true); Yeni.SetFlag("isinma", true);
                Vehicle yc = CarLib.Spawn(CarLib.Civil[0], g.PlayerPos + Vector3.up * 0.5f + Vector3.forward * 6f, 0f);
                if (g.inCar) g.ExitCar(true);
                g.EnterCar(yc); yield return W(1f);
                YeniMekanik.I.ToggleCruise(); YeniMekanik.I.CycleLimit(); YeniMekanik.I.Hop(); yield return W(0.5f);
                YeniMekanik.I.SlowMo(); yield return W(1f); YeniMekanik.I.Flip(); YeniMekanik.I.OnDrift(500f); YeniMekanik.I.OnDrift(800f);
                yield return Shot("n41_yeni_panel");
                YeniMekanik.I.Cinematic(); yield return W(2f); yield return Shot("n42_sinematik"); yield return W(6.5f);
                Yeni.SetFlag("panel", false); Yeni.SetFlag("yakit", false); Yeni.SetFlag("isinma", false);
                YeniMekanik.I.CycleLimit(); YeniMekanik.I.CycleLimit(); YeniMekanik.I.CycleLimit(); YeniMekanik.I.CycleLimit();
                if (yh != null)
                {
                    YeniHarita.K[] look = { YeniHarita.K.Benzin, YeniHarita.K.Dolap, YeniHarita.K.Harf, YeniHarita.K.Fener, YeniHarita.K.MegaRampa, YeniHarita.K.Turbin, YeniHarita.K.Durak, YeniHarita.K.Drift };
                    foreach (YeniHarita.K k in look)
                    {
                        System.Collections.Generic.List<YeniHarita.Poi> l = yh.Of(k);
                        if (l.Count == 0) { L("yeni harita YOK: " + k); continue; }
                        YeniHarita.Poi po = l[0];
                        Yeni.Teleport(po.pos - Quaternion.Euler(0, po.yaw, 0) * Vector3.forward * (po.radius + 14f), po.yaw);
                        yield return W(1.2f);
                        g.rig.manual = true;
                        g.cam.transform.position = po.pos + new Vector3(0f, 14f + po.radius, -22f - po.radius);
                        g.cam.transform.LookAt(po.pos + Vector3.up * 3f);
                        yield return W(0.5f); yield return Shot("n43_poi_" + k);
                        g.rig.manual = false;
                        if (k == YeniHarita.K.Benzin) { yh.Act(po); L("benzin act ok, yakit=" + YeniMekanik.I.fuel); }
                        if (k == YeniHarita.K.Durak) { yh.Act(po); yield return W(0.5f); L("durak act: poz=" + g.PlayerPos); }
                    }
                    YeniHarita.Poi sp0 = yh.Of(YeniHarita.K.Sprint).Count > 0 ? yh.Of(YeniHarita.K.Sprint)[0] : null;
                    if (sp0 != null)
                    {
                        if (!g.inCar) { Vehicle c2 = CarLib.Spawn(CarLib.Civil[0], g.PlayerPos + Vector3.up * 0.5f, 0f); g.EnterCar(c2); yield return W(0.5f); }
                        Yeni.Teleport(sp0.pos, 0f); yield return W(0.8f);
                        yh.Act(sp0); yield return W(1f); yield return Shot("n44_sprint"); yh.StopSprint();
                    }
                    yh.StartTreasure(); L("hazine: " + yh.TreasureHint()); yh.treasureOn = false;
                }
                // online mesaj islemcisi (oda olmadan, sahte mesajlarla)
                YeniOnline yo = YeniOnline.I;
                string[] ts = { "y_emote", "y_zar", "y_yazi", "y_takim", "y_stat", "y_duyuru", "y_kural", "y_bulus", "y_sonuc", "y_ses", "y_begen", "y_ping", "y_topla", "y_cagir", "y_hediye" };
                foreach (string tt in ts) yo.TestMsg(new ZMsg { t = tt, a = "test", b = "1|2|3|1|0", n = 1, from = "testpid", name = "Testci" });
                yo.TestMsg(new ZMsg { t = "y_duel", a = "basla", n = 4, from = "testpid", name = "Testci" });
                yo.TestMsg(new ZMsg { t = "y_bayrak", a = "yeni", b = "10;0;10", n = 1, from = "testpid", name = "Testci" });
                yo.TestMsg(new ZMsg { t = "y_pot", a = "basla", from = "testpid", name = "Testci" });
                yo.TestMsg(new ZMsg { t = "y_oy", a = "sonuc", n = 1, from = "testpid", name = "Testci" });
                yield return W(0.5f);
                L("online test: duel=" + yo.duel + " bayrak=" + yo.flagOn + " pot=" + yo.potOn + " sonuc=" + yo.lastResult);
                Gece.forceMin = -1; yo.duel = 0; yo.flagOn = false; yo.potOn = false;
                if (g.inCar) g.ExitCar(true);
            }
            // sesli arama altyapisi: Vivox girisi (mikrofon/arama yok, sadece baslatma)
            Sesli.Prepare(); yield return W(12f);
            L("vivox: hata='" + Sesli.error + "'");
            // ic kamera + direksiyon
            for (int ic = 0; ic < 3; ic++)
            {
                string[] cn = { "sedan", "suv", "coupe" };
                int idx = ic == 0 ? 0 : (ic == 1 ? Mathf.Min(3, CarLib.Civil.Length - 1) : Mathf.Min(6, CarLib.Civil.Length - 1));
                Vehicle ci = CarLib.Spawn(CarLib.Civil[idx], g.PlayerPos + Vector3.up * 0.5f + Vector3.forward * 6f, 0f);
                if (g.inCar) g.ExitCar(true);
                g.EnterCar(ci); yield return W(1f);
                CameraRig.inside = true; yield return W(1.2f); yield return Shot("n30_ic_" + cn[ic] + "_duz");
                ci.steer = 1f; yield return W(0.6f); ci.steer = 1f; yield return Shot("n30_ic_" + cn[ic] + "_sag");
                CameraRig.inside = false; yield return W(0.8f);
                g.ExitCar(true); Destroy(ci.gameObject);
            }
            // harita
            g.SetState(GameState.Map); yield return W(0.6f); yield return Shot("n07_harita"); g.SetState(GameState.Playing);
            // mekanlar
            Vector3[] spots = { City.IslandC + new Vector3(0, 60, -200), City.BeachC + new Vector3(-60, 25, 0), City.GarageC + new Vector3(50, 35, 50), City.MeetC + new Vector3(0, 40, -60), City.CinemaC + new Vector3(-90, 20, 0), City.ThruC + new Vector3(60, 25, 50), City.WashC + new Vector3(40, 20, -40), Atolye.DynoC + new Vector3(30, 15, -30), Akrobasi.C + new Vector3(0, 60, -150), City.FerryMain + new Vector3(-40, 30, -40) };
            Vector3[] looks = { City.IslandC, City.BeachC, City.GarageC, City.MeetC, City.CinemaScreen, City.ThruC, City.WashC, Atolye.DynoC, Akrobasi.C, City.FerryMain + new Vector3(80, 0, 0) };
            string[] names = { "ada", "plaj", "otopark", "bulusma", "sinema", "burger", "yikama", "dyno", "akrobasi", "feribot" };
            Hud.hideAll = true;
            for (int i = 0; i < spots.Length; i++)
            {
                g.player.Teleport(looks[i] + Vector3.up * 0.5f, 0f);
                yield return W(1.2f);
                Cam(spots[i], looks[i]);
                yield return W(0.4f);
                yield return Shot("n08_" + names[i]);
            }
            Hud.hideAll = false;
            // gece + yagmur + sis
            g.player.Teleport(new Vector3(City.BC(3) - 3f, City.CURB + 0.1f, City.BC(3) - 30.5f), 90f);
            yield return W(1f);
            Gece.forceMin = 23 * 60; yield return W(2.5f); g.rig.SnapBehind(); yield return W(0.5f); yield return Shot("n09_gece");
            Gece.forceMin = 13 * 60; Hava.forceState = 2; yield return W(2.5f); yield return Shot("n10_yagmur");
            Hava.forceState = 3; yield return W(2.5f); yield return Shot("n11_sis");
            Hava.forceState = 0; yield return W(1.5f);
            // araclar
            foreach (CarDef d in OzelArac.All)
            {
                Vector3 sp; float yaw;
                if (!Roads.FreeLaneSpot(g.PlayerPos + Vector3.forward * 20f, 100f, Vector3.zero, out sp, out yaw)) continue;
                Vehicle v = CarLib.Spawn(d, sp, yaw);
                if (g.inCar) g.ExitCar(true);
                g.EnterCar(v);
                Hud.gas = true; Hud.steer = 0.4f;
                for (int k = 0; k < 40; k++) { Hud.gas = true; Hud.steer = 0.4f; yield return null; }
                yield return W(1.5f);
                yield return Shot("n12_arac_" + d.model);
                L(d.model + " hiz=" + v.Speed.ToString("0.0") + " egim=" + Vector3.Angle(v.transform.up, Vector3.up).ToString("0"));
                g.ExitCar(true);
                Destroy(v.gameObject);
            }
            // gosterge temalari
            Vehicle tc = CarLib.Spawn(CarLib.Starter, g.PlayerPos + Vector3.forward * 6f, 0f);
            g.EnterCar(tc);
            for (int i = 0; i < 5; i++) { Ayarlar.gauge = i; yield return W(0.3f); yield return Shot("n13_gosterge_" + i); }
            Ayarlar.gauge = 0;
            // meslek
            g.ExitCar(true);
            string jr = Isler.I.Start_(Isler.Job.Taksi);
            L("taksi isi: " + (jr ?? "basladi"));
            yield return W(2f); yield return Shot("n14_taksi_isi");
            Isler.I.Quit();
            // bolum
            yield return W(1f);
            string br = Bolumler.I.Begin(0, 0);
            L("bolum: " + (br ?? "basladi"));
            yield return W(2.5f); yield return Shot("n15_bolum_park");
            Bolumler.I.Quit();
            for (int cc = 0; cc < Bolumler.Cats.Length; cc++) for (int ll = 0; ll < Bolumler.Counts[cc]; ll++) PlayerPrefs.SetInt("bolum_" + cc + "_" + ll, 1);
            int[][] pick = { new[] { 0, 1 }, new[] { 0, 2 }, new[] { 0, 3 }, new[] { 0, 8 }, new[] { 1, 2 }, new[] { 2, 1 }, new[] { 4, 2 }, new[] { 6, 1 } };
            foreach (int[] pk in pick)
            {
                string r2 = Bolumler.I.Begin(pk[0], pk[1]);
                L("bolum " + pk[0] + "-" + pk[1] + ": " + (r2 ?? "basladi") + " arac=" + (g.car != null ? g.car.def.model : "-"));
                yield return W(2.5f); yield return Shot("n18_bolum_" + pk[0] + "_" + pk[1]);
                Bolumler.I.Quit();
            }
            for (int cc = 0; cc < Bolumler.Cats.Length; cc++) for (int ll = 0; ll < Bolumler.Counts[cc]; ll++) PlayerPrefs.DeleteKey("bolum_" + cc + "_" + ll);
            // ayarlar
            g.SetState(GameState.Paused); Hud.menuPage = 1;
            for (int i = 0; i < 5; i++) { Hud.setTab = i; yield return W(0.4f); yield return Shot("n16_ayar_" + i); }
            Hud.menuPage = 0; g.SetState(GameState.Playing);
            // galerici
            yield return W(1f);
            string gr = Galerici.I.Enter();
            L("galerici: " + (gr ?? "acildi"));
            yield return W(1.5f); yield return Shot("n17_galerici");
            Galerici.I.DebugSeed();
            yield return W(5f);
            Vector3 GO = GaleriDunya.O;
            Hud.hideAll = false;
            yield return Shot("n17_galeri_yuruyus");
            Hud.hideAll = true;
            Cam(GO + new Vector3(0f, 9f, -38f), GO + new Vector3(0f, 2.5f, 15f)); yield return W(0.6f); yield return Shot("n17_galeri_vitrin");
            Cam(GO + new Vector3(-30f, 6f, -30f), GO + new Vector3(40f, 2f, -4f)); yield return W(0.4f); yield return Shot("n17_galeri_ofis");
            Cam(GO + new Vector3(118f, 9f, -40f), GO + new Vector3(150f, 1.5f, 0f)); yield return W(0.6f); yield return Shot("n17_galeri_pazar");
            Cam(GO + new Vector3(-44f, 8f, -30f), GO + new Vector3(-44f, 1f, -12f)); yield return W(0.4f); yield return Shot("n17_galeri_yikama");
            g.rig.manual = false; Hud.hideAll = false;
            g.player.Teleport(GaleriDunya.Stall(2) + new Vector3(0f, 0.5f, -6.5f), 0f);
            yield return W(1.5f);
            Galerici.I.DebugMini(1); yield return W(0.6f); yield return Shot("n17_galeri_arabamenu");
            Galerici.I.DebugMini(0);
            g.player.Teleport(GaleriDunya.MarketSpot(0) + new Vector3(-6f, 0.5f, 0f), 90f);
            yield return W(1.5f);
            Galerici.I.DebugMini(3); yield return W(0.6f); yield return Shot("n17_galeri_ilan");
            Galerici.I.DebugMini(0);
            L("galerici: musteri=" + Galerici.I.DebugCustomers() + " stok=" + Galerici.I.d.stock.Count);
            L("yeni ozellik testi bitti, hata sayisi: " + errs);
        }

        IEnumerator LogoTest()
        {
            Game g = Game.I;
            yield return W(4f);
            if (Story.I != null) Story.I.FinishAll();
            Hud.hideAll = true;
            Vector3 basePos = g.PlayerPos + Vector3.up * 70f;
            float fov0 = g.cam.fieldOfView;
            List<CarDef> all = new List<CarDef>(CarLib.Heroes);
            all.AddRange(CarLib.Civil);
            all.AddRange(CarLib.PoliceCars);
            all.Add(CarLib.Taxi); all.Add(CarLib.Bus);
            HashSet<string> done = new HashSet<string>();
            foreach (CarDef d in all)
            {
                if (d == null || !done.Add(d.model)) continue;
                Vehicle v = CarLib.Spawn(d, basePos, 0f);
                v.rb.isKinematic = true;
                v.transform.position = basePos; v.transform.rotation = Quaternion.identity;
                Population.I.Release(v);
                yield return W(0.3f);
                for (int kit = 0; kit <= 4; kit += 4)
                {
                    if (kit == 4 && !CarMods.HasSpecialKit(d.model)) continue;
                    if (kit == 4) { CarMods.Apply(v, new ModData { kit = 4 }); yield return W(0.25f); }
                    LODGroup lg = v.GetComponent<LODGroup>(); if (lg != null) lg.ForceLOD(0);
                    Transform vt = v.transform;
                    Vector3 c = vt.TransformPoint(new Vector3(0f, 0.6f, v.body.center.z));
                    float LL = v.length;
                    g.cam.fieldOfView = 26f;
                    Cam(c + vt.forward * (LL * 0.5f + 6f) + Vector3.up * 0.5f, c + vt.forward * LL * 0.45f);
                    yield return W(0.12f);
                    yield return Shot("logo_" + d.model + "_" + kit + "_on");
                    Cam(c - vt.forward * (LL * 0.5f + 6f) + Vector3.up * 0.6f, c - vt.forward * LL * 0.45f);
                    yield return W(0.12f);
                    yield return Shot("logo_" + d.model + "_" + kit + "_arka");
                }
                g.cam.fieldOfView = fov0;
                Destroy(v.gameObject);
                yield return null;
            }
            Hud.hideAll = false;
            L("logo testi bitti: " + done.Count + " araba");
        }

        /// <summary>Spor arabalarda body kit + kamber: ondan, yandan, arkadan alcak acili fotograflar.</summary>
        IEnumerator KitTest()
        {
            Game g = Game.I;
            yield return W(4f);
            if (Story.I != null) Story.I.FinishAll();
            Hud.hideAll = true;
            Vector3 basePos = g.PlayerPos + Vector3.up * 70f;
            float fov0 = g.cam.fieldOfView;
            List<CarDef> all = new List<CarDef>(CarLib.Heroes);
            all.AddRange(CarLib.Civil);
            int[][] combos = { new[] { 0, 0 }, new[] { 3, 0 }, new[] { 4, 0 }, new[] { 4, 3 } };
            foreach (CarDef d in all)
            {
                if (CarMods.NoKit(d.model)) continue;
                Vehicle v = CarLib.Spawn(d, basePos, 0f);
                v.rb.isKinematic = true;
                v.transform.position = basePos; v.transform.rotation = Quaternion.identity;
                Population.I.Release(v);
                yield return W(0.3f);
                foreach (int[] cb in combos)
                {
                    if (cb[0] == 4 && !CarMods.HasSpecialKit(d.model)) continue;
                    CarMods.Apply(v, new ModData { paint = 3, kit = cb[0], camber = cb[1], rim = cb[1] > 0 ? 2 : 0, spoiler = 2 });
                    L("kit " + d.model + " k" + cb[0] + " gorunen=" + v.VisualModel + " teker0=" + v.wheelPos[0] + " uzunluk=" + v.length.ToString("0.00"));
                    yield return W(0.25f);
                    Transform vt = v.transform;
                    Vector3 c = vt.TransformPoint(new Vector3(0f, 0.45f, v.body.center.z));
                    float LL = v.length;
                    g.cam.fieldOfView = 30f;
                    Cam(c + vt.forward * (LL * 0.75f + 1.8f) - vt.right * (LL * 0.45f + 1.2f) + Vector3.up * 0.35f, c + vt.forward * LL * 0.2f);
                    yield return W(0.12f);
                    string tag = cb[0] + (cb[1] > 0 ? "c" : "");
                    yield return Shot("kit_" + d.model + "_" + tag + "_on");
                    Cam(c + vt.right * (LL * 1.25f + 1.5f) + Vector3.up * 0.15f, c);
                    yield return W(0.12f);
                    yield return Shot("kit_" + d.model + "_" + tag + "_yan");
                    Cam(c - vt.forward * (LL * 0.5f + 3.2f) + Vector3.up * 0.25f, c - vt.forward * LL * 0.3f);
                    yield return W(0.12f);
                    yield return Shot("kit_" + d.model + "_" + tag + "_arka");
                    Cam(c + vt.forward * (LL * 0.5f + 3.6f) + Vector3.up * 0.05f, c + Vector3.down * 0.1f);
                    yield return W(0.12f);
                    yield return Shot("kit_" + d.model + "_" + tag + "_kamber");
                }
                g.cam.fieldOfView = fov0;
                Destroy(v.gameObject);
                yield return null;
            }
            Hud.hideAll = false;
            L("kit testi bitti");
        }

        void SpoilerReport(Vehicle v, CarMods.Geo geo, string model, int k)
        {
            Transform sp = v.transform.Find("spoyler");
            if (sp == null) { foreach (Transform t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "spoyler") { sp = t; break; } }
            if (sp == null) { L("  sp " + model + " " + k + ": YOK"); return; }
            Bounds b = new Bounds(); bool first = true;
            foreach (MeshRenderer r in sp.GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 cp = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 lp = v.transform.InverseTransformPoint(r.transform.TransformPoint(cp));
                    if (first) { b = new Bounds(lp, Vector3.zero); first = false; } else b.Encapsulate(lp);
                }
            }
            // govdenin spoyler kutusu icine giren noktalari (alt 4 cm haric): gomulme olcusu
            int inside = 0;
            if (geo.rear != null)
                foreach (Vector3 p in geo.rear)
                    if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y > b.min.y + 0.04f && p.y < b.max.y) inside++;
            L("  sp " + model + " " + CarMods.SpoilerKeys[k] + ": x=" + b.min.x.ToString("0.00") + ".." + b.max.x.ToString("0.00") + " y=" + b.min.y.ToString("0.00") + ".." + b.max.y.ToString("0.00") + " z=" + b.min.z.ToString("0.00") + ".." + b.max.z.ToString("0.00")
              + " | " + ModRig.LastFit + " | arkataşma=" + (geo.minZ - b.min.z).ToString("0.00") + " yanTasma=" + (b.max.x - geo.width * 0.5f).ToString("0.00") + " tavanUstu=" + (b.max.y - geo.maxY).ToString("0.00") + " gomulen=" + inside);
        }

        void Cam(Vector3 pos, Vector3 look)
        {
            Game g = Game.I;
            g.rig.manual = true;
            g.cam.transform.position = pos;
            g.cam.transform.rotation = Quaternion.LookRotation(look - pos);
        }

        void Diag(string tag, Transform root)
        {
            if (root == null) { L(tag + ": YOK"); return; }
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
            L(tag + ": " + root.name + " aktif=" + root.gameObject.activeInHierarchy + " pos=" + root.position + " olcek=" + root.lossyScale + " renderer=" + rs.Length);
            foreach (Renderer r in rs)
            {
                string extra = "";
                SkinnedMeshRenderer sk = r as SkinnedMeshRenderer;
                if (sk != null) extra = " mesh=" + (sk.sharedMesh != null ? sk.sharedMesh.name + "/" + sk.sharedMesh.vertexCount : "null") + " kemik=" + (sk.bones != null ? sk.bones.Length : 0) + " root=" + (sk.rootBone != null ? sk.rootBone.name : "null");
                L("   " + r.name + " en=" + r.enabled + " gor=" + r.isVisible + " bounds=" + r.bounds.center + "/" + r.bounds.size + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.name + ":" + r.sharedMaterial.shader.name : "null") + extra);
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "CharacterArmature") L("   iskelet: yerel olcek=" + t.localScale + " dunya olcek=" + t.lossyScale + " rot=" + t.localEulerAngles);
            foreach (SkinnedMeshRenderer sk in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh bm = new Mesh();
                sk.BakeMesh(bm);
                Bounds bb = bm.bounds;
                L("   bake " + sk.name + ": merkez=" + sk.transform.TransformPoint(bb.center) + " boyut=" + bb.size + " sk.olcek=" + sk.transform.lossyScale);
                Destroy(bm);
                break;
            }
            Animation an = root.GetComponentInChildren<Animation>();
            if (an != null)
            {
                string clips = "";
                foreach (AnimationState s in an) clips += s.name + (an.IsPlaying(s.name) ? "*" : "") + " ";
                L("   anim: " + clips);
            }
        }

        IEnumerator Run()
        {
            Game g = Game.I;
            while (!g.Loaded) yield return null;
            if (spoilerOnly) { yield return SpoilerTest(); Application.Quit(); yield break; }
            if (kitOnly) { yield return KitTest(); Application.Quit(); yield break; }
            if (logoOnly) { yield return LogoTest(); Application.Quit(); yield break; }
            if (newOnly) { yield return NewFeatureTest(); Application.Quit(); yield break; }
            if (modOnly) { yield return Modifiye(); Application.Quit(); yield break; }
            if (ceyoOnly) { yield return CeyoFizikTest(); Application.Quit(); yield break; }
            if (gorOnly) { yield return GorunumTest(); Application.Quit(); yield break; }
            if (mapOnly) { yield return HaritaTest(); Application.Quit(); yield break; }
            if (hyOnly) { yield return HaritaYapTest(); Application.Quit(); yield break; }
            if (arbOnly) { yield return ArabalarTest(); Application.Quit(); yield break; }
            if (kayitOnly) { yield return KayitDuzenTest(); Application.Quit(); yield break; }
            if (worldOnly) { yield return WorldTest(); Application.Quit(); yield break; }
            if (pcOnly) { yield return PcTest(); Application.Quit(); yield break; }
            if (perfOnly) { yield return PerfTest(); Application.Quit(); yield break; }
            if (rekOnly) { yield return ReklamCekimi(); Application.Quit(); yield break; }
            if (kalOnly) { yield return KaliteTest(); Application.Quit(); yield break; }
            L("tur basladi " + Screen.width + "x" + Screen.height + " gpu=" + SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceVersion);
            yield return W(5f);
            L("insan prefab sayisi: " + Resources.LoadAll<GameObject>("People").Length + "  araba prefab: " + Resources.LoadAll<GameObject>("Cars").Length);
            Diag("oyuncu govde", g.player.body != null ? g.player.body.transform : null);
            L("yaya sayisi: " + Pedestrian.All.Count + "  arac: " + FindObjectsOfType<Vehicle>().Length);
            yield return Shot("01_baslangic");
            Stats("baslangic");

            Transform pt = g.player.transform;
            Cam(pt.position + pt.forward * 3.2f + Vector3.up * 1.5f, pt.position + Vector3.up * 1.0f);
            yield return W(0.5f);
            yield return Shot("02_oyuncu_on");

            // yururken yon kontrolu
            Hud.forceWalk = true;
            yield return W(1.6f);
            Transform bsl = null, bsr = null;
            foreach (Transform t in pt.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Shoulder.L") bsl = t;
                if (t.name == "Shoulder.R") bsr = t;
            }
            if (bsl != null && bsr != null)
            {
                Vector3 bf = Vector3.Cross(bsr.position - bsl.position, Vector3.up);
                bf.y = 0f;
                L("yon: govde ile hareket arasi aci = " + Vector3.SignedAngle(Util.Flat(pt.forward), bf, Vector3.up).ToString("0.0") + " derece (0 olmali)");
            }
            Cam(pt.position + pt.right * 4f + Vector3.up * 1.3f, pt.position + Vector3.up * 1f);
            yield return W(0.15f);
            yield return Shot("02b_yuru_yan");
            Cam(pt.position + Vector3.up * 6f - pt.forward * 0.01f, pt.position);
            yield return W(0.15f);
            yield return Shot("02c_yuru_ust");
            Hud.forceWalk = false;
            g.rig.manual = false;
            g.rig.SnapBehind();
            Hud.forceWalk = true;
            yield return W(1.2f);
            yield return Shot("02d_yuru_arka");
            Hud.forceWalk = false;
            yield return W(0.3f);

            Pedestrian near = null;
            float best = 1e9f;
            foreach (Pedestrian p in Pedestrian.All)
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.transform.position, pt.position);
                if (d < best) { best = d; near = p; }
            }
            if (near != null)
            {
                Diag("yaya", near.transform);
                Transform nt = near.transform;
                Cam(nt.position + nt.forward * 3f + nt.right * 1f + Vector3.up * 1.6f, nt.position + Vector3.up * 0.9f);
                yield return W(0.4f);
                yield return Shot("03_yaya");
            }

            Cam(new Vector3(City.BC(3) - 60f, 70f, City.BC(3) - 90f), new Vector3(City.BC(3), 0f, City.BC(3)));
            yield return W(1f);
            yield return Shot("04_hava");
            Cam(new Vector3(0f, 260f, -330f), new Vector3(0f, 0f, 0f));
            yield return W(1f);
            yield return Shot("05_hava_genis");

            L("bina sayisi: " + g.city.buildingRects.Count + "  model var: " + City.HasProps + "  yaya: " + Pedestrian.All.Count + "  trafik: " + TrafficAI.All.Count);
            Vector3[] streets =
            {
                new Vector3(City.R(3) + 9.5f, 1.7f, City.BC(2)),
                new Vector3(City.R(1) + 2f, 1.7f, City.BC(3) - 25f),
                new Vector3(City.BC(2) - 20f, 1.7f, City.R(1) + 3f),
                new Vector3(City.BC(1) - 30f, 1.7f, City.R(5)),
                new Vector3(City.R(3) - 10f, 1.9f, City.R(3) - 14f),
                new Vector3(-150f, 70f, 10f),
                new Vector3(City.BC(4) - 34f, 1.7f, City.BC(1) + 30f)
            };
            Vector3[] looks =
            {
                new Vector3(City.R(3) + 3f, 2f, City.BC(4)),
                new Vector3(City.BC(0) + 10f, 3f, City.BC(3)),
                new Vector3(City.BC(2) + 10f, 4f, City.BC(0) + 10f),
                new Vector3(City.BC(1) + 20f, 4f, City.BC(4) + 20f),
                new Vector3(City.R(3), 3.5f, City.R(3)),
                new Vector3(-210f, 0f, 110f),
                new Vector3(City.BC(4) - 30f, 1.2f, City.BC(1) + 12f)
            };
            for (int i = 0; i < streets.Length; i++)
            {
                Cam(streets[i], looks[i]);
                yield return W(1.2f);
                yield return Shot("06_sokak_" + i);
                Stats("sokak_" + i);
            }
            g.rig.manual = false;

            // hikaye: Baran'a git
            Story st = Story.I;
            if (st != null && st.npcs.Count > 0)
            {
                Transform bt = st.npcs[0].root;
                Diag("Baran", bt);
                Cam(bt.position + bt.forward * 2.6f + bt.right * 0.8f + Vector3.up * 1.6f, bt.position + Vector3.up * 1.1f);
                yield return W(0.6f);
                yield return Shot("06z_baran");
                g.rig.manual = false;
            }
            if (st != null)
            {
                Vector3 gp = st.giverPos;
                L("verici " + st.giverLetter + " " + gp + " gorunur=" + st.giverVisible);
                g.player.Teleport(gp + new Vector3(-4f, 0.2f, 0f), 90f);
                g.rig.SnapBehind();
                yield return W(1.2f);
                yield return Shot("07_verici");
                g.player.Teleport(gp + new Vector3(-1f, 0.2f, 0f), 90f);
                yield return W(2.5f);
                L("hikaye aktif=" + st.active + " konusma=" + st.talking + " durum=" + g.state);
                yield return Shot("08_diyalog");
                int guard = 0;
                while (st.talking && guard++ < 40) { st.tapNext = true; yield return W(0.3f); }
                yield return W(1f);
                yield return Shot("09_gorev");
            }

            // araba: sehir disindaki duz cimende engelsiz test (kalkis / fren egimi icin)
            Vector3 tpos = new Vector3(City.R(0) + 1.75f, 0.5f, City.BC(1));
            g.player.Teleport(tpos + new Vector3(-10f, 0.2f, 0f), 0f);
            yield return W(0.3f);
            foreach (Vehicle ov in FindObjectsOfType<Vehicle>())
                if (ov != null && Vector3.Distance(ov.transform.position, tpos) < 90f) Destroy(ov.gameObject);
            yield return null;
            Vehicle car = CarLib.Spawn(CarLib.Starter, tpos, 0f);
            L("test arabasi: " + (car != null ? car.def.name : "YOK"));
            yield return W(0.8f);
            best = 0f;
            if (car != null)
            {
                g.player.Teleport(car.transform.position + car.transform.right * -2.5f, car.transform.eulerAngles.y);
                yield return W(0.3f);
                g.EnterCar(car);
                yield return W(1.5f);
                yield return Shot("10_araba");
                drive = true;
                yield return W(0.9f);
                Transform vt = g.car.transform;
                L("kalkis: ivme govde egimi (eksi = burun kalkik) = " + g.car.VisualPitch.ToString("0.0") + " derece");
                Cam(vt.position + vt.right * 6.5f + vt.forward * 1.5f + Vector3.up * 1.1f, vt.position + Vector3.up * 0.7f);
                yield return null;
                yield return Shot("11a_kalkis_yan");
                g.rig.manual = false;
                yield return W(3.1f);
                L("surus hizi: " + g.car.Speed.ToString("0.0") + " m/s  saglik=" + g.car.health + " motor=" + g.car.engineOn);
                yield return Shot("11_surus");
                Stats("surus");
                drive = false;
                braking = true;
                yield return W(0.35f);
                L("fren: govde egimi (arti = burun egik) = " + g.car.VisualPitch.ToString("0.0") + " derece");
                Cam(vt.position + vt.right * 6.5f + vt.forward * 1.5f + Vector3.up * 1.1f, vt.position + Vector3.up * 0.7f);
                yield return null;
                yield return Shot("11c_fren_yan");
                g.rig.manual = false;
                yield return W(1.5f);
                braking = false;

                // carpisma testi: onde yarim ortusen park halinde araba; oyuncu takilmadan siyirip gecmeli, carpilan itilmeli
                Vector3 op = vt.position + vt.forward * 24f + vt.right * 1.2f;
                op.y = 0.5f;
                Vehicle obs = CarLib.Spawn(CarLib.Starter, op, vt.eulerAngles.y);
                if (obs != null)
                {
                    obs.isParked = true;
                    yield return W(0.8f);
                    Vector3 o0 = obs.transform.position, p0 = vt.position;
                    drive = true;
                    float vMax = 0f, tt = 0f, vHit = -1f;
                    while (tt < 4.5f)
                    {
                        tt += Time.deltaTime;
                        vMax = Mathf.Max(vMax, g.car.Speed);
                        if (vHit < 0f && Vector3.Distance(vt.position, obs.transform.position) < 5.2f) vHit = g.car.Speed;
                        yield return null;
                    }
                    drive = false;
                    float passed = Vector3.Dot(vt.position - obs.transform.position, vt.forward);
                    L("carpisma: carpma hizi=" + vHit.ToString("0.0") + " m/s  sonra hiz=" + g.car.Speed.ToString("0.0") + " m/s  (en yuksek " + vMax.ToString("0.0") + ")  oyuncu yol=" + Vector3.Distance(p0, vt.position).ToString("0.0") +
                      " m  carpilan itildi=" + Vector3.Distance(o0, obs.transform.position).ToString("0.0") + " m  gecti=" + (passed > 0f ? "EVET" : "HAYIR") + " (" + passed.ToString("0.0") + " m)  saglik=" + g.car.health.ToString("0"));
                    Cam(vt.position - vt.forward * 9f + Vector3.up * 3.5f, obs.transform.position + Vector3.up * 0.6f);
                    yield return null;
                    yield return Shot("11d_carpisma");
                    g.rig.manual = false;
                    braking = true;
                    yield return W(1f);
                    braking = false;
                }
            }

            // yaris yapay zekasi: rota boyunca 30 sn, kac kontrol noktasi gecildi / takilma
            {
                List<Vector3> rc = Missions.RaceRoute(2, 1, 0, 8, new System.Random(7));
                Vector3 rst = City.Node(2, 1) + City.Dir(0) * 14f + City.RightOf(0) * 1.75f;
                rst.y = 0.5f;
                Vehicle rv = CarLib.Spawn(CarLib.Find("g_dominator_gtx"), rst, Mathf.Atan2(City.Dir(0).x, City.Dir(0).z) * Mathf.Rad2Deg);
                rv.isParked = false; rv.handbrake = 0f; rv.brake = 0f;
                RaceAI ai = rv.gameObject.AddComponent<RaceAI>();
                ai.Begin(rc, 0.79f);
                ai.go = true;
                Missions.I.raceCps = rc; Missions.I.raceIdx = 0; Missions.I.SetTarget(rc[0], 7f);
                float t0 = 0f, maxSp = 0f, slowT = 0f;
                while (t0 < 30f && !ai.finished && rv != null)
                {
                    t0 += Time.deltaTime; maxSp = Mathf.Max(maxSp, rv.Speed);
                    if (rv.Speed < 1.5f) slowT += Time.deltaTime;
                    Missions.I.raceIdx = Mathf.Min(ai.next, rc.Count - 1);
                    yield return null;
                }
                if (rv == null) { L("yaris AI: araba silindi"); yield break; }
                L("yaris AI: " + ai.next + "/" + rc.Count + " kontrol noktasi, " + t0.ToString("0.0") + " sn, en yuksek " + (maxSp * 3.6f).ToString("0") + " km/h, durma suresi " + slowT.ToString("0.0") + " sn, saglik " + rv.health.ToString("0") + (ai.finished ? " BITIRDI" : ""));
                Cam(rv.transform.position - rv.transform.forward * 10f + Vector3.up * 4f, rv.transform.position + Vector3.up);
                yield return W(0.3f);
                yield return Shot("25_yaris_ai");
                g.rig.manual = false;
                g.SetState(GameState.Map);
                yield return W(0.4f);
                yield return Shot("26_yaris_harita");
                g.SetState(GameState.Playing);
                Missions.I.raceCps = null; Missions.I.ClearTarget();
                Destroy(rv.gameObject);
            }

            // telefon: menu goruntuleri, cekici ile araba cagirma, taksi yolculugu
            {
                Hud.phonePage = 1; g.SetState(GameState.Phone);
                yield return W(0.4f);
                yield return Shot("20_telefon_taksi");
                Hud.phonePage = 2;
                yield return W(0.3f);
                yield return Shot("21_telefon_cekici");
                g.SetState(GameState.Playing);
                yield return W(0.3f);
                string cr = Shops.I.CallCar(CarLib.Find("g_stanier"));
                L("cekici: sonuc=" + (cr ?? "tamam"));
                yield return W(1.5f);
                Vehicle called = null;
                foreach (Vehicle cv in FindObjectsOfType<Vehicle>())
                    if (cv != null && cv.def != null && cv.def.model == "g_stanier" && !cv.isPlayer && Vector3.Distance(cv.transform.position, g.PlayerPos) < 70f) called = cv;
                if (called != null)
                {
                    L("cekici: araba " + Vector3.Distance(called.transform.position, g.PlayerPos).ToString("0.0") + " m uzakta, yolda=" + City.OnRoad(called.transform.position));
                    Cam(called.transform.position + new Vector3(8f, 3f, -8f), called.transform.position + Vector3.up * 0.8f);
                    yield return W(0.4f);
                    yield return Shot("22_cekici_araba");
                    g.rig.manual = false;
                }
                else L("cekici: araba bulunamadi");
                Vector3 td = Shops.I.pos[3];
                string tr = g.StartTaxi(td, "TEST");
                L("taksi: sonuc=" + (tr ?? "basladi") + " durum=" + g.state);
                yield return W(0.5f);
                yield return Shot("23_taksi_kararma");
                yield return W(7f);
                L("taksi: bitti durum=" + g.state + " hedefe uzaklik=" + Util.FlatDist(g.PlayerPos, td).ToString("0.0") + " m  arabada=" + g.inCar);
                yield return Shot("24_taksi_varis");
            }

            g.waypoint = City.Node(6, 6) + new Vector3(3f, 0f, -30f);
            g.hasWaypoint = true;
            yield return W(1.5f);
            L("gps aktif=" + Gps.active + " nokta=" + Gps.route.Count + " ipucu=" + Gps.hint + " toplam=" + Gps.total);
            yield return Shot("12_gps");
            g.SetState(GameState.Map);
            yield return W(1f);
            yield return Shot("13_harita");
            g.SetState(GameState.Playing);

            if (Shops.I != null && Shops.I.pos.Count > 0)
            {
                Shops.I.open = 0;
                g.SetState(GameState.Shop);
                yield return W(1f);
                yield return Shot("14_galeri");
                Shops.I.Close();
            }
            // araba galerisi: tum modeller yan yana (hatali model var mi?)
            {
                System.Collections.Generic.List<CarDef> defs = new System.Collections.Generic.List<CarDef>();
                System.Collections.Generic.HashSet<string> seenM = new System.Collections.Generic.HashSet<string>();
                foreach (CarDef[] arr in new[] { CarLib.Heroes, CarLib.Civil, CarLib.PoliceCars, new[] { CarLib.Bus, CarLib.Taxi } })
                    foreach (CarDef d in arr) if (d != null && seenM.Add(d.model)) defs.Add(d);
                float gx = 430f, gz0 = -250f, step = 9.5f;
                System.Collections.Generic.List<Vehicle> gal = new System.Collections.Generic.List<Vehicle>();
                for (int i = 0; i < defs.Count; i++)
                {
                    Vehicle v = CarLib.Spawn(defs[i], new Vector3(gx, 0.6f, gz0 + i * step), 90f);
                    v.isParked = true; v.handbrake = 1f; v.brake = 1f;
                    gal.Add(v);
                }
                yield return W(2.5f);
                for (int i = 0; i < gal.Count; i++)
                {
                    Vehicle v = gal[i];
                    int wn = 0;
                    foreach (Transform w in v.wheels) if (w != null) wn++;
                    LODGroup lg = v.GetComponent<LODGroup>();
                    L("galeri " + i + ": " + defs[i].model + " (" + defs[i].name + ") teker=" + wn + " govde=" + v.body.size + " egim=" + v.transform.eulerAngles + " yer=" + v.transform.position.y.ToString("0.00") + " lod=" + (lg != null ? lg.lodCount.ToString() : "yok"));
                }
                int per = 5;
                for (int gi = 0; gi * per < gal.Count; gi++)
                {
                    float zc = gz0 + (gi * per + Mathf.Min(per, gal.Count - gi * per) * 0.5f - 0.5f) * step;
                    Cam(new Vector3(gx - 15f, 3.2f, zc - 10f), new Vector3(gx, 0.8f, zc));
                    yield return W(0.6f);
                    yield return Shot("17_galeri_" + gi);
                }
                // uzak gorunum (LOD1) kontrolu
                foreach (Vehicle v in gal) { LODGroup lg = v.GetComponent<LODGroup>(); if (lg != null) lg.ForceLOD(1); }
                for (int gi = 0; gi < 2; gi++)
                {
                    float zc = gz0 + (gi * per + 2f) * step;
                    Cam(new Vector3(gx - 15f, 3.2f, zc - 10f), new Vector3(gx, 0.8f, zc));
                    yield return W(0.6f);
                    yield return Shot("18_galeri_lod_" + gi);
                }
                foreach (Vehicle v in gal) { v.lodPinned = true; LODGroup lg = v.GetComponent<LODGroup>(); if (lg != null) lg.ForceLOD(0); }
                // kalite kademeleri: ayni araba 4 kalitede (DUSUK model/doku farki gorunsun)
                {
                    int bvi = defs.FindIndex(dd => dd.model == "bavaro_m");
                    if (bvi >= 0)
                    {
                        Vector3 bc0 = gal[bvi].transform.position;
                        for (int q = 0; q < 4; q++)
                        {
                            g.ApplyQuality(q);
                            LODGroup lg0 = gal[bvi].GetComponent<LODGroup>(); if (lg0 != null) lg0.ForceLOD(-1);
                            Cam(bc0 + new Vector3(5.2f, 1.3f, 3.6f), bc0 + Vector3.up * 0.6f);
                            yield return W(1.2f);
                            yield return Shot("27_kalite_" + q);
                        }
                    }
                }
                g.ApplyQuality(3);
                for (int bi = 0; bi < defs.Count; bi++)
                {
                    Vector3 bc = gal[bi].transform.position;
                    Vector3[] offs = { new Vector3(-6f, 1.6f, -6f), new Vector3(6.5f, 1.4f, 5f), new Vector3(0.5f, 1.5f, -7.5f), new Vector3(-7.5f, 1.2f, 0.5f), new Vector3(0f, 7f, 0.1f) };
                    bool hero = System.Array.IndexOf(new[] { "bavaro_m", "taurino_furia", "nisora_kaze" }, defs[bi].model) >= 0;
                    int[] pick = hero ? new[] { 1, 3 } : new[] { 1 };
                    foreach (int k in pick)
                    {
                        Cam(bc + offs[k], bc + Vector3.up * 0.6f);
                        yield return W(0.5f);
                        yield return Shot("19_" + defs[bi].model + "_" + k);
                    }
                }
                foreach (Vehicle v in gal) if (v != null) Destroy(v.gameObject);
                g.rig.manual = false;
            }

            // yuksek kalite karsilastirma
            g.ApplyQuality(2);
            Cam(streets[3], looks[3]);
            yield return W(2f);
            yield return Shot("16_yuksek_cadde");
            Cam(streets[4], looks[4]);
            yield return W(2f);
            yield return Shot("16_yuksek_kavsak");
            if (car != null)
            {
                Transform ct = car.transform;
                Cam(ct.position + ct.forward * 4.5f + ct.right * 2.5f + Vector3.up * 1.4f, ct.position + Vector3.up * 0.7f);
                yield return W(2f);
                yield return Shot("16_yuksek_araba");
            }
            g.rig.manual = false;
            g.Pause(true);
            yield return W(1f);
            yield return Shot("15_menu");
            g.Pause(false);
            yield return YeniOzellikler();
            L("tur bitti");
            yield return W(0.5f);
            Application.Quit();
        }

        bool driftTest;

        /// <summary>v2 ozellikleri: drift izi/dumani, telefon, kamera, arama, ayarlar, acilis menusu, Ingilizce.</summary>
        /// <summary>Modifiye dukkani: onizleme, kategoriler, satin alma, farkli arabalarda spoyler/plaka yerlesimi.</summary>

        /// <summary>Eski fizik ile Ceyo Fizigi karsilastirma testi: 0-100, tepe hiz, fren, viraj, devrilme, hata sayisi.</summary>
        IEnumerator CeyoFizikTest()
        {
            Game g = Game.I;
            int errs = 0;
            Application.logMessageReceived += (c, st, tp) => { if (tp == LogType.Exception || tp == LogType.Error) { errs++; if (errs < 30) L("HATA: " + c + " | " + (st.Length > 300 ? st.Substring(0, 300) : st)); } };
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            // sehirdeki en uzun duz yol seridi: x'in tum z boyunca yol oldugu orta nokta
            float roadX = 0f; { float sx = 0f; int cnt = 0; for (float x = -700f; x <= 700f; x += 1f) { bool ok = true; for (float z = -700f; z <= 700f; z += 25f) if (!City.OnRoad(new Vector3(x, 0f, z))) { ok = false; break; } if (ok) { sx += x; cnt++; } else if (cnt > 0) break; } roadX = cnt > 0 ? sx / cnt : 0f; L("fizik yolu x=" + roadX.ToString("0") + " genislik=" + cnt); }
            Vector3 origin = new Vector3(roadX, 0.6f, -700f);
            for (int mode = 0; mode < 2; mode++)
            {
                CeyoKopru.forceOn = mode == 1;
                string label = mode == 1 ? "CEYO" : "ESKI";
                List<CarDef> list = new List<CarDef> { CarLib.Find("t_hatch"), CarLib.Starter };
                list.AddRange(CarLib.Heroes);
                for (int ci = 0; ci < list.Count && ci < 2; ci++)
                {
                    CarDef d = list[ci];
                    if (d == null) continue;
                    if (g.inCar) g.ExitCar(true);
                    Vehicle v = CarLib.Spawn(d, origin, 0f);
                    Population.I.Release(v);
                    v.transform.position = origin; v.transform.rotation = Quaternion.identity; v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero; v.ceyoIvme = CeyoKopru.ivmeAyar;
                    g.EnterCar(v);
                    yield return W(1.2f);
                    tOn = true; tThr = 0f; tBrk = 0f; tStr = 0f;
                    // 0-100 + tepe hiz
                    tOn = true; tThr = 1f; tBrk = 0f;
                    float t0 = Time.time, t100 = -1f, top = 0f, tl = 0f;
                    while (Time.time - t0 < 28f)
                    {
                        float kmh = v.rb.velocity.magnitude * 3.6f;
                        if (t100 < 0f && kmh >= 100f) t100 = Time.time - t0;
                        if (kmh > top) top = kmh;
                        if (v.transform.position.z > 700f) break;
                        if (Time.time - tl > 3f) { tl = Time.time; L("  ornek " + label + " t=" + (Time.time - t0).ToString("0.0") + " hiz=" + kmh.ToString("0") + " z=" + v.transform.position.z.ToString("0") + " y=" + v.transform.position.y.ToString("0.0") + " gaz=" + v.throttle + " vites=" + (v.ceyo != null ? v.ceyo.CurrentGear : 0) + " dt=" + Time.deltaTime.ToString("0.000")); }
                        yield return null;
                    }
                    bool ceyoOk = v.ceyo != null;
                    // fren (100'den ya da tepeden)
                    Vector3 bp = v.transform.position;
                    tThr = 0f; tBrk = 1f;
                    float tb = Time.time;
                    while (Time.time - tb < 12f && v.rb.velocity.magnitude > 0.5f) yield return null;
                    float bdist = Vector3.Distance(bp, v.transform.position);
                    tBrk = 0f;
                    // viraj: 60 km/s civarinda yari direksiyon, 2 sn
                    tOn = true; tThr = 1f; tBrk = 0f;
                    yield return W(0.01f);
                    float tt = Time.time;
                    while (Time.time - tt < 12f && v.rb.velocity.magnitude * 3.6f < 60f) yield return null;
                    tThr = 0f;
                    tStr = 0.5f;
                    float yawMax = 0f;
                    float tc = Time.time;
                    while (Time.time - tc < 2.5f) { yawMax = Mathf.Max(yawMax, Mathf.Abs(v.rb.angularVelocity.y) * Mathf.Rad2Deg); yield return null; }
                    float up = v.transform.up.y;
                    float spd = v.rb.velocity.magnitude * 3.6f;
                    tStr = 0f;
                    L("fizik[" + label + "] " + d.model + ": 0-100=" + (t100 < 0f ? "yok" : t100.ToString("0.0") + "sn") + " tepe=" + top.ToString("0") + "km/s fren=" + bdist.ToString("0") + "m viraj yaw=" + yawMax.ToString("0") + "d/sn hiz=" + spd.ToString("0") + " dik=" + up.ToString("0.00") + " ceyo=" + ceyoOk + " vites=" + v.gearCount);
                    if (mode == 1 && ci == 0) { Cam(v.transform.position - v.transform.forward * 6f + Vector3.up * 2.2f, v.transform.position + Vector3.up); yield return W(0.3f); yield return Shot("ceyo_fizik_viraj"); }
                    tOn = true; tThr = 0f; tBrk = 0f; tStr = 0f;
                    if (g.inCar) g.ExitCar(true);
                    Destroy(v.gameObject);
                    yield return W(0.3f);
                }
            }
            CeyoKopru.forceOn = false;
            tOn = false;
            L("fizik testi bitti, hata sayisi=" + errs);
        }


        /// <summary>Kalite kademelerini gece/gunduz yan yana ekran goruntusuyle karsilastirir (renk, gece gorusu, yansima).</summary>
        /// <summary>Goruntu kalitesi karsilastirmasi: ayni yerler, ayni saatler. Once/sonra farki gormek icin.</summary>
        /// <summary>Ekran kucuk olsa da 1920x1080 kare (launcher arka plani).</summary>
        IEnumerator FonShot(string name)
        {
            yield return new WaitForEndOfFrame();
            Camera c = Game.I.cam;
            RenderTexture rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            c.targetTexture = rt; c.Render(); c.Render();
            RenderTexture old = RenderTexture.active; RenderTexture.active = rt;
            Texture2D t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply();
            RenderTexture.active = old; c.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(93));
            Destroy(t); Destroy(rt);
            L("fon: " + name);
        }

        /// <summary>Windows derlemesi: gercek Windows makinesinde kisa tur (menu, araba, yaya, harita, gece ULTRA).</summary>
        IEnumerator PcTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            L("PC testi: " + SystemInfo.operatingSystem + " / " + SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType + " / v" + Application.version);
            yield return W(3f);
            yield return Shot("pc_1_menu");
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            g.ApplyQuality(2);
            Hava.forceState = 0; Gece.forceMin = 13 * 60;
            yield return W(2f);
            yield return Shot("pc_2_yaya");
            if (!g.inCar && g.startCar != null) g.EnterCar(g.startCar);
            yield return W(2f);
            Vehicle v = g.car;
            if (v == null) { L("araba yok"); yield break; }
            g.rig.manual = false; g.rig.SnapBehind();
            yield return W(1.5f);
            yield return Shot("pc_3_araba_hud");
            yield return ChaseShot("pc_4_cadde", v, City.Node(3, 1) + new Vector3(3.5f, 0f, 24f), Vector3.forward);
            Cam(v.transform.position + v.transform.forward * 4.6f + v.transform.right * 3.2f + Vector3.up * 1.1f, v.transform.position + Vector3.up * 0.55f);
            yield return W(1f);
            yield return Shot("pc_5_araba");
            g.ApplyQuality(3);
            Gece.forceMin = 23 * 60; yield return W(4f);
            yield return ChaseShot("pc_6_gece_ultra", v, City.Node(1, 5) + new Vector3(24f, 0f, -3.5f), Vector3.right);
            // launcher arka planlari: arayuzsuz sinema kareleri
            Hud.hideAll = true;
            int[] saat = { 17 * 60 + 30, 23 * 60, 13 * 60 };
            for (int i = 0; i < saat.Length; i++)
            {
                Gece.forceMin = saat[i]; Hava.forceState = i == 1 ? 2 : 0;
                yield return W(5f);
                Vector3 f = v.transform.forward, r = v.transform.right, c = v.transform.position;
                Cam(c + f * 5.2f - r * 2.6f + Vector3.up * 0.75f, c + r * 1.7f + Vector3.up * 0.95f); yield return W(1.2f);
                yield return FonShot("fon_" + (i + 1) + "a");
                Cam(c - f * 5.4f - r * 2.4f + Vector3.up * 1.0f, c + r * 1.5f + f * 1.5f + Vector3.up * 1.0f); yield return W(1.2f);
                yield return FonShot("fon_" + (i + 1) + "b");
            }
            Hud.hideAll = false;
            g.rig.manual = false;
            g.SetState(GameState.Map); yield return W(1f);
            yield return Shot("pc_7_harita");
            g.SetState(GameState.Playing);
            Hud.pcZorla = true;
            Gece.forceMin = -1; Hava.forceState = -1;
            float t = 0f;
            while (Account.I != null && !Account.I.ready && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            L("unity servisi hazir=" + (Account.I != null && Account.I.ready) + "  guncelleme: " + Updater.latest + " var=" + Updater.available);
            L("PC testi bitti");
        }

        // ------------------------------------------------------------ performans olcumu ("-perf")
        static Unity.Profiling.ProfilerRecorder Kay(string n, bool bellek = false)
        { return Unity.Profiling.ProfilerRecorder.StartNew(bellek ? Unity.Profiling.ProfilerCategory.Memory : Unity.Profiling.ProfilerCategory.Render, n); }
        Unity.Profiling.ProfilerRecorder kBatch, kSet, kDraw, kTri, kGolge, kGc;

        /// <summary>n kare ortalamasi: ms, batch, setpass, ucgen, cop (GC) bayt.</summary>
        IEnumerator Olc(string ad, int n = 40)
        {
            for (int i = 0; i < 4; i++) yield return null;
            double b = 0, s = 0, d = 0, t = 0, g = 0, sh = 0; float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < n; i++) { yield return null; b += kBatch.LastValue; s += kSet.LastValue; d += kDraw.LastValue; t += kTri.LastValue; sh += kGolge.LastValue; g += kGc.LastValue; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / n;
            L(string.Format("PERF {0,-34} ms={1,7:0.00} batch={2,5:0} draw={3,5:0} setpass={4,4:0} ucgen={5,6:0}k golge={6,4:0} gc={7,6:0}", ad, ms, b / n, d / n, s / n, t / n / 1000, sh / n, g / n));
        }

        /// <summary>Arkada kalani cizmeme goruntuyu degistirmemeli: ayni kare iki turlu cekilip nokta nokta karsilastirilir.</summary>
        IEnumerator Karsilastir(Game g)
        {
            g.ApplyQuality(3); yield return W(3f);
            Hud.hideAll = true; g.rig.manual = true; float ts = Time.timeScale; Time.timeScale = 0f;
            int w = Screen.width, h = Screen.height, kotu = 0;
            Texture2D[] t = { new Texture2D(w, h, TextureFormat.RGB24, false), new Texture2D(w, h, TextureFormat.RGB24, false), new Texture2D(w, h, TextureFormat.RGB24, false) };
            System.Random rn = new System.Random(5);
            for (int k = 0; k < 24; k++)
            {
                Vector3 p = City.Node(1 + rn.Next(0, City.N - 1), 1 + rn.Next(0, City.N - 1)) + new Vector3((float)rn.NextDouble() * 30f - 15f, k % 4 == 3 ? 28f : 2.2f, 3f);
                if (k % 2 == 1) p += new Vector3(3f, 0f, (float)rn.NextDouble() * 60f - 30f);
                g.cam.transform.SetPositionAndRotation(p, Quaternion.Euler(k % 4 == 3 ? 18f : 2f, rn.Next(0, 360), 0f));
                int[] gz = new int[2];
                for (int a = 0; a < 3; a++)
                {
                    Gorunurluk.Kapali = a != 1; yield return null; yield return null; yield return new WaitForEndOfFrame();
                    t[a].ReadPixels(new Rect(0, 0, w, h), 0, 0); t[a].Apply(); if (a == 1) { gz[0] = Gorunurluk.SonGizli; gz[1] = Gorunurluk.SonAday; }
                }
                Color32[] A = t[0].GetPixels32(), B = t[1].GetPixels32(), C = t[2].GetPixels32(); int f = 0, f2 = 0;
                for (int i = 0; i < A.Length; i++)
                {
                    if (Mathf.Abs(A[i].r - B[i].r) + Mathf.Abs(A[i].g - B[i].g) + Mathf.Abs(A[i].b - B[i].b) > 30) f++;
                    if (Mathf.Abs(A[i].r - C[i].r) + Mathf.Abs(A[i].g - C[i].g) + Mathf.Abs(A[i].b - C[i].b) > 30) f2++;
                }
                L("KARS " + k + " fark=" + f + " kendi=" + f2 + " gizli=" + gz[0] + "/" + gz[1] + " " + p.ToString("F0"));
                if (f > f2 + 40 && kotu++ < 4) { System.IO.File.WriteAllBytes("shots/fark" + k + "a.jpg", t[0].EncodeToJPG(80)); System.IO.File.WriteAllBytes("shots/fark" + k + "b.jpg", t[1].EncodeToJPG(80)); }
                if (k < 8) System.IO.File.WriteAllBytes("shots/kars" + k + ".jpg", t[1].EncodeToJPG(85));
            }
            Gorunurluk.Kapali = false; Time.timeScale = ts; g.rig.manual = false; Hud.hideAll = false;
        }

        IEnumerator PerfTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            Game.telefonGibi = true;
            yield return W(2f);
            g.StartPlay(); if (Story.I != null) Story.I.FinishAll();
            yield return W(1f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            Hava.forceState = 0; Gece.forceMin = 13 * 60;
            kBatch = Kay("Batches Count"); kSet = Kay("SetPass Calls Count"); kDraw = Kay("Draw Calls Count"); kTri = Kay("Triangles Count"); kGolge = Kay("Shadow Casters Count"); kGc = Kay("GC Allocated In Frame", true);
            L("sayac gecerli: " + kBatch.Valid + kDraw.Valid + kTri.Valid + kGc.Valid);
            Vehicle v = g.startCar; if (!g.inCar && v != null) g.EnterCar(v);
            string[] ad = { "sehir_orta", "sehir_kenar", "otoban", "bati" };
            Vector3[] yer = { City.Node(3, 1) + new Vector3(3.5f, 0f, 24f), City.Node(1, 5) + new Vector3(24f, 0f, -3.5f), new Vector3(420f, 0f, 60f), new Vector3(-1560f, 0f, 40f) };
            Vector3[] yon = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            Camera cam = g.cam; int maske = cam.cullingMask;
            foreach (int q in new[] { 3, 0 })
            {
                g.ApplyQuality(q);
                for (int k = 0; k < yer.Length; k++)
                {
                    if (q != 3 && k != 0) continue;
                    PutCar(v, yer[k], yon[k]); g.rig.manual = false; g.rig.SnapBehind();
                    yield return W(9f);
                    string on = "q" + q + " " + ad[k] + " ";
                    yield return Olc(on + "hepsi");
                    yield return Shot("perf_q" + q + "_" + ad[k]);
                    Hud.hideAll = true; yield return Olc(on + "HUD yok"); Hud.hideAll = false;
                    cam.enabled = false; yield return Olc(on + "kamera kapali", 120);
                    Hud.hideAll = true; yield return Olc(on + "kamera+HUD kapali", 120); Hud.hideAll = false; cam.enabled = true;
                    ShadowQuality sq = QualitySettings.shadows; QualitySettings.shadows = ShadowQuality.Disable; yield return Olc(on + "golge yok"); QualitySettings.shadows = sq;
                    L("  GIZLI " + on + Gorunurluk.SonGizli + " / " + Gorunurluk.SonAday + " sure=" + Gorunurluk.SonMs.ToString("F2") + " ms");
                    Gorunurluk.Kapali = true; yield return Olc(on + "arkasi da cizilsin"); Gorunurluk.Kapali = false;
                    int[] kat = { 0, City.LayerCar, City.LayerFurn, City.LayerPeople, City.LayerTree };
                    string[] kn = { "varsayilan katman", "arabalar", "sokak esyasi", "insanlar", "agaclar" };
                    for (int i = 0; i < kat.Length; i++) { cam.cullingMask = maske & ~(1 << kat[i]); yield return Olc(on + "- " + kn[i]); }
                    cam.cullingMask = maske;
                    // gorunenlerin dokumu: hangi kok altinda kac cizici, kac malzeme, kac ucgen
                    Dictionary<string, int[]> say = new Dictionary<string, int[]>(); Dictionary<string, HashSet<Material>> mt = new Dictionary<string, HashSet<Material>>();
                    foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    {
                        Transform t = r.transform; string yol = t.name;
                        while (t.parent != null) { t = t.parent; if (t.parent == null) yol = t.name + "/" + yol; else if (t.parent.parent == null) yol = t.name + "/" + yol; }
                        int kes = yol.LastIndexOfAny("0123456789(".ToCharArray()); string ky = System.Text.RegularExpressions.Regex.Replace(yol, "[0-9(].*$", "");
                        int[] z; if (!say.TryGetValue(ky, out z)) { z = new int[4]; say[ky] = z; mt[ky] = new HashSet<Material>(); }
                        z[0]++;
                        if (!r.isVisible) continue;
                        z[1]++; Material[] ms = r.sharedMaterials; z[2] += ms.Length; foreach (Material m in ms) mt[ky].Add(m);
                        MeshFilter mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null && !r.isPartOfStaticBatch) { long uc = 0; for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++) uc += mf.sharedMesh.GetIndexCount(sm) / 3; z[3] += (int)uc; }
                    }
                    List<string> an = new List<string>(say.Keys); an.Sort((x, y) => say[y][2].CompareTo(say[x][2]));
                    for (int i = 0; i < Mathf.Min(24, an.Count); i++) { int[] z = say[an[i]]; L("  GOR " + on + an[i] + "  toplam=" + z[0] + " gorunen=" + z[1] + " altparca=" + z[2] + " malzeme=" + mt[an[i]].Count + " ucgen=" + z[3]); }
                }
            }
            yield return Karsilastir(g);
            L("PERF bitti"); if (Time.time > -1f) yield break;
            // kod maliyeti: kamera kapaliyken her betik turunu sirayla durdur
            g.ApplyQuality(1); PutCar(v, yer[0], yon[0]); yield return W(6f); cam.enabled = false;
            Dictionary<System.Type, List<MonoBehaviour>> bt = new Dictionary<System.Type, List<MonoBehaviour>>();
            foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (m == null || !m.enabled || m is TourBot || m is Game || m.GetType().Assembly != typeof(Game).Assembly) continue;
                List<MonoBehaviour> l; if (!bt.TryGetValue(m.GetType(), out l)) { l = new List<MonoBehaviour>(); bt[m.GetType()] = l; } l.Add(m);
            }
            yield return Olc("KOD hepsi", 300);
            foreach (System.Type tp in bt.Keys)
            {
                if (tp == typeof(Vehicle) || tp == typeof(Account) || tp == typeof(Online)) continue;
                foreach (MonoBehaviour m in bt[tp]) if (m != null) try { m.enabled = false; } catch { }
                yield return Olc("KOD - " + tp.Name + " x" + bt[tp].Count, 160);
                foreach (MonoBehaviour m in bt[tp]) if (m != null) try { m.enabled = true; } catch { }
            }
            yield return Olc("KOD hepsi (son)", 300);
            cam.enabled = true;
            L("perf bitti");
        }

        IEnumerator KaliteTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            if (!g.inCar && g.startCar != null) g.EnterCar(g.startCar);
            yield return W(1f);
            Vehicle v = g.car;
            if (v == null) { L("araba yok"); yield break; }
            v.health = 1000f;
            int[] qs = { 2, 3, 0 };
            foreach (int q in qs)
            {
                g.ApplyQuality(q);
                Hava.forceState = 0; Gece.forceMin = 13 * 60;
                yield return W(3f);
                string k = "kal_q" + q + "_";
                yield return ChaseShot(k + "1_cadde", v, City.Node(3, 1) + new Vector3(3.5f, 0f, 24f), Vector3.forward);
                Cam(v.transform.position + v.transform.forward * 4.6f + v.transform.right * 3.2f + Vector3.up * 1.1f, v.transform.position + Vector3.up * 0.55f);
                yield return W(0.6f);
                yield return Shot(k + "2_araba");
                if (q == 0) continue;
                yield return ChaseShot(k + "3_dukkan", v, City.Node(1, 5) + new Vector3(24f, 0f, -3.5f), Vector3.right);
                if (q == 2)
                {
                    List<Vector3> hp = City.outRoads[0].pts;
                    yield return ChaseShot(k + "4_otoban", v, hp[hp.Count / 3], hp[hp.Count / 3 + 2] - hp[hp.Count / 3]);
                    List<Vector3> mp = City.mountain.pts;
                    yield return ChaseShot(k + "5_dag", v, mp[mp.Count / 2], mp[mp.Count / 2 + 3] - mp[mp.Count / 2]);
                }
                Gece.forceMin = 17 * 60 + 25; yield return W(3.5f);
                yield return ChaseShot(k + "6_aksam", v, City.Node(1, 3) + new Vector3(24f, 0f, -3.5f), Vector3.right);
                Gece.forceMin = 23 * 60; yield return W(3.5f);
                yield return ChaseShot(k + "7_gece", v, City.Node(3, 1) + new Vector3(3.5f, 0f, 24f), Vector3.forward);
                Hava.forceState = 2; yield return W(6f);
                yield return ChaseShot(k + "8_yagmur", v, City.Node(1, 5) + new Vector3(24f, 0f, -3.5f), Vector3.right);
                Cam(v.transform.position - v.transform.forward * 4.6f + v.transform.right * 3f + Vector3.up * 1.2f, v.transform.position + Vector3.up * 0.55f);
                yield return W(0.6f);
                yield return Shot(k + "9_araba_gece");
            }
            Gece.forceMin = -1; Hava.forceState = -1;
            L("kalite testi bitti");
        }

        IEnumerator GorunumTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            if (!g.inCar && g.startCar != null) g.EnterCar(g.startCar);
            yield return W(1.5f);
            int[] qs = { 1, 3 };
            for (int qi = 0; qi < qs.Length; qi++)
            {
                int q = qs[qi];
                g.ApplyQuality(q);
                yield return W(2f);
                Gece.forceMin = 13 * 60; Hava.forceState = 0;
                yield return W(3f);
                if (g.car != null)
                {
                    Cam(g.car.transform.position + g.car.transform.forward * 5f + g.car.transform.right * 3.5f + Vector3.up * 1.6f, g.car.transform.position + Vector3.up * 0.6f);
                    yield return W(0.6f);
                    yield return Shot("gor_q" + q + "_gunduz_araba");
                }
                g.rig.SnapBehind(); yield return W(0.8f);
                yield return Shot("gor_q" + q + "_gunduz_yol");
                Gece.forceMin = 23 * 60; yield return W(3.5f);
                g.rig.SnapBehind(); yield return W(0.8f);
                yield return Shot("gor_q" + q + "_gece_yol");
                if (g.car != null)
                {
                    Cam(g.car.transform.position + g.car.transform.forward * 5f + g.car.transform.right * 3.5f + Vector3.up * 1.6f, g.car.transform.position + Vector3.up * 0.6f);
                    yield return W(0.6f);
                    yield return Shot("gor_q" + q + "_gece_araba");
                }
                Gece.forceMin = 20 * 60; Hava.forceState = 2; yield return W(3.5f);
                g.rig.SnapBehind(); yield return W(0.8f);
                yield return Shot("gor_q" + q + "_yagmur_yol");
                Hava.forceState = 0;
            }
            Gece.forceMin = -1;
            L("gorunum testi bitti");
        }


        /// <summary>Batiya genisleme: farkli bolgelere isinlanip yerden goruntu alir, harita dokusunu kaydeder.</summary>
        IEnumerator HaritaTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            try { File.WriteAllBytes(Path.Combine(dir, "harita_bati.png"), City.I.mapTexW.EncodeToPNG()); } catch (System.Exception e) { L("bati dokusu yazilamadi: " + e.Message); }
            L("harita: WORLD_W=" + City.WORLD_W + " dokuW=" + City.I.mapTexW.width + "x" + City.I.mapTexW.height);
            float[] px = { -900f, -2500f, -4500f, -6500f, -8500f, -10500f, -11800f, -7000f, -5000f, -9000f };
            float[] pz = { -39f, -39f, -39f, -39f, -39f, -39f, -39f, 1100f, 621f, -700f };
            float[] yw = { 270f, 270f, 270f, 270f, 270f, 270f, 270f, 270f, 270f, 0f };
            for (int i = 0; i < px.Length; i++)
            {
                float gy = City.GroundHeight(px[i], pz[i]);
                g.player.Teleport(new Vector3(px[i], gy + 0.4f, pz[i]), yw[i]);
                g.rig.SnapBehind();
                yield return W(3.5f);
                yield return Shot("bati_" + i);
                L("bati nokta " + i + " (" + px[i] + "," + pz[i] + ") aktif parca=" + City.I.GenisActiveCount() + " in=" + City.InWorld(g.PlayerPos));
            }
            // yeni buyuk harita ekrani
            g.player.Teleport(new Vector3(-900f, City.GroundHeight(-900f, -39f) + 0.4f, -39f), 270f);
            yield return W(2f);
            Hud.bmInit = true; Hud.bmCx = -900f; Hud.bmCz = -39f; Hud.bmHalf = 1100f; Hud.bmLegend = false;
            g.SetState(GameState.Map);
            yield return W(1.5f);
            yield return Shot("harita_ui_0");
            Hud.bmCx = -5300f; Hud.bmCz = 0f; Hud.bmHalf = 7000f;
            yield return W(1f);
            yield return Shot("harita_ui_1");
            Hud.bmCx = 0f; Hud.bmCz = 0f; Hud.bmHalf = 700f; Hud.bmLegend = true;
            yield return W(1f);
            yield return Shot("harita_ui_2");
            g.SetState(GameState.Playing);
            L("harita testi bitti");
        }


        /// <summary>Harita Yap: editor, kaydet, sifreli disa/iceri aktar, bozuk dosya reddi, oynama.</summary>
        IEnumerator HaritaYapTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            HaritaYap hy = HaritaYap.I;
            L("harita yap: kilit acik=" + HaritaYap.Unlocked + " para=" + g.money);
            PlayerPrefs.SetInt("harita_ac", 1);
            HaritaYap.MapData d = HaritaYap.NewMap();
            d.name = "Test Haritasi"; d.police = false; d.sx = 0f; d.sz = -30f;
            for (int k = 0; k < 10; k++) d.o.Add(new HaritaYap.Obj { t = 0, x = 0f, z = -20f + 24f * k, yaw = 90f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 9, x = 0f, z = 240f, yaw = 0f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 2, x = 30f, z = 40f, yaw = 0f, s = 1f, v = 1 });
            d.o.Add(new HaritaYap.Obj { t = 3, x = -34f, z = 60f, yaw = 0f, s = 1f, v = 2 });
            d.o.Add(new HaritaYap.Obj { t = 4, x = 60f, z = 120f, yaw = 0f, s = 1f, v = 3 });
            d.o.Add(new HaritaYap.Obj { t = 5, x = -60f, z = 150f, yaw = 0f, s = 1f, v = 4 });
            d.o.Add(new HaritaYap.Obj { t = 16, x = 40f, z = 190f, yaw = 180f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 14, x = -45f, z = 200f, yaw = 0f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 17, x = 0f, z = 300f, yaw = 0f, s = 1f });
            for (int k = 0; k < 14; k++) { d.o.Add(new HaritaYap.Obj { t = 6, x = 16f, z = -10f + 20f * k, s = 1f }); d.o.Add(new HaritaYap.Obj { t = 7, x = -16f, z = -10f + 20f * k, s = 1f }); }
            d.o.Add(new HaritaYap.Obj { t = 8, x = 25f, z = 260f, s = 1f }); d.o.Add(new HaritaYap.Obj { t = 12, x = 14f, z = 20f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 15, x = -30f, z = 100f, yaw = 90f, s = 1f }); d.o.Add(new HaritaYap.Obj { t = 11, x = 40f, z = 20f, s = 1f });
            d.o.Add(new HaritaYap.Obj { t = 13, x = 55f, z = 60f, s = 1f }); d.o.Add(new HaritaYap.Obj { t = 18, x = 0f, z = 330f, s = 1f }); d.o.Add(new HaritaYap.Obj { t = 10, x = 0f, z = 360f, s = 1f });
            string r = hy.OpenEditor(d);
            L("editor acildi: " + (r ?? "tamam") + " durum=" + g.state + " aktif=" + HaritaYap.Active + " parca=" + hy.insts.Count);
            yield return W(2.5f);
            yield return Shot("hy_editor_0");
            // duzenleme islemleri
            // akilli hizalama + otomatik sehir
            HaritaYap.MapData d0 = d;
            L("oto sehir: " + (hy.AutoCity(5, 7) ?? "tamam") + " parca=" + d0.o.Count);
            yield return W(2f);
            yield return Shot("hy_sehir_0");
            hy.SetView(230f, 0f, 0f); yield return W(1.5f); yield return Shot("hy_sehir_ust");
            hy.SetView(75f, 31f, 31f); yield return W(1.5f); yield return Shot("hy_sehir_blok");
            hy.SetView(75f, 0f, 0f); yield return W(1.5f); yield return Shot("hy_sehir_merkez");
            hy.PlaceAt(0, HaritaYap.O + new Vector3(-300f, 0f, 300f));
            HaritaYap.Inst yi = hy.PlaceAt(0, HaritaYap.O + new Vector3(-300f + 30f, 0f, 300f + 4f));
            L("yol hizalama: x=" + yi.d.x + " z=" + yi.d.z + " yaw=" + yi.d.yaw + " (beklenen x=-276 z=300 yaw=0)");
            string cl = hy.AutoCity(13, 3);
            L("cok buyuk sehir: " + (cl ?? "tamam") + " parca=" + d0.o.Count);
            hy.ClearAll();
            L("temizlendi: " + d0.o.Count);
            hy.Select(null);
            // eski parcalar geri
            foreach (HaritaYap.Obj o0 in new List<HaritaYap.Obj>(d.o)) { }
            for (int k = 0; k < 10; k++) d.o.Add(new HaritaYap.Obj { t = 0, x = 0f, z = -20f + 24f * k, yaw = 90f, s = 1f });
            hy.OpenEditor(d);
            yield return W(1f);
            hy.Select(hy.insts[Mathf.Min(10, hy.insts.Count - 1)]); hy.Rotate(45f); hy.Scale(1.15f); hy.Duplicate(); int n1 = d.o.Count; hy.Delete();
            L("islemler: duplicate sonrasi " + n1 + " delete sonrasi " + d.o.Count);
            hy.PlaceAt(3, HaritaYap.O + new Vector3(80f, 0f, 20f));
            L("koy: parca=" + d.o.Count);
            yield return W(1f);
            yield return Shot("hy_editor_1");
            L("kaydet: " + hy.Save());
            // sifreli dosya turu
            byte[] enc = HaritaYap.EncodeFile(d);
            HaritaYap.MapData back = HaritaYap.DecodeFile(enc);
            L("sifreli dosya: " + enc.Length + " bayt, geri okunan parca=" + (back != null ? back.o.Count : -1) + " ad=" + (back != null ? back.name : "-"));
            byte[] bad = (byte[])enc.Clone(); bad[bad.Length / 2] ^= 0x5A;
            L("bozuk dosya reddedildi=" + (HaritaYap.DecodeFile(bad) == null) + "  kisa dosya reddedildi=" + (HaritaYap.DecodeFile(new byte[40]) == null) + "  yanlis dosya reddedildi=" + (HaritaYap.DecodeFile(System.Text.Encoding.UTF8.GetBytes("merhaba dunya bu bir harita degil, yeterince uzun bir yazi olsun")) == null));
            string tmp = System.IO.Path.Combine(Application.temporaryCachePath, "gelen_test.ceyomap");
            System.IO.File.WriteAllBytes(tmp, enc);
            L("iceri al: " + hy.Import(tmp) + "  liste=" + HaritaYap.ListIncoming().Count + " benim=" + HaritaYap.ListMine().Count);
            // oynat (iceri alinan kopya, sadece oynanir)
            List<HaritaYap.MapData> inc = HaritaYap.ListIncoming();
            if (inc.Count > 0)
            {
                hy.Leave();
                yield return W(1.5f);
                L("cikis sonrasi durum=" + g.state + " aktif=" + HaritaYap.Active);
                g.StartPlay();
                yield return W(1f);
                string pr = hy.PlayMap(inc[0]);
                L("startCar=" + (g.startCar != null) + " lastCar=" + (g.lastCar != null)); L("oynat: " + (pr ?? "tamam") + " durum=" + g.state + " arabada=" + g.inCar + " readOnly=" + hy.readOnly);
                yield return W(2.5f);
                yield return Shot("hy_oyun_0");
                Vector3 p0 = g.PlayerPos;
                tOn = true; tThr = 1f; tBrk = 0f; tStr = 0f;
                yield return W(5f);
                yield return Shot("hy_oyun_1");
                L("surus: " + Vector3.Distance(p0, g.PlayerPos).ToString("0.0") + " m gitti; aranma=" + (Wanted.I != null ? Wanted.I.stars : -1) + " yeniden=" + HaritaYap.Active);
                if (Wanted.I != null) { Wanted.I.Crime(5f, g.PlayerPos); L("polis kapali harita: yildiz=" + Wanted.I.stars); }
                tOn = false;
                hy.StopPlaying();
                yield return W(2f);
                L("harita cikis: durum=" + g.state + " aktif=" + HaritaYap.Active);
            }
            foreach (HaritaYap.MapData m in HaritaYap.ListIncoming()) HaritaYap.DeleteIncoming(m);
            foreach (HaritaYap.MapData m in HaritaYap.ListMine()) HaritaYap.DeleteMine(m);
            L("harita yap testi bitti");
        }


        /// <summary>Arkadas paketi (k_) arabalari: yan yana dizip ekran goruntusu.</summary>
        /// <summary>Kurucu: kayittaki arabayi degistir, kaydet, yeniden ac.</summary>
        IEnumerator KayitDuzenTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            Gece.forceMin = 13 * 60; Hava.forceState = 0;
            Account.testFounder = true;
            Vehicle v = CarLib.Spawn(CarLib.Find("t_sedan") ?? CarLib.ForSale()[0], g.PlayerPos + new Vector3(4f, 0.4f, 6f), 0f);
            yield return W(1f);
            g.EnterCar(v);
            yield return W(1f);
            PutCar(v, City.Node(2, 3) + Vector3.right * 3.5f, Vector3.forward);
            yield return W(1f);
            string e = Replay.I.StartRec();
            float t0 = Time.time;
            while (Time.time - t0 < 3f) { v.rb.velocity = v.transform.forward * 12f; yield return null; }
            yield return Shot("kayit_canli_0_once");
            L("canli degisim: " + Replay.I.LiveSwap(CarLib.Find("k_s_countach")) + " kayit=" + Replay.I.Recording + " arabada=" + g.inCar + " hiz=" + (g.car != null ? g.car.Speed.ToString("0.0") : "-"));
            v = g.car;
            yield return W(0.4f);
            yield return Shot("kayit_canli_1_hemen_sonra");
            t0 = Time.time;
            while (Time.time - t0 < 3f) { if (v != null) v.rb.velocity = v.transform.forward * 12f; yield return null; }
            e = Replay.I.StopRec();
            if (v != null) v.rb.velocity = Vector3.zero;
            yield return W(2f);
            System.Collections.Generic.List<Replay.Header> l = Replay.I.List();
            L("kayit: " + (e ?? "tamam") + " dosya=" + l.Count);
            if (l.Count == 0) yield break;
            e = Replay.I.Play(l[0].path);
            L("oynat: " + (e ?? "tamam"));
            Replay.I.SetCamMode(1);
            Replay.I.Seek(1.5f);
            yield return W(1.0f);
            L("oynatma t1.5: " + Replay.I.TargetName() + " " + Replay.I.DebugInfo());
            yield return Shot("kayit_duzen_0_once");
            Replay.I.Seek(4.5f);
            yield return W(1.0f);
            L("oynatma t4.5: " + Replay.I.TargetName() + " " + Replay.I.DebugInfo());
            yield return Shot("kayit_duzen_0b_sonra");
            Replay.I.TestPick(true);
            yield return W(0.8f);
            yield return Shot("kayit_duzen_1_liste");
            string nm = Replay.I.TestSwap("k_s_countach");
            yield return W(1.5f);
            L("degisti: " + nm + " hedef=" + Replay.I.TargetName());
            yield return Shot("kayit_duzen_2_sonra");
            L("kaydet: " + Replay.I.TestSave());
            Replay.I.StopPlay();
            yield return W(1f);
            e = Replay.I.Play(l[0].path);
            Replay.I.SetCamMode(1);
            yield return W(1.5f);
            L("yeniden acildi: " + (e ?? "tamam") + " hedef=" + Replay.I.TargetName());
            yield return Shot("kayit_duzen_3_yeniden");
            Replay.I.StopPlay();
            Account.testFounder = false;
            L("kayit duzen testi bitti");
        }

        bool rekOnly;
        // ---------------------------------------------------------------- reklam cekimi: sabit 30 kare/sn, her kare dosyaya
        class Oyuncu { public Vehicle v; public List<Vector3> yol; public float s, hiz, yan; }

        static Vector3 YolNokta(List<Vector3> y, float s, out Vector3 yon)
        {
            for (int i = 0; i + 1 < y.Count; i++)
            {
                float d = Vector3.Distance(y[i], y[i + 1]);
                if (s <= d || i + 2 == y.Count) { yon = (y[i + 1] - y[i]).normalized; return Vector3.LerpUnclamped(y[i], y[i + 1], s / Mathf.Max(0.01f, d)); }
                s -= d;
            }
            yon = Vector3.forward; return y[0];
        }

        void Sur(Oyuncu o, float dt)
        {
            if (o.v == null) return;
            o.s += o.hiz * dt;
            Vector3 y1, y2;
            YolNokta(o.yol, o.s, out y1);
            Vector3 q = YolNokta(o.yol, o.s + 5f, out y2);
            Vector3 f = Util.Flat(y1 * 0.5f + y2 * 0.5f).normalized;
            Vector3 hedef = q + Vector3.Cross(Vector3.up, f) * o.yan;
            Vector3 pos = o.v.transform.position + o.v.transform.forward * 0f;
            Vector3 d = Util.Flat(hedef - pos).normalized;
            Vector3 vel = d * o.hiz; vel.y = Mathf.Clamp(o.v.rb.velocity.y, -9f, 3f);
            o.v.rb.velocity = vel;
            float yaw = Mathf.MoveTowardsAngle(o.v.transform.eulerAngles.y, Quaternion.LookRotation(d).eulerAngles.y, 130f * dt);
            Vector3 e = o.v.transform.eulerAngles;
            o.v.rb.angularVelocity = new Vector3(o.v.rb.angularVelocity.x, 0f, o.v.rb.angularVelocity.z);
            o.v.transform.rotation = Quaternion.Euler(e.x, yaw, e.z);
            o.v.health = 1000f;
        }

        void YolAc(List<Vehicle> bizim, Vector3 c, float r)
        {
            foreach (Vehicle v in FindObjectsOfType<Vehicle>())
                if (!bizim.Contains(v) && (v.transform.position - c).sqrMagnitude < r * r) v.gameObject.SetActive(false);
        }

        IEnumerator Cek(string ad, float sn, float fov, System.Action<float, float> kare, int on = 24)
        {
            Game g = Game.I;
            string kd = Path.Combine(dir, "../kareler/" + ad);
            Directory.CreateDirectory(kd);
            Time.captureFramerate = 30;
            int n = Mathf.RoundToInt(sn * 30f);
            Texture2D t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            for (int i = -on; i < n; i++)
            {
                kare(i / 30f, 1f / 30f);
                g.cam.fieldOfView = fov;
                yield return new WaitForEndOfFrame();
                if (i >= 0)
                {
                    t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    File.WriteAllBytes(Path.Combine(kd, i.ToString("0000") + ".jpg"), t.EncodeToJPG(93));
                }
                yield return null;
            }
            Destroy(t);
            Time.captureFramerate = 0;
            L("cekim " + ad + " " + n + " kare " + Screen.width + "x" + Screen.height);
        }

        Vehicle Araba(string model, ModData m, Vector3 p, Vector3 f)
        {
            Vehicle v = CarLib.Spawn(CarLib.Find(model) ?? CarLib.Starter, p + Vector3.up * 0.4f, Quaternion.LookRotation(f).eulerAngles.y);
            Population.I.Release(v);
            v.lodPinned = true;
            if (v.lodGroup != null) v.lodGroup.ForceLOD(0);
            if (m != null) CarMods.Apply(v, m);
            return v;
        }

        void Bin(Vehicle v) { Game g = Game.I; if (g.inCar) g.ExitCar(true); g.EnterCar(v); PutCar(v, v.transform.position, v.transform.forward); }

        IEnumerator ReklamCekimi()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            Game.guclu = 1;
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            Hud.hideAll = true;
            g.ApplyQuality(3);
            QualitySettings.lodBias = 3f; QualitySettings.shadowDistance = 90f; QualitySettings.shadowCascades = 2; QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.antiAliasing = 4; g.cam.allowMSAA = true;
            Population.I.pedTarget = 24; Population.I.trafficTarget = 10;
            Hava.forceState = 0; Gece.forceMin = 17 * 60;
            follow = false;
            List<Vehicle> biz = new List<Vehicle>();
            Vector3 X = Vector3.right, Z = Vector3.forward, U = Vector3.up;

            // 1-2: sehir manzarasi (gun batimi / gunduz)
            Vector3 mid = City.Node(3, 3);
            yield return W(4f);
            yield return Cek("a_sehir", 3f, 62f, (t, dt) => { Vector3 c = mid + new Vector3(-150f + t * 22f, 62f + t * 3f, -190f + t * 26f); Cam(c, mid + new Vector3(10f, 32f, 20f)); });
            Gece.forceMin = 13 * 60; yield return W(3f);
            yield return Cek("b_cadde", 3.6f, 66f, (t, dt) => { Vector3 c = City.Node(3, 0) + new Vector3(0f, 34f - t * 7.5f, 10f + t * 42f); Cam(c, c + new Vector3(0f, -9f + t * 1.6f, 40f)); });

            // 3: caddede hizli araba
            List<Vector3> duz = new List<Vector3> { City.Node(3, 1) + new Vector3(3.5f, 0f, -20f), City.Node(3, 6) + new Vector3(3.5f, 0f, 40f) };
            Vehicle v1 = Araba("k_s_countach", new ModData { paint = 2, finish = 1 }, duz[0], Z);
            biz.Add(v1); Bin(v1); yield return W(2f);
            Oyuncu o1 = new Oyuncu { v = v1, yol = duz, s = 0f, hiz = 30f };
            yield return Cek("c_gaz", 2.4f, 58f, (t, dt) => { YolAc(biz, v1.transform.position + Z * 14f, 16f); Sur(o1, dt); Vector3 p = v1.transform.position; float k = Mathf.Clamp01(t / 2.4f); Cam(p + new Vector3(-2.6f + k * 4.6f, 0.75f + k * 0.5f, 6.6f - k * 0.6f), p + new Vector3(0f, 0.65f, 0f)); });

            // 4: drift
            Vehicle v2 = Araba("k_s_r34", new ModData { paint = 8, finish = 1, spoiler = 3, kit = 1, smoke = 0, tire = 2 }, City.MeetC + new Vector3(-10f, 0f, -25f), X);
            biz.Add(v2); Bin(v2); yield return W(2.5f);
            float a = 0f; Vector3 dc = v2.transform.position;
            yield return Cek("d_drift", 2.6f, 56f, (t, dt) =>
            {
                YolAc(biz, dc, 45f);
                a += dt * 1.9f; Vector3 yc = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 vel = yc * 15f; vel.y = Mathf.Clamp(v2.rb.velocity.y, -6f, 2f); v2.rb.velocity = vel;
                v2.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 38f, 0f); v2.rb.angularVelocity = Vector3.zero;
                v2.throttle = 1f; v2.handbrake = 1f; v2.steer = -1f; v2.health = 1000f;
                Vector3 p = v2.transform.position, dis = Vector3.Cross(U, yc);
                Cam(p - dis * 5.4f + yc * 3.4f + U * 0.8f, p + U * 0.55f);
            }, 45);
            v2.handbrake = 0f; v2.throttle = 0f;

            // 5: modifiye (ayni araba, parca parca)
            Gece.forceMin = 13 * 60;
            Vector3 mp0 = City.MeetC + new Vector3(18f, 0f, 14f);
            Vehicle v3 = Araba("k_s_gt500", null, mp0, Z);
            biz.Add(v3); yield return W(2f);
            v3.rb.isKinematic = true;
            ModData[] md = {
                new ModData(), new ModData { paint = 0, finish = 1 }, new ModData { paint = 3, finish = 1 }, new ModData { paint = 7, finish = 3 },
                new ModData { paint = 7, finish = 3, rim = 2, rimColor = 4 }, new ModData { paint = 7, finish = 3, rim = 2, rimColor = 4, height = -2, kit = 1 },
                new ModData { paint = 7, finish = 3, rim = 2, rimColor = 4, height = -2, kit = 3, spoiler = 3, spoilerMat = 1 }, new ModData { paint = 10, finish = 3, rim = 2, rimColor = 4, height = -2, kit = 3, spoiler = 4, spoilerMat = 1, tint = 3 } };
            int son = -1;
            yield return Cek("e_modifiye", 4.6f, 50f, (t, dt) =>
            {
                YolAc(biz, mp0, 22f);
                int k = Mathf.Clamp((int)(t / 0.56f), 0, md.Length - 1);
                if (k != son) { son = k; CarMods.Apply(v3, md[k]); if (v3.lodGroup != null) v3.lodGroup.ForceLOD(0); }
                float an = (200f + t * 38f) * Mathf.Deg2Rad; Vector3 p = v3.transform.position;
                Cam(p + new Vector3(Mathf.Sin(an) * 6.2f, 1.5f, Mathf.Cos(an) * 6.2f), p + U * 0.55f);
            });

            // 6: gece + yagmur + neon
            Gece.forceMin = 23 * 60; Hava.forceState = 2; yield return W(7f);
            List<Vector3> gy = new List<Vector3> { City.Node(1, 3) + new Vector3(-10f, 0f, -3.5f), City.Node(6, 3) + new Vector3(30f, 0f, -3.5f) };
            Vehicle v4 = Araba("k_s_vgt", new ModData { paint = 15, finish = 1, neon = 8, head = 0 }, gy[0], X);
            biz.Add(v4); Bin(v4); yield return W(2f);
            Oyuncu o4 = new Oyuncu { v = v4, yol = gy, hiz = 24f };
            yield return Cek("f_gece", 4.4f, 60f, (t, dt) => { YolAc(biz, v4.transform.position + X * 14f, 16f); Sur(o4, dt); Vector3 p = v4.transform.position; float k = Mathf.Clamp01(t / 4.4f); float an = (150f - 125f * Mathf.SmoothStep(0f, 1f, k)) * Mathf.Deg2Rad; Cam(p + new Vector3(-Mathf.Cos(an) * -6f, 1.3f, -Mathf.Sin(an) * 6f), p + U * 0.6f); });

            // 7: dag yolu
            Hava.forceState = 0; Gece.forceMin = 14 * 60; yield return W(4f);
            List<Vector3> mp = City.mountain.pts; int bas = mp.Count / 2;
            List<Vector3> dag = mp.GetRange(bas, Mathf.Min(40, mp.Count - bas));
            Vehicle v5 = Araba("k_s_c8", new ModData { paint = 3, finish = 0 }, dag[0], dag[1] - dag[0]);
            biz.Add(v5); Bin(v5); yield return W(4f);
            Oyuncu o5 = new Oyuncu { v = v5, yol = dag, hiz = 21f, yan = 1.5f };
            Vector3 kp = Vector3.zero;
            yield return Cek("g_dag", 2.4f, 64f, (t, dt) => { YolAc(biz, v5.transform.position, 25f); Sur(o5, dt); Vector3 p = v5.transform.position, f = v5.transform.forward; Vector3 h = p - f * 7f + v5.transform.right * 1.6f + U * 2.6f; kp = kp == Vector3.zero ? h : Vector3.Lerp(kp, h, 0.35f); Cam(kp, p + f * 4f + U * 1.1f); });

            // 8: polis takibi
            Population.I.pedTarget = 24;
            List<Vector3> py = new List<Vector3> { City.Node(2, 5) + new Vector3(-3.5f, 0f, 30f), City.Node(2, 0) + new Vector3(-3.5f, 0f, 10f) };
            Vehicle v6 = Araba("k_s_roma", new ModData { paint = 0, finish = 1 }, py[0], -Z);
            Vehicle p1 = Araba(CarLib.PoliceCars[0].model, null, py[0] + Z * 11f + X * 2.4f, -Z), p2 = Araba(CarLib.PoliceCars[1].model, null, py[0] + Z * 15f - X * 1.6f, -Z);
            biz.Add(v6); biz.Add(p1); biz.Add(p2); Bin(v6); yield return W(3f);
            p1.sirenOn = 1f; p2.sirenOn = 1f;
            Oyuncu o6 = new Oyuncu { v = v6, yol = py, s = 20f, hiz = 25f }, q1 = new Oyuncu { v = p1, yol = py, s = 9f, hiz = 25.6f, yan = -2.2f }, q2 = new Oyuncu { v = p2, yol = py, s = 4f, hiz = 26f, yan = 1.8f };
            yield return Cek("h_polis", 2.4f, 62f, (t, dt) => { YolAc(biz, v6.transform.position - Z * 14f, 18f); YolAc(biz, p1.transform.position, 9f); Sur(o6, dt); Sur(q1, dt); Sur(q2, dt); p1.sirenOn = 1f; p2.sirenOn = 1f; Vector3 p = v6.transform.position; Cam(p + new Vector3(1.9f - t * 0.8f, 1.15f, -6.4f), p + new Vector3(-0.2f, 0.75f, 3f)); });

            // 9: araba bulusmasi
            Gece.forceMin = 17 * 60 + 5; yield return W(3f);
            string[] sira = { "k_s_countach", "k_s_r34", "k_s_roma", "k_s_gt500", "k_s_vgt", "k_s_c8", "k_s_e92", "k_s_m1" };
            int[] renk = { 2, 8, 0, 10, 13, 3, 12, 5 };
            Vector3 b0 = City.MeetC + new Vector3(-38f, 0f, 14f);
            YolAc(new List<Vehicle>(), City.MeetC, 90f);
            List<Vehicle> dizi = new List<Vehicle>();
            for (int i = 0; i < sira.Length; i++) dizi.Add(Araba(sira[i], new ModData { paint = renk[i], finish = 1 }, b0 + X * (i * 4.2f), Quaternion.Euler(0f, 205f, 0f) * Z));
            yield return W(3f);
            yield return Cek("i_bulusma", 3.8f, 60f, (t, dt) => { YolAc(dizi, b0 + X * 15f, 40f); Vector3 c = b0 + new Vector3(-5f + t * 7f, 1.7f, -8.2f); Cam(c, c + new Vector3(5.5f, -0.75f, 8.4f)); });

            // 10: kapanis, kahraman araba
            Vehicle v7 = dizi[0];
            foreach (Vehicle z in dizi) if (z != v7) z.gameObject.SetActive(false);
            v7.transform.position += new Vector3(24f, 0f, 0f);
            yield return W(2f);
            yield return Cek("j_final", 6.8f, 46f, (t, dt) => { YolAc(dizi, v7.transform.position, 30f); float an = (165f + t * 11f) * Mathf.Deg2Rad; Vector3 p = v7.transform.position; Cam(p + new Vector3(Mathf.Sin(an) * 7.6f, 1.05f, Mathf.Cos(an) * 7.6f), p + U * 1.15f); });
            L("reklam cekimi bitti");
        }

        IEnumerator ArabalarTest()
        {
            Game g = Game.I;
            Ayarlar.epiAsked = true;
            g.ApplyQuality(1);
            yield return W(3f);
            g.StartPlay();
            if (Story.I != null) Story.I.FinishAll();
            yield return W(2f);
            if (Economy.I != null) Economy.I.ClaimDaily();
            yield return W(1f);
            Gece.forceMin = 13 * 60; Hava.forceState = 0;
            Vector3 b0 = g.PlayerPos + new Vector3(0f, 0f, 0f);
            CarDef[] all = KCars.All;
            int per = 3, shots = Mathf.Min(40, (all.Length + per - 1) / per);
            for (int s = 0; s < shots; s++)
            {
                List<Vehicle> vs = new List<Vehicle>();
                for (int k = 0; k < per && s * per + k < all.Length; k++)
                {
                    CarDef d = all[s * per + k];
                    Vector3 pos = b0 + new Vector3(-5.2f + k * 5.2f, 0.3f, 12f);
                    Vehicle v = CarLib.Spawn(d, pos, 200f);
                    vs.Add(v);
                    L("arac: " + d.model + " " + d.name + " prefab=" + (CarLib.Prefab(d.model) != null));
                }
                yield return W(1.2f);
                Cam(b0 + new Vector3(0f, 2.4f, 2f), b0 + new Vector3(0f, 0.9f, 12f));
                yield return W(0.6f);
                yield return Shot("arb_" + (s * 5 % all.Length < 0 ? 0 : s));
                foreach (Vehicle v in vs) if (v != null) Destroy(v.gameObject);
            }
            L("arabalar testi bitti");
        }

        IEnumerator Modifiye()
        {
            Game g = Game.I;
            g.ApplyQuality(2);
            g.AddMoney(250000);
            int mi = Shops.I.kinds.IndexOf(ShopKind.Modifiye);
            if (mi < 0) { L("modifiye dukkani yok"); yield break; }
            if (g.inCar) g.ExitCar(true);
            Vector3 sp = Shops.I.pos[mi];
            Vehicle mc = CarLib.Spawn(CarLib.Starter, sp + Vector3.up * 0.5f, 0f);
            Population.I.Release(mc);
            CarMods.ApplySaved(mc);
            g.EnterCar(mc);
            yield return W(1.5f);
            CarMeta meta = mc.GetComponent<CarMeta>();
            L("modifiye meta: " + (meta != null ? "boya=" + meta.paint + " jant=" + string.Join(",", meta.rims) + " cam=" + meta.glass.Length + " far=" + meta.heads.Length : "YOK"));
            Shops.I.open = mi;
            g.SetState(GameState.Shop);
            ModShop.Begin(mc);
            Shops.I.ShowMarker(mi, false);
            yield return W(1.2f);
            yield return Shot("38_modifiye_stok");
            ModData p = ModShop.pending;
            p.paint = 0; p.finish = 1; p.rim = 2; p.rimColor = 15; p.caliper = 3; p.spoiler = 3; p.spoilerMat = 1; p.height = -2;
            p.tint = 3; p.neon = 8; p.head = 3; p.smoke = 11; p.plate = "CEYO 34"; p.exhaust = 2; p.number = 7; p.engine = 3; p.turbo = 1; p.brakes = 2;
            p.horn = 3; p.tire = 3; p.gear = 3; p.light = 2;
            float a0 = mc.def.accel, v0 = mc.def.maxSpeed, g0 = mc.def.grip;
            ModShop.Preview();
            L("yeni parca: ivme " + a0.ToString("0.0") + "->" + mc.def.accel.ToString("0.0") + " hiz " + v0.ToString("0") + "->" + mc.def.maxSpeed.ToString("0") + " tutus " + g0.ToString("0.00") + "->" + mc.def.grip.ToString("0.00") + " vites=" + mc.gearCount + " korna=" + mc.hornMode + " lastik=" + mc.tireType);
            string[] cs = { "BOYA", "JANT", "SPOYLER", "NEON", "YARIŞ NO", "FARLAR", "PERFORMANS", "KORNA", "LASTİK", "ŞANZIMAN", "HAFİFLETME" };
            foreach (string c in cs)
            {
                ModShop.cat = System.Array.IndexOf(ModShop.Cats, c);
                yield return W(1.3f);
                yield return Shot("38_modifiye_" + c.Replace("Ş", "S").Replace("İ", "I").Replace(" ", "_").ToLowerInvariant());
            }
            L("modifiye satin al: " + ModShop.Buy() + "  para=" + g.money);
            Shops.I.Close();
            yield return W(0.6f);
            Transform ct = mc.transform;
            Cam(ct.position + ct.right * 4.5f - ct.forward * 5.5f + Vector3.up * 1.6f, ct.position + Vector3.up * 0.6f);
            yield return W(0.5f);
            yield return Shot("38_modifiye_sonra");
            L("modifiye kayit: " + PlayerPrefs.GetString("mod_" + mc.def.model, "-"));
            // TUM arabalarda spoyler yerlesimi (arkadan) + plaka + numara
            List<CarDef> all = new List<CarDef>(CarLib.Heroes);
            all.AddRange(CarLib.Civil);
            for (int i = 0; i < all.Count; i++)
            {
                CarDef d = all[i];
                Vector3 pos = sp + new Vector3(0f, 0.5f, -14f);
                Vehicle v = CarLib.Spawn(d, pos, 0f);
                v.rb.isKinematic = true;
                int sk = 1 + i % (CarMods.SpoilerKeys.Length - 1);
                ModData m = new ModData { paint = (i * 5) % 16, spoiler = sk, spoilerMat = i % 3, plate = "CEYO " + (10 + i), number = 20 + i };
                CarMods.Apply(v, m);
                yield return W(0.4f);
                Transform vt = v.transform;
                Cam(vt.position - vt.forward * 5.4f + vt.right * 2.4f + Vector3.up * 2.1f, vt.position + Vector3.up * 0.8f - vt.forward * 1.2f);
                yield return W(0.35f);
                yield return Shot("44_spoyler_" + d.model);
                CarMods.Geo geo = CarMods.Measure(v);
                L("spoyler " + d.model + ": tip=" + CarMods.SpoilerKeys[sk] + " guverte z=" + geo.deckZ.ToString("0.00") + " gen=" + geo.deckW.ToString("0.00") + " bagaj y=" + geo.trunkY.ToString("0.00") + " arka nokta=" + geo.rear.Length);
                Destroy(v.gameObject);
            }
            // jant degisimi: kucuk arabada her jant yakindan
            {
                Vehicle v = CarLib.Spawn(CarLib.Find("t_hatch"), sp + new Vector3(0f, 0.5f, -14f), 0f);
                v.rb.isKinematic = true;
                for (int r = 0; r <= CarMods.RimDonors.Length; r++)
                {
                    CarMods.Apply(v, new ModData { rim = r, rimColor = r % 3 == 2 ? 3 : -1 });
                    yield return W(0.3f);
                    Transform vt = v.transform;
                    Vector3 wc = vt.TransformPoint(v.wheelPos[1]);
                    Cam(wc + vt.right * 2.6f + vt.forward * 0.9f + Vector3.up * 0.35f, wc);
                    yield return W(0.3f);
                    yield return Shot("45_jant_" + r);
                }
                Destroy(v.gameObject);
            }
            g.rig.manual = false;
            // yaris egzozu: gaz ver birak (alev)
            drive = true;
            yield return W(2.5f);
            drive = false;
            braking = false;
            yield return W(0.15f);
            Transform bt = mc.transform;
            Cam(bt.position - bt.forward * 4.5f + Vector3.up * 1.2f + bt.right * 1.5f, bt.position + Vector3.up * 0.4f);
            yield return Shot("38_modifiye_egzoz");
            g.rig.manual = false;
            braking = true;
            yield return W(1.5f);
            braking = false;
        }

        /// <summary>Hesap: gercek Unity sunucusuna test hesabiyla giris/kayit, bulut kaydi, telefon sayfalari.</summary>
        IEnumerator HesapTest()
        {
            Game g = Game.I;
            Account ac = Account.I;
            if (ac == null) { L("hesap: Account yok"); yield break; }
            float t = 0f;
            while (!ac.ready && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            L("hesap: hazir=" + ac.ready + " durum=" + ac.status);
            Hud.phonePage = 4; g.SetState(GameState.Phone);
            yield return W(0.5f);
            yield return Shot("40_hesap_giris");
            const string tu = "ceyo.test", tp = "Test1234.";
            ac.SignIn(tu, tp);
            t = 0f; yield return null;
            while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
            L("hesap giris denemesi: " + ac.signedIn + " / " + ac.status);
            if (!ac.signedIn)
            {
                ac.SignUp(tu, tp);
                t = 0f; yield return null;
                while (ac.busy && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
                L("hesap kayit denemesi: " + ac.signedIn + " / " + ac.status);
            }
            L("hesap: giris=" + ac.signedIn + " ad=" + ac.username + " id=" + ac.playerId + " kurucu=" + ac.IsFounder);
            yield return W(0.5f);
            yield return Shot("40_hesap_acik");
            if (ac.signedIn)
            {
                System.Threading.Tasks.Task tk = ac.CloudSave(true);
                t = 0f;
                while (!tk.IsCompleted && t < 25f) { t += Time.unscaledDeltaTime; yield return null; }
                L("bulut kayit: tamam=" + tk.IsCompleted + " hata=" + (tk.Exception != null ? tk.Exception.Message : "-") + " ts=" + PlayerPrefs.GetInt("kayit_ts", 0));
            }
            Account.testFounder = true;
            Hud.phonePage = 0;
            yield return W(0.4f);
            yield return Shot("41_telefon_uygulamalar");
            Hud.phonePage = 5;
            yield return W(0.4f);
            yield return Shot("41_kurucu_panel");
            Account.testFounder = false;
            g.SetState(GameState.Playing);
            yield return OnlineTest();
            ac.SignOut();
        }

        /// <summary>Online: oda kur, kodu ikinci kopyaya ver, ikinci oyuncuyu (arabasi + modifiyesi + isim etiketi) gor.</summary>
        IEnumerator OnlineTest()
        {
            Game g = Game.I;
            Online o = Online.I;
            if (o == null || Account.I == null || !Account.I.signedIn) { L("online: giris yok, atlandi"); yield break; }
            if (Story.I != null && Story.I.active) Story.I.Fail("test");
            if (Missions.I != null && Missions.I.Busy) Missions.I.OnPlayerDown();
            yield return W(0.5f);
            o.Create("Test Odası", "7215", 4, 0);
            float t = 0f; yield return null;
            while (o.state == 1 && t < 40f) { t += Time.unscaledDeltaTime; yield return null; }
            L("online: durum=" + o.state + " kod=" + o.roomCode + " / " + o.status);
            if (!Online.InRoom) yield break;
            File.WriteAllText(Path.Combine(dir, "oda_kodu.txt"), o.roomCode);
            Hud.phonePage = 6; g.SetState(GameState.Phone);
            yield return W(0.6f);
            yield return Shot("42_online_oda_telefon");
            g.SetState(GameState.Playing);
            t = 0f;
            while (t < 420f)
            {
                bool ok = false;
                foreach (RemotePlayer r in o.remotes.Values) if (r.lastT > 0f && r.inCar && r.car != null) ok = true;
                if (ok) break;
                t += Time.unscaledDeltaTime; yield return null;
            }
            foreach (RemotePlayer r in o.remotes.Values)
                L("online uzak oyuncu: id=" + r.id + " ad=" + r.name + " arabada=" + r.inCar + " model=" + r.model + " mod=" + (r.mods ?? "").Length + " son=" + (Time.unscaledTime - r.lastT).ToString("0.0") + "s");
            yield return W(2.5f);
            foreach (RemotePlayer r in o.remotes.Values)
            {
                Vector3 rp = o.TagPos(r);
                Vector3 me = g.PlayerPos;
                Vector3 dir2 = Util.Flat(rp - me);
                if (dir2.sqrMagnitude < 1f) dir2 = Vector3.forward;
                Cam(rp - dir2.normalized * 7f + Vector3.up * 2.5f, rp - Vector3.up * 0.8f);
                yield return W(1f);
                yield return Shot("42_online_ikinci_oyuncu");
                g.rig.manual = false;
                break;
            }
            yield return W(1f);
            yield return Shot("42_online_sohbet");
            Hud.phonePage = 6; g.SetState(GameState.Phone);
            yield return W(0.5f);
            yield return Shot("42_online_oyuncular");
            g.SetState(GameState.Playing);
            // ikinci oyuncu yolcu koltugu + tekrar giris denerken arabada bekle
            if (!g.inCar)
            {
                Vehicle hv = CarLib.Spawn(CarLib.Starter, g.PlayerPos + Vector3.right * 3f, 0f);
                g.EnterCar(hv);
            }
            File.WriteAllText(Path.Combine(dir, "ev_sahibi_arabada.txt"), "1");
            t = 0f;
            bool bought = false;
            while (t < 90f && !File.Exists(Path.Combine(dir, "ikinci_bitti.txt")))
            {
                if (!bought && Market.list.Count > 0)
                {
                    bought = true;
                    g.money = Mathf.Max(g.money, 100000);
                    Listing ml = Market.list[0];
                    L("pazar: ilan goruldu " + ml.model + " " + ml.price + " satici=" + ml.sellerName + " mod=" + ml.mods.Length + " park yeri=" + ml.stall + " aciklama=" + ml.desc);
                    PlayerPrefs.SetInt("own_" + ml.model, 0);   // test: alicida ayni model olmasin (oyunda ayni modelden ikinci araba alinamaz)
                    string br = Market.Buy(ml);
                    L("pazar: satin alma istegi " + (br ?? "gonderildi"));
                }
                t += Time.unscaledDeltaTime; yield return null;
            }
            L("pazar sonuc (alici): sahip=" + Shops.Owned("taurino_furia") + " para=" + g.money + " durum=" + Market.status + " mod=" + PlayerPrefs.GetString("mod_taurino_furia", "").Length);
            foreach (Vehicle cv in FindObjectsOfType<Vehicle>()) if (cv.def != null && cv.def.model == "taurino_furia" && City.InStall(0, cv.transform.position, 1f)) L("pazar: alinan araba park yerinde, sahip=" + cv.owned + " uzak=" + cv.remote);
            L("online ev sahibi: ortak trafik takipci=" + o.TrafficFollower + " kendi trafik=" + TrafficAI.All.Count + " uzak=" + o.remotes.Count);
            foreach (RemotePlayer r in o.remotes.Values) L("   uzak " + r.name + " id=" + r.id + " arabada=" + r.inCar + " yolcu=" + r.riding + " park=" + r.parkModel + "/" + (r.parkCar != null) + " hiz=" + r.fwd.ToString("0.0") + " direksiyon=" + r.steer.ToString("0.0"));
            o.Leave();
            yield return W(2f);
            L("online: cikis / " + o.status);
        }

        IEnumerator YeniOzellikler()
        {
            Game g = Game.I;
            yield return HesapTest();
            yield return Modifiye();
            g.ApplyQuality(2);
            // drift: arabaya bin, gaz + el freni + direksiyon
            Vehicle dv = null;
            if (!g.inCar)
            {
                dv = CarLib.Spawn(CarLib.Find("nisora_kaze") ?? CarLib.Starter, City.Node(3, 2) + City.Dir(0) * 12f + City.RightOf(0) * 1.75f + Vector3.up * 0.5f, Mathf.Atan2(City.Dir(0).x, City.Dir(0).z) * Mathf.Rad2Deg);
                g.EnterCar(dv);
            }
            yield return W(0.5f);
            drive = true;
            yield return W(2.2f);
            drive = false;
            driftTest = true;
            yield return W(2.6f);
            drive = false; driftTest = false;
            yield return W(0.2f);
            L("drift: puan=" + (g.car != null ? g.car.driftScore.ToString("0") : "-"));
            if (g.car != null)
            {
                Transform ct = g.car.transform;
                Cam(ct.position + ct.right * 7f - ct.forward * 6f + Vector3.up * 3.5f, ct.position - ct.forward * 3f);
                yield return W(0.3f);
                yield return Shot("28_drift_iz_duman");
                g.rig.manual = false;
            }
            braking = true;
            yield return W(1.5f);
            braking = false;
            // telefon ana ekran
            Hud.phonePage = 0; g.SetState(GameState.Phone);
            yield return W(0.4f);
            yield return Shot("29_telefon");
            Hud.phonePage = 3;
            yield return W(0.3f);
            yield return Shot("29b_galeri_bos");
            g.SetState(GameState.Playing);
            // kamera
            if (PhotoMode.I != null)
            {
                PhotoMode.I.Enter();
                yield return W(0.6f);
                yield return Shot("30_kamera");
                PhotoMode.I.StartCoroutine("Capture");
                yield return W(1.2f);
                yield return Shot("30b_kamera_cekildi");
                PhotoMode.I.Exit();
                L("fotograf sayisi: " + PhotoMode.Files().Length);
                Hud.phonePage = 3; g.SetState(GameState.Phone);
                yield return W(0.5f);
                yield return Shot("31_galeri");
                g.SetState(GameState.Playing);
            }
            // gelen arama
            Calls.Make("Selin", null, "Selin: Alo Ceyo? Bu bir test araması. Duyuyor musun?", "Selin: Tamam, görüşürüz!");
            yield return W(0.6f);
            yield return Shot("32_arama_zil");
            yield return W(2.5f);
            yield return Shot("33_arama_konusma");
            yield return W(8f);
            // ayarlar
            Hud.menuPage = 1; g.SetState(GameState.Paused);
            for (int t = 0; t < 3; t++)
            {
                Hud.setTab = t;
                yield return W(0.4f);
                yield return Shot("34_ayarlar_" + t);
            }
            // Ingilizce
            Ayarlar.en = true;
            Hud.setTab = 2;
            yield return W(0.3f);
            yield return Shot("35_ayarlar_en");
            Hud.menuPage = 0;
            yield return W(0.3f);
            yield return Shot("35b_menu_en");
            g.SetState(GameState.Playing);
            Hud.phonePage = 0; g.SetState(GameState.Phone);
            yield return W(0.3f);
            yield return Shot("35c_telefon_en");
            g.SetState(GameState.Playing);
            Ayarlar.en = false;
            // yukleme ekrani / acilis gorseli icin arayuzsuz temiz goruntu (ULTRA)
            {
                g.ApplyQuality(3);
                Hud hud = g.GetComponent<Hud>();
                if (hud != null) hud.enabled = false;
                Vector3 c0 = City.Node(3, 3);
                Cam(c0 + new Vector3(-24f, 6.5f, -30f), c0 + new Vector3(4f, 1.5f, 6f));
                yield return W(2.5f);
                yield return Shot("37_arkaplan_a");
                Vector3 c1 = City.Node(2, 4);
                Cam(c1 + new Vector3(18f, 3.2f, -22f), c1 + new Vector3(-2f, 1.2f, 4f));
                yield return W(2.5f);
                yield return Shot("37_arkaplan_b");
                if (hud != null) hud.enabled = true;
                g.rig.manual = false;
            }
            // acilis menusu
            g.ToTitle();
            yield return W(2f);
            yield return Shot("36_acilis_menusu");
            Hud.menuPage = 3;
            yield return W(0.5f);
            yield return Shot("36b_menu_hesap");
            Hud.menuPage = 4;
            yield return W(0.5f);
            yield return Shot("36c_menu_online");
            Hud.menuPage = 0;
            g.StartPlay();
            yield return W(0.5f);
        }

        void Update()
        {
            Game g = Game.I;
            if (driftTest && g != null && g.inCar && g.car != null)
            {
                g.car.throttle = 1f;
                g.car.handbrake = 1f;
                g.car.steer = 1f;
            }
            if (tOn && g != null && g.inCar && g.car != null)
            {
                g.car.throttle = tThr; g.car.brake = tBrk; g.car.steer = tStr; g.car.handbrake = 0f;
            }
            if (braking && g != null && g.inCar && g.car != null)
            {
                g.car.throttle = 0f;
                g.car.brake = 1f;
            }
            if (drive && g != null && g.inCar && g.car != null)
            {
                g.car.throttle = 1f;
                g.car.brake = 0f;
                g.car.handbrake = 0f;
            }
        }
    }
}
