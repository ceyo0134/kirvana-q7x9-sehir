using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Yeni ozelliklerin ortak yardimcilari (ayar anahtarlari, ekranda kisa yazi, isinlanma).</summary>
    public static class Yeni
    {
        public static bool Flag(string k, bool def) { return PlayerPrefs.GetInt("yf_" + k, def ? 1 : 0) == 1; }
        public static void SetFlag(string k, bool on) { PlayerPrefs.SetInt("yf_" + k, on ? 1 : 0); }
        public static void Toggle(string k, bool def) { SetFlag(k, !Flag(k, def)); }

        static readonly List<string> toasts = new List<string>();
        static float toastT;
        public static void Toast(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            toasts.Add(s);
            if (toasts.Count > 4) toasts.RemoveAt(0);
            toastT = 3.2f;
        }
        public static void TickToast(float dt) { if (toastT > 0f) { toastT -= dt; if (toastT <= 0f) toasts.Clear(); } }
        public static List<string> Toasts { get { return toasts; } }

        public static void Reward(int cenox, int xp, string text)
        {
            Game g = Game.I;
            if (g == null) return;
            if (cenox != 0) g.AddMoney(cenox);
            if (xp > 0) Basarim.AddXp(xp);
            Toast(text + (cenox > 0 ? "  +" + Util.Money(cenox) : ""));
            if (cenox > 0 && Sfx.cash != null) Sfx.UI(Sfx.cash, 0.45f);
        }

        public static bool Pay(int n)
        {
            Game g = Game.I;
            if (g == null || g.money < n) { Toast(Loc.T("Yeterli Cenox yok.")); return false; }
            g.AddMoney(-n);
            return true;
        }

        /// <summary>Oyuncuyu (arabadaysa arabayla) bir noktaya isinlar.</summary>
        public static void Teleport(Vector3 p, float yaw)
        {
            Game g = Game.I;
            if (g == null) return;
            float gy = Roads.GroundAt(p);
            p.y = Mathf.Max(p.y, gy);
            if (g.inCar && g.car != null)
            {
                Vehicle v = g.car;
                v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero;
                v.transform.position = p + Vector3.up * 0.8f;
                v.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else if (g.player != null) g.player.Teleport(p + Vector3.up * 0.3f, yaw);
            if (g.rig != null) g.rig.SnapBehind();
        }

        public static bool Offline { get { return !Online.InRoom; } }
        public static Vehicle Car { get { Game g = Game.I; return g != null && g.inCar && g.car != null ? g.car : null; } }
    }

    /// <summary>
    /// 30 yeni surus/oyun mekanigi. Hepsi hafif: kare basina birkac karsilastirma, agir islemler 0.1-0.25 sn'de bir.
    /// Ayarlar ve dugmeler: telefon > Yenilikler > MEKANİK.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class YeniMekanik : MonoBehaviour
    {
        public static YeniMekanik I;

        public static readonly string[] Names =
        {
            "Yakıt sistemi", "Hız sabitleyici", "Hız sınırlayıcı", "Kalkış kontrolü", "Kilometre sayacı",
            "Yakın geçiş bonusu", "Ters yön bonusu", "Drift zinciri", "0-100 km/s ölçer", "402 m ölçer",
            "Araba hız rekorları", "Park sensörü", "Ağır çekim", "Araba zıplatma", "Motor ısınması",
            "Arabayı düzelt", "Günlük görevler", "Temiz sürüş serisi", "Durum paneli", "Egzoz patlatma",
            "Saatlik maaş", "Araç sigortası", "Gece sürüş XP", "Hız tutkunu", "Polis kaçış bonusu",
            "Kamera sarsıntısı", "Sinematik kamera", "Yol yardımı", "İstatistikler", "Yağmur ustası",
        };

        // ---- durum
        public float fuel = 1f, heat;
        public bool overheated, cruise, launchArmed;
        public float cruiseKmh, limitKmh;
        public float odoTrip;
        float odoSave, launchT, boostT, hopCd, slowT, slowCd, cineT, cineAng;
        float t0_100 = -1f, tQ = -1f, qDist;
        public string last0_100 = "", lastQuarter = "";
        float nmTick, wwTick, wwTime, parkTick, beepT, cleanT, speedLoverT, salaryT, nightMeters, helpMeters, upsideT;
        int lastStars; int maxStarsRun;
        float lastDriftT = -10f; int driftChain;
        float prevThrottle;
        GameObject flame; float flameT;
        Vehicle flameCar;
        bool wasExploded;
        readonly Dictionary<int, float> nmSeen = new Dictionary<int, float>();
        readonly List<KeyValuePair<Vehicle, float>> nmPending = new List<KeyValuePair<Vehicle, float>>();

        public static float Odo { get { return PlayerPrefs.GetFloat("y_odo", 0f); } }
        public static int Stat(string k) { return PlayerPrefs.GetInt("ys_" + k, 0); }
        public static void StatAdd(string k, int n) { PlayerPrefs.SetInt("ys_" + k, Stat(k) + n); }

        void Awake()
        {
            I = this;
            fuel = PlayerPrefs.GetFloat("y_yakit", 1f);
            limitKmh = PlayerPrefs.GetFloat("y_limit", 0f);
            salaryT = 600f;
        }

        // ---------------------------------------------------------------- dis kancalar
        public void OnDrift(float score)
        {
            if (Time.time - lastDriftT < 4f) driftChain++; else driftChain = 1;
            lastDriftT = Time.time;
            if (!Yeni.Flag("drift_zincir", true) || driftChain < 2) return;
            float k = 0.2f * (driftChain - 1) * (RainBonus ? 2f : 1f);
            if (YeniHarita.I != null && YeniHarita.I.InDriftZone(Game.I.PlayerPos)) k += 0.5f;
            int r = Mathf.Clamp(Mathf.RoundToInt(score * k / 10f) * 10, 0, 5000);
            if (r > 0) Yeni.Reward(r, 5 * driftChain, Loc.T("DRİFT ZİNCİRİ") + " x" + driftChain);
        }

        bool RainBonus { get { return Yeni.Flag("yagmur", true) && Hava.Rain > 0.5f; } }

        // ---------------------------------------------------------------- dugmeler (Yenilikler uygulamasindan)
        public void ToggleCruise()
        {
            Vehicle v = Yeni.Car;
            if (v == null) { Yeni.Toast(Loc.T("Önce arabaya bin.")); return; }
            cruise = !cruise;
            cruiseKmh = Mathf.Max(30f, v.Speed * 3.6f);
            Yeni.Toast(cruise ? Loc.T("Hız sabitleyici:") + " " + Mathf.RoundToInt(cruiseKmh) + " km/s" : Loc.T("Hız sabitleyici kapandı"));
        }

        public void CycleLimit()
        {
            float[] opts = { 0f, 50f, 90f, 120f, 160f };
            int i = System.Array.IndexOf(opts, limitKmh);
            limitKmh = opts[(i + 1) % opts.Length];
            PlayerPrefs.SetFloat("y_limit", limitKmh);
        }

        public void SlowMo()
        {
            if (!Yeni.Offline) { Yeni.Toast(Loc.T("Ağır çekim online'da kapalı.")); return; }
            if (slowCd > 0f) { Yeni.Toast(Loc.T("Ağır çekim hazır değil:") + " " + Mathf.CeilToInt(slowCd) + " sn"); return; }
            slowT = 4f; slowCd = 25f;
        }

        public void Hop()
        {
            Vehicle v = Yeni.Car;
            if (v == null || !Yeni.Offline) { Yeni.Toast(Loc.T("Zıplatma sadece offline ve arabada.")); return; }
            if (hopCd > 0f || !v.Grounded) return;
            hopCd = 3f;
            v.rb.AddForce(v.transform.up * v.rb.mass * 6.5f, ForceMode.Impulse);
        }

        public void Flip()
        {
            Vehicle v = Yeni.Car;
            if (v == null) return;
            Vector3 f = Util.Flat(v.transform.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            v.rb.velocity = Vector3.zero; v.rb.angularVelocity = Vector3.zero;
            v.transform.position += Vector3.up * 1.3f;
            v.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            upsideT = 0f;
        }

        public void Cinematic()
        {
            if (Yeni.Car == null || TourBot.Active) return;
            cineT = 8f; cineAng = 0f;
            Game.I.rig.manual = true;
        }

        public void Refuel(bool paid)
        {
            if (paid && !Yeni.Pay(400)) return;
            fuel = 1f; PlayerPrefs.SetFloat("y_yakit", fuel);
            Yeni.Toast(Loc.T("Depo doldu."));
        }

        public void BuyInsurance()
        {
            if (PlayerPrefs.GetInt("y_sigorta", 0) == 1) { Yeni.Toast(Loc.T("Zaten sigortalısın.")); return; }
            if (!Yeni.Pay(5000)) return;
            PlayerPrefs.SetInt("y_sigorta", 1);
            Yeni.Toast(Loc.T("Araç sigortası alındı: araban patlarsa 3.000 Cenox geri alırsın."));
        }

        // ---------------------------------------------------------------- gunluk gorevler
        public static readonly string[] DailyNames = { "5 km araba sür", "5 yakın geçiş yap", "180 km/s'ye çık", "3 drift zinciri yap", "2 hız kamerasından geç", "1 Ceyo jetonu topla" };
        static readonly float[] DailyGoal = { 5000f, 5f, 180f, 3f, 2f, 1f };
        public static int DayKey { get { System.DateTime d = System.DateTime.Now; return d.Year * 1000 + d.DayOfYear; } }
        public static int[] DailyToday()
        {
            int k = DayKey;
            int a = k % 6, b = (k / 7 + 2) % 6; if (b == a) b = (a + 1) % 6;
            int c = (a + b + 1) % 6; while (c == a || c == b) c = (c + 1) % 6;
            return new[] { a, b, c };
        }
        public static float DailyProg(int i) { return PlayerPrefs.GetInt("y_dg_day", 0) == DayKey ? PlayerPrefs.GetFloat("y_dg_" + i, 0f) : 0f; }
        public static float DailyGoalOf(int i) { return DailyGoal[i]; }
        public static bool DailyDone(int i) { return PlayerPrefs.GetInt("y_dg_day", 0) == DayKey && PlayerPrefs.GetInt("y_dgd_" + i, 0) == 1; }
        public static void DailyAdd(int i, float n, bool max = false)
        {
            if (!Yeni.Flag("gunluk", true)) return;
            int[] t = DailyToday();
            if (System.Array.IndexOf(t, i) < 0) return;
            if (PlayerPrefs.GetInt("y_dg_day", 0) != DayKey)
            {
                PlayerPrefs.SetInt("y_dg_day", DayKey);
                for (int j = 0; j < 6; j++) { PlayerPrefs.SetFloat("y_dg_" + j, 0f); PlayerPrefs.SetInt("y_dgd_" + j, 0); }
            }
            if (PlayerPrefs.GetInt("y_dgd_" + i, 0) == 1) return;
            float v = max ? Mathf.Max(PlayerPrefs.GetFloat("y_dg_" + i, 0f), n) : PlayerPrefs.GetFloat("y_dg_" + i, 0f) + n;
            PlayerPrefs.SetFloat("y_dg_" + i, v);
            if (v >= DailyGoal[i])
            {
                PlayerPrefs.SetInt("y_dgd_" + i, 1);
                Yeni.Reward(3000, 80, Loc.T("GÜNLÜK GÖREV:") + " " + Loc.T(DailyNames[i]));
                Bildirim.Push("isler", "Günlük görev", DailyNames[i] + " ✓", 0);
            }
        }

        // ---------------------------------------------------------------- ana dongu
        void Update()
        {
            Game g = Game.I;
            float dt = Time.unscaledDeltaTime;
            Yeni.TickToast(dt);
            if (g == null || g.player == null) return;
            if (slowCd > 0f) slowCd -= dt;
            if (slowT > 0f)
            {
                slowT -= dt;
                if (g.state == GameState.Playing && Yeni.Offline) Time.timeScale = slowT > 0f ? 0.4f : 1f;
                else { slowT = 0f; if (g.state == GameState.Playing) Time.timeScale = 1f; }
            }
            if (g.state != GameState.Playing) return;
            float gdt = Time.deltaTime;
            if (hopCd > 0f) hopCd -= gdt;

            // saatlik maas (oynanan 10 dk)
            if (Yeni.Flag("maas", true) && (salaryT -= dt) <= 0f)
            {
                salaryT = 600f;
                int s = 500 + Basarim.Level * 100;
                Yeni.Reward(s, 20, Loc.T("MAAŞ YATTI"));
                Bildirim.Push("banka", "Maaş", Util.Money(s), 0);
            }
            // polis kacis bonusu
            if (Wanted.I != null)
            {
                int st = Wanted.I.stars;
                if (st > 0) maxStarsRun = Mathf.Max(maxStarsRun, st);
                if (lastStars > 0 && st == 0 && Yeni.Flag("kacis", true) && maxStarsRun > 0) { Yeni.Reward(maxStarsRun * 1000, maxStarsRun * 30, Loc.T("POLİSTEN KAÇTIN!")); StatAdd("kacis", 1); maxStarsRun = 0; }
                if (st == 0) maxStarsRun = 0;
                lastStars = st;
            }

            Vehicle v = Yeni.Car;
            if (v == null) { cruise = false; launchArmed = false; t0_100 = -1f; tQ = -1f; return; }
            float sp = v.Speed, kmh = sp * 3.6f, fwd = v.ForwardSpeed;

            // kilometre + XP + yol yardimi
            float dm = sp * gdt;
            odoTrip += dm; odoSave += dm;
            DailyAdd(0, dm);
            if (odoSave > 200f) { PlayerPrefs.SetFloat("y_odo", Odo + odoSave); odoSave = 0f; PlayerPrefs.SetFloat("y_yakit", fuel); }
            if (Gece.IsNight && Yeni.Flag("gece_xp", true)) { nightMeters += dm; if (nightMeters > 1000f) { nightMeters = 0f; Yeni.Reward(0, 20, Loc.T("Gece sürüşü +20 XP")); } }
            if (Yeni.Flag("yol_yardim", true)) { helpMeters += dm; if (helpMeters > 50000f) { helpMeters = 0f; v.health = Mathf.Min(1000f, v.health + 150f); Yeni.Toast(Loc.T("Yol yardımı: 50 km doldu, motor biraz tamir edildi.")); } }

            // hiz rekoru
            string mk = "y_top_" + (v.def != null ? v.def.model : "?");
            if (kmh > PlayerPrefs.GetFloat(mk, 0f) + 0.5f) PlayerPrefs.SetFloat(mk, kmh);
            DailyAdd(2, kmh, true);
            if (kmh > 150f && Yeni.Flag("hiz_tutkun", true)) { speedLoverT += gdt; if (speedLoverT > 10f) { speedLoverT = 0f; Yeni.Reward(50, 15, Loc.T("HIZ TUTKUNU")); } } else speedLoverT = 0f;

            // yakit
            if (Yeni.Flag("yakit", false))
            {
                fuel = Mathf.Max(0f, fuel - gdt * (0.0006f + Mathf.Max(0f, v.throttle) * 0.0022f));
                if (fuel <= 0f) v.throttle = Mathf.Min(v.throttle, 0f);
            }
            // yakit bitme ozelligi kapaliyken: ibre yine gercek tuketimi gosterir (yavas), araba yolda kalmaz
            else fuel = Mathf.Max(0.07f, fuel - gdt * (0.00005f + Mathf.Abs(v.throttle) * 0.00022f));
            // motor isinmasi
            if (Yeni.Flag("isinma", false))
            {
                bool hard = v.throttle > 0.5f && v.def != null && fwd > v.def.maxSpeed / 3.6f * 0.8f;
                heat = Mathf.Clamp01(heat + gdt * (hard ? 0.035f : -(0.02f + Hava.Rain * 0.02f)));
                if (heat >= 1f && !overheated) { overheated = true; Yeni.Toast(Loc.T("Motor ısındı! Biraz yavaşla.")); }
                if (overheated && heat < 0.6f) overheated = false;
                if (overheated) v.throttle = Mathf.Min(v.throttle, 0.5f);
            }
            else { heat = 0f; overheated = false; }

            // hiz sabitleyici / sinirlayici
            if (cruise)
            {
                if (Hud.brake) cruise = false;
                else if (!Hud.gas) v.throttle = kmh < cruiseKmh - 1f ? 1f : (kmh > cruiseKmh + 1.5f ? 0f : 0.35f);
            }
            if (limitKmh > 0f && kmh > limitKmh) v.throttle = Mathf.Min(v.throttle, 0f);

            // kalkis kontrolu
            if (Yeni.Flag("kalkis", true))
            {
                if (sp < 1f && Hud.gas && Hud.brake) { launchT += gdt; v.throttle = 0f; v.brake = 1f; if (launchT > 1f && !launchArmed) { launchArmed = true; Yeni.Toast(Loc.T("KALKIŞ KONTROLÜ HAZIR — freni bırak!")); } }
                else
                {
                    if (launchArmed && Hud.gas && !Hud.brake) { boostT = 1.5f; Yeni.Toast(Loc.T("KALKIŞ!")); }
                    launchArmed = false; launchT = 0f;
                }
            }

            // 0-100 ve 402 m
            if (Yeni.Flag("olcer", true))
            {
                if (sp < 0.4f) { t0_100 = 0f; tQ = 0f; qDist = 0f; }
                else
                {
                    if (t0_100 >= 0f) { t0_100 += gdt; if (kmh >= 100f) { Finish0100(t0_100); t0_100 = -1f; } else if (t0_100 > 25f) t0_100 = -1f; }
                    if (tQ >= 0f) { tQ += gdt; qDist += dm; if (qDist >= 402f) { FinishQuarter(tQ, kmh); tQ = -1f; } else if (tQ > 40f) tQ = -1f; }
                }
            }

            // yakin gecis (0.1 sn'de bir)
            nmTick -= gdt;
            if (nmTick <= 0f && Yeni.Flag("yakin_gecis", true)) { nmTick = 0.1f; NearMiss(v, sp); }
            // ters yon
            wwTick -= gdt;
            if (wwTick <= 0f && Yeni.Flag("ters_yon", true)) { wwTick = 0.25f; WrongWay(v, sp); }
            // temiz surus
            if (Yeni.Flag("temiz", true))
            {
                if (Time.time - v.lastHitTime < 0.5f) cleanT = 0f;
                else if (sp > 8f) { cleanT += gdt; if (cleanT >= 60f) { cleanT = 0f; StatAdd("temiz", 1); int n = Mathf.Min(Stat("temiz"), 10); Yeni.Reward(100 * n, 10, Loc.T("TEMİZ SÜRÜŞ: 1 dk kazasız")); } }
            }
            // park sensoru
            if (Yeni.Flag("park", true) && fwd < -0.3f)
            {
                parkTick -= gdt;
                if (parkTick <= 0f)
                {
                    parkTick = 0.2f;
                    Vector3 o = v.transform.position + Vector3.up * 0.6f - v.transform.forward * (v.length * 0.5f - 0.1f);
                    RaycastHit h;
                    float d = 99f;
                    if (Physics.Raycast(o, -v.transform.forward, out h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody != v.rb) d = h.distance;
                    if (d < 3f) { beepT -= 0.2f; if (beepT <= 0f) { beepT = Mathf.Lerp(0.05f, 0.8f, d / 3f); if (Sfx.pickup != null) Sfx.UI(Sfx.pickup, 0.25f); } }
                }
            }
            // devrilme
            if (v.transform.up.y < 0.25f && sp < 2f) upsideT += gdt; else upsideT = 0f;
            // sigorta
            if (v.exploded && !wasExploded && PlayerPrefs.GetInt("y_sigorta", 0) == 1) Yeni.Reward(3000, 0, Loc.T("SİGORTA ÖDEDİ"));
            wasExploded = v.exploded;
            // egzoz patlatma
            if (Yeni.Flag("egzoz", true) && prevThrottle > 0.8f && v.throttle <= 0.05f && fwd > 18f && Random.value < 0.7f) Backfire(v);
            prevThrottle = v.throttle;
            if (flame != null && flameT > 0f) { flameT -= gdt; if (flameT <= 0f) flame.SetActive(false); }
        }

        void FixedUpdate()
        {
            Vehicle v = Yeni.Car;
            if (v == null || boostT <= 0f) return;
            boostT -= Time.fixedDeltaTime;
            if (v.Grounded) v.rb.AddForce(v.transform.forward * v.rb.mass * 5f, ForceMode.Force);
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.cam == null) return;
            Vehicle v = Yeni.Car;
            if (cineT > 0f)
            {
                cineT -= Time.unscaledDeltaTime;
                if (v == null || g.state != GameState.Playing || cineT <= 0f) { cineT = 0f; g.rig.manual = false; g.rig.SnapBehind(); }
                else
                {
                    cineAng += Time.unscaledDeltaTime * 30f;
                    Vector3 c = v.transform.position + Vector3.up * 1f;
                    Vector3 off = Quaternion.Euler(0f, cineAng, 0f) * new Vector3(0f, 1.6f, -v.length - 3f);
                    g.cam.transform.position = c + off;
                    g.cam.transform.rotation = Quaternion.LookRotation(c - g.cam.transform.position);
                }
                return;
            }
            if (v != null && Yeni.Flag("sarsinti", false) && !CameraRig.inside && g.state == GameState.Playing)
            {
                float k = Mathf.Clamp01((v.Speed - 30f) / 40f);
                if (k > 0f && !Ayarlar.CalmCamera) g.cam.transform.position += Random.insideUnitSphere * 0.035f * k;
            }
        }

        void Finish0100(float t)
        {
            last0_100 = t.ToString("0.00") + " sn";
            float best = PlayerPrefs.GetFloat("y_best0100", 99f);
            bool rec = t < best;
            if (rec) PlayerPrefs.SetFloat("y_best0100", t);
            Yeni.Toast("0-100: " + last0_100 + (rec ? "  " + Loc.T("YENİ REKOR!") : ""));
            if (YeniOnline.I != null) YeniOnline.I.OnMetric(3, 100f / Mathf.Max(0.5f, t));
        }

        void FinishQuarter(float t, float kmh)
        {
            lastQuarter = t.ToString("0.00") + " sn @ " + Mathf.RoundToInt(kmh) + " km/s";
            float best = PlayerPrefs.GetFloat("y_bestq", 99f);
            bool rec = t < best;
            if (rec) PlayerPrefs.SetFloat("y_bestq", t);
            Yeni.Toast("402 m: " + lastQuarter + (rec ? "  " + Loc.T("YENİ REKOR!") : ""));
        }

        void NearMiss(Vehicle v, float sp)
        {
            float now = Time.time;
            for (int i = nmPending.Count - 1; i >= 0; i--)
            {
                if (now - nmPending[i].Value < 0.8f) continue;
                if (now - v.lastHitTime > 1.2f)
                {
                    int combo = ++nmCombo;
                    int r = (100 + 50 * Mathf.Min(combo - 1, 6)) * (RainBonus ? 2 : 1);
                    Yeni.Reward(r, 5, Loc.T("YAKIN GEÇİŞ") + (combo > 1 ? " x" + combo : ""));
                    StatAdd("yakin", 1); DailyAdd(1, 1f);
                    if (YeniOnline.I != null) YeniOnline.I.OnMetric(2, 1f);
                    nmComboT = now;
                }
                nmPending.RemoveAt(i);
            }
            if (now - nmComboT > 5f) nmCombo = 0;
            if (sp < 16f) return;
            Vector3 p = v.transform.position;
            for (int i = 0; i < Vehicle.All.Count; i++)
            {
                Vehicle o = Vehicle.All[i];
                if (o == null || o == v || o.isParked) continue;
                Vector3 d = o.transform.position - p;
                if (d.sqrMagnitude > 16f) continue;
                if ((o.rb != null ? (o.rb.velocity - v.rb.velocity).magnitude : sp) < 8f) continue;
                int id = o.GetInstanceID();
                float seen;
                if (nmSeen.TryGetValue(id, out seen) && now - seen < 3f) continue;
                nmSeen[id] = now;
                nmPending.Add(new KeyValuePair<Vehicle, float>(o, now));
            }
            if (nmSeen.Count > 64) nmSeen.Clear();
        }
        int nmCombo; float nmComboT;

        void WrongWay(Vehicle v, float sp)
        {
            if (sp < 14f) { wwTime = 0f; return; }
            Vector3 rp, dir; float hw;
            Vector3 p = v.transform.position;
            if (!Roads.Nearest(p, 14f, out rp, out dir, out hw)) { wwTime = 0f; return; }
            Vector3 off = Util.Flat(p - rp);
            if (off.magnitude > hw || off.magnitude < 1.2f) { wwTime = 0f; return; }
            float side = Vector3.Cross(dir, off).y, along = Vector3.Dot(v.rb.velocity, dir);
            bool wrong = (side > 0f && along < 0f) || (side < 0f && along > 0f);
            if (!wrong) { wwTime = 0f; return; }
            wwTime += 0.25f;
            if (wwTime >= 3f) { wwTime = 0f; Yeni.Reward(150, 8, Loc.T("TERS YÖN: 3 sn")); StatAdd("ters", 1); }
        }

        void Backfire(Vehicle v)
        {
            if (flame == null || flameCar != v)
            {
                if (flame != null) Destroy(flame);
                flameCar = v;
                flame = Prims.Part(PrimitiveType.Sphere, v.transform, new Vector3(v.width * 0.25f, 0.45f, -v.length * 0.5f - 0.1f), new Vector3(0.35f, 0.25f, 0.5f), Mats.Emit(new Color(1f, 0.5f, 0.1f), 3f));
                flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            flame.SetActive(true); flameT = 0.08f;
            if (Sfx.gun != null) Sfx.Play(Sfx.gun, v.transform.position, 0.12f);
        }

        // ---------------------------------------------------------------- ekran
        GUIStyle ts, ps, bs;
        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || Hud.hideAll || g.state != GameState.Playing) return;
            float S = Screen.height / 720f;
            if (ts == null || ts.fontSize != (int)(22 * S))
            {
                ts = new GUIStyle(GUI.skin.label) { fontSize = (int)(22 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                ps = new GUIStyle(GUI.skin.label) { fontSize = (int)(15 * S), fontStyle = FontStyle.Bold };
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(18 * S), fontStyle = FontStyle.Bold };
            }
            List<string> tl = Yeni.Toasts;
            for (int i = 0; i < tl.Count; i++)
            {
                Rect r = new Rect(Screen.width * 0.5f - 300 * S, Screen.height * 0.62f - (tl.Count - i) * 34 * S, 600 * S, 32 * S);
                GUI.color = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(r.x + 2 * S, r.y + 2 * S, r.width, r.height), tl[i], ts);
                GUI.color = new Color(1f, 0.9f, 0.35f); GUI.Label(r, tl[i], ts);
            }
            GUI.color = Color.white;
            Vehicle v = Yeni.Car;
            if (v == null) return;
            if (Yeni.Flag("panel", false))
            {
                Rect r = new Rect(14 * S, Screen.height - 300 * S, 230 * S, 78 * S);
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                string s = (Yeni.Flag("yakit", false) ? Loc.T("Yakıt") + " %" + Mathf.RoundToInt(fuel * 100f) + "   " : "") + (Yeni.Flag("isinma", false) ? Loc.T("Isı") + " %" + Mathf.RoundToInt(heat * 100f) : "");
                GUI.Label(new Rect(r.x + 8 * S, r.y + 4 * S, r.width, 24 * S), s, ps);
                GUI.Label(new Rect(r.x + 8 * S, r.y + 26 * S, r.width, 24 * S), Loc.T("Yolculuk") + " " + (odoTrip / 1000f).ToString("0.0") + " km" + (cruise ? "  · SABİT " + Mathf.RoundToInt(cruiseKmh) : "") + (limitKmh > 0 ? "  · ≤" + limitKmh : ""), ps);
                GUI.Label(new Rect(r.x + 8 * S, r.y + 48 * S, r.width, 24 * S), Loc.T("Can") + " %" + Mathf.RoundToInt(v.health / 10f) + "   " + Loc.T("Kir") + " %" + Mathf.RoundToInt(v.dirt * 100f), ps);
            }
            if (upsideT > 2f) Hud.DugmeVar();
            if (upsideT > 2f && GUI.Button(new Rect(Screen.width * 0.5f - 120 * S, Screen.height * 0.35f, 240 * S, 60 * S), Loc.T("ARABAYI DÜZELT"), bs)) Flip();
            if (Yeni.Flag("yakit", false) && fuel < 0.15f)
            {
                GUI.color = fuel <= 0f ? Color.red : new Color(1f, 0.6f, 0.2f);
                GUI.Label(new Rect(Screen.width * 0.5f - 200 * S, Screen.height * 0.28f, 400 * S, 30 * S), fuel <= 0f ? Loc.T("YAKIT BİTTİ! Benzinliğe git ya da telefondan yakıt çağır.") : Loc.T("Yakıt azaldı"), ts);
                GUI.color = Color.white;
            }
        }
    }
}
