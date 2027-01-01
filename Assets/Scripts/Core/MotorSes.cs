using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Motor sesi: her motorun cesitli devirlerdeki donguleri (gazda / gaz kesik) devire ve yuke gore birbirine karisir.
    /// Vites gecisleri, devir kesici, turbo birakma, lastik ciglikligi ve ruzgar/yol sesi de burada.
    /// </summary>
    public class MotorSes : MonoBehaviour
    {
        class Set { public float idle, red; public float[] on, off; public AudioClip[] onC, offC; public bool tekYuk; }

        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        static readonly List<string> sira = new List<string>();

        static Set Yukle(string m)
        {
            Set s;
            if (sets.TryGetValue(m, out s)) { sira.Remove(m); sira.Add(m); return s; }
            s = new Set();
            switch (m)
            {
                case "v8": s.idle = 690f; s.red = 6500f; s.on = new[] { 1200f, 1450f, 1800f, 2500f, 3200f, 4000f, 4800f, 6300f }; s.off = new[] { 1200f, 1800f, 2850f, 4000f, 6300f }; break;
                case "v12": s.idle = 1406f; s.red = 9000f; s.on = new[] { 1900f, 2500f, 2850f, 3600f, 4450f, 5900f, 7000f, 8900f }; s.off = new[] { 1900f, 2850f, 4000f, 5900f, 8900f }; break;
                case "lfa": s.idle = 901f; s.red = 9000f; s.on = new[] { 1300f, 1600f, 2350f, 2800f, 3700f, 5100f, 6700f, 8800f }; s.off = new[] { 1300f, 2000f, 3200f, 5600f, 8800f }; break;
                case "gt3": s.idle = 923f; s.red = 9000f; s.on = new[] { 1400f, 1700f, 2450f, 2900f, 3800f, 5300f, 6800f, 8800f }; s.off = new[] { 1400f, 2100f, 3300f, 5800f, 8800f }; break;
                case "f136": s.idle = 1058f; s.red = 8800f; s.on = new[] { 1300f, 1600f, 2350f, 2800f, 3700f, 5100f, 6700f, 8800f }; s.off = new[] { 1300f, 2000f, 3200f, 5600f, 8800f }; break;
                case "i6": s.idle = 1023f; s.red = 6800f; s.on = new[] { 1300f, 1700f, 1950f, 2500f, 3150f, 4200f, 5000f, 6400f }; s.off = new[] { 1300f, 1950f, 2800f, 4200f, 6400f }; break;
                case "boxer": s.idle = 750f; s.red = 6700f; s.on = new[] { 1000f, 1300f, 1700f, 2200f, 2800f, 3900f, 4750f, 6400f }; s.off = new[] { 1000f, 1500f, 2500f, 3900f, 6400f }; break;
                case "i4": s.idle = 748f; s.red = 8300f; s.on = new[] { 1000f, 1300f, 1950f, 2550f, 3300f, 4300f, 6300f, 8200f }; s.off = new[] { 1000f, 1700f, 2900f, 4900f, 8200f }; break;
                case "dizel": s.idle = 620f; s.red = 2500f; s.on = new[] { 830f }; break;
                default: m = "r4"; s.idle = 780f; s.red = 6300f; s.on = new[] { 761f, 2489f, 3474f, 4380f, 5841f }; break;
            }
            if (s.off == null)
            {
                s.tekYuk = true;
                s.onC = new AudioClip[s.on.Length];
                for (int i = 0; i < s.on.Length; i++) s.onC[i] = Sfx.Clip(m == "dizel" ? "motor_dizel" : "motor_r4_" + i);
            }
            else
            {
                AudioClip idle = Sfx.Clip("motor_" + m + "_idle");
                s.onC = Dizi(m, "on", ref s.on, s.idle, idle);
                s.offC = Dizi(m, "off", ref s.off, s.idle, idle);
            }
            sets[m] = s; sira.Add(m);
            if (sira.Count > 2)   // bellekte en fazla 2 motor
            {
                Set e = sets[sira[0]]; sets.Remove(sira[0]); sira.RemoveAt(0);
                foreach (AudioClip c in e.onC) if (c != null) Resources.UnloadAsset(c);
                if (e.offC != null) foreach (AudioClip c in e.offC) if (c != null) Resources.UnloadAsset(c);
            }
            return s;
        }

        static AudioClip[] Dizi(string m, string t, ref float[] r, float idle, AudioClip idleC)
        {
            AudioClip[] c = new AudioClip[r.Length + 1];
            float[] q = new float[r.Length + 1];
            c[0] = idleC; q[0] = idle;
            for (int i = 0; i < r.Length; i++) { c[i + 1] = Sfx.Clip("motor_" + m + "_" + t + "_" + (int)r[i]); q[i + 1] = r[i]; }
            r = q;
            return c;
        }

        static bool Var(string n, params string[] k) { for (int i = 0; i < k.Length; i++) if (n.IndexOf(k[i], System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }

        /// <summary>Arabaya uygun motor. null = motoru yok (bisiklet, elektrikli).</summary>
        public static string Tip(CarDef d)
        {
            if (d == null) return "r4";
            string m = d.model ?? "", n = d.name ?? "";
            if (m == "p_bisiklet" || Var(n, "Ionik")) return null;
            if (m == "p_motor") return "i4";
            if (m == "p_scooter") return "r4";
            if (m == "p_tir" || m == "p_cekici" || m == "sehir_otobus" || m == "merk_kurier") return "dizel";
            if (Var(n, "Mugatti", "Kountach", "FXX", "Taurino", "Stella Vortex")) return "v12";
            if (Var(n, "Estoke", "Arrow Strale")) return "lfa";
            if (Var(n, "Borsche")) return "gt3";
            if (Var(n, "Zubaru")) return "boxer";
            if (Var(n, "Gerrari", "Corvallo", "McLarren", "Koenigzegg", "Gumbert", "Korvette C8", "M3 E92")) return "f136";
            if (Var(n, "M3 GTR", "Mustank", "Kamaro", "Malibo", "Bontiac", "Badillac", "Khrysler", "GT40", "Vyper", "DTM", "C63", "SLS", "Roadster 00", "Kervan", "Kas\u0131rga", "Bozkurt", "Bizon", "Saray", "Kumkral")) return "v8";
            if (Var(n, "370Z", "Skylane", "BNW", "Bavaro", "Nisora", "XJ", "DB5", "300 SL", "Golv R32", "NXS", "Poyraz", "Polastar")) return "i6";
            if (Var(n, "Silvea", "RX-7", "Lanser", "190E", "Fiesto", "Starian", "Avdi", "Vizyon", "R\u00fczgar", "Lodos")) return "i4";
            if (m.StartsWith("g_") && d.maxSpeed > 50f) return "v8";
            return d.maxSpeed > 72f ? "i6" : "r4";
        }

        Vehicle v;
        Set s;
        bool turbolu;
        AudioSource[] a = new AudioSource[4];   // 0-1 gazda, 2-3 gaz kesik
        AudioSource lastik, yol, tek;
        AudioLowPassFilter suz;
        float rpm, yuk, vitesT, gazT, turboCd, sonVol;
        int vites = 1;
        public float Rpm01 { get { return s != null ? Mathf.Clamp01(rpm / s.red) : 0f; } }

        public static MotorSes Kur(Vehicle v)
        {
            GameObject go = new GameObject("motor_ses");
            go.transform.SetParent(v.transform, false);
            MotorSes m = go.AddComponent<MotorSes>();
            m.v = v;
            string tip = Tip(v.def);
            if (tip != null) { m.s = Yukle(tip); m.rpm = m.s.idle; }
            m.turbolu = tip == "i4" || tip == "boxer" || (tip == "i6" && v.def != null && v.def.maxSpeed > 75f);
            for (int i = 0; i < 4; i++) m.a[i] = m.Kaynak(true);
            m.suz = go.AddComponent<AudioLowPassFilter>();
            GameObject dis = new GameObject("yol_ses");
            dis.transform.SetParent(go.transform, false);
            m.lastik = Ekle(dis, Sfx.Clip("lastik")); m.yol = Ekle(dis, Sfx.Clip("ruzgar")); m.tek = Ekle(dis, null);
            return m;
        }

        static AudioSource Ekle(GameObject go, AudioClip c)
        {
            AudioSource x = go.AddComponent<AudioSource>();
            x.playOnAwake = false; x.spatialBlend = 0f; x.volume = 0f; x.loop = c != null; x.clip = c;
            if (c == null) x.volume = 1f;
            return x;
        }
        AudioSource Kaynak(bool loop) { AudioSource x = gameObject.AddComponent<AudioSource>(); x.playOnAwake = false; x.loop = loop; x.spatialBlend = 0f; x.volume = 0f; x.dopplerLevel = 0f; return x; }

        static void Cal(AudioSource x, float vol)
        {
            x.volume = vol;
            if (vol > 0.004f) { if (!x.isPlaying && x.clip != null && x.clip.loadState == AudioDataLoadState.Loaded) { x.time = Random.value * x.clip.length * 0.9f; x.Play(); } }
            else if (x.isPlaying) x.Stop();
        }

        // komsu iki devir dongusunu karistir; cift/tek katman ayri kaynakta durur, boylece gecis duyulmaz
        void Katman(float[] r, AudioClip[] c, int k, float vol, float mul)
        {
            int i = 0;
            while (i < r.Length - 2 && rpm > r[i + 1]) i++;
            if (r.Length == 1) { Ver(a[k], c[0], rpm / r[0] * mul, vol); Cal(a[k + 1], 0f); return; }
            float t = Mathf.Clamp01(Mathf.Log(rpm / r[i]) / Mathf.Log(r[i + 1] / r[i]));
            float va = Mathf.Cos(t * Mathf.PI * 0.5f) * vol, vb = Mathf.Sin(t * Mathf.PI * 0.5f) * vol;
            Ver(a[k + (i & 1)], c[i], rpm / r[i] * mul, va);
            Ver(a[k + ((i + 1) & 1)], c[i + 1], rpm / r[i + 1] * mul, vb);
        }
        static void Ver(AudioSource x, AudioClip c, float pitch, float vol)
        {
            if (x.clip != c) { x.Stop(); x.clip = c; }
            x.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
            Cal(x, vol);
        }

        void OnDisable() { for (int i = 0; i < 4; i++) if (a[i] != null) a[i].Stop(); if (lastik != null) lastik.Stop(); if (yol != null) yol.Stop(); }

        public void Tick(float fwd, float dt)
        {
            float hiz = Mathf.Abs(fwd), gaz = Mathf.Clamp01(Mathf.Abs(v.throttle));
            float kayma = v.SlipAmount;
            bool ic = CameraRig.Icerde;
            if (s != null)
            {
                int n = Mathf.Clamp(v.gearCount > 0 ? v.gearCount : 5, 4, 8);
                float vmax = Mathf.Max(8f, v.def.maxSpeed);
                float ust = vmax * Mathf.Pow((float)vites / n, 0.8f);
                float teker = s.red * 0.96f * hiz / ust;
                if (vitesT > 0f) vitesT -= dt;
                else if (fwd < -0.5f) vites = 1;
                else if (teker > s.red * 0.93f && vites < n) { vites++; vitesT = 0.22f; if (gaz > 0.6f && rpm > s.red * 0.75f) Tek(Sfx.Egzoz(), 0.16f); }
                else if (vites > 1 && s.red * 0.96f * hiz / (vmax * Mathf.Pow((vites - 1f) / n, 0.8f)) < s.red * (gaz > 0.7f ? 0.72f : 0.5f)) { vites--; vitesT = 0.16f; }
                // debriyaj: dusuk hizda motor tekerden bagimsiz doner
                float bosta = Mathf.Lerp(s.idle, s.red * (v.handbrake > 0.5f ? 0.9f : 0.5f), gaz);
                float hedef = hiz < 7f ? Mathf.Max(teker, bosta * (v.handbrake > 0.5f ? 1f : 1f - hiz / 14f)) : teker;
                hedef += kayma * gaz * s.red * 0.18f;                                   // patinaj
                if (hedef > s.red) hedef = s.red * (0.965f + 0.035f * Mathf.Sin(Time.time * 70f));   // devir kesici
                hedef = Mathf.Max(s.idle * (1f + 0.012f * Mathf.Sin(Time.time * 5.3f)), hedef);
                rpm = Mathf.Lerp(rpm, hedef, 1f - Mathf.Exp(-dt * (hedef > rpm ? 9f : 7f)));
                yuk = Mathf.MoveTowards(yuk, vitesT > 0.05f ? 0f : gaz, dt * 7f);

                // turbo: gaz birakinca flutter
                gazT = gaz > 0.7f && rpm > s.red * 0.45f ? gazT + dt : gazT;
                turboCd -= dt;
                if (gaz < 0.2f || vitesT > 0.15f)
                {
                    if (turbolu && gazT > 0.8f && turboCd <= 0f) { Tek(Sfx.Clip("turbo"), 0.3f); turboCd = 1f; }
                    gazT = 0f;
                }

                bool acik = v.engineOn && v.health > 0f;
                float dev = Mathf.Clamp01((rpm - s.idle) / (s.red - s.idle));
                sonVol = Mathf.MoveTowards(sonVol, acik ? 1f : 0f, dt * 4f);
                float vol = sonVol * (0.58f + 0.34f * dev) * v.engineVolMul * (ic ? 0.8f : 1f);
                float mul = v.enginePitchMul > 1.2f ? v.enginePitchMul : Mathf.Lerp(1f, v.enginePitchMul, 0.5f);   // egzoz: biraz daha tok
                if (s.tekYuk) { Katman(s.on, s.onC, 0, Mathf.Min(1f, vol * (0.55f + 0.45f * yuk)), mul); Cal(a[2], 0f); Cal(a[3], 0f); }
                else
                {
                    Katman(s.on, s.onC, 0, Mathf.Min(1f, vol * Mathf.Sin(yuk * Mathf.PI * 0.5f)), mul);
                    Katman(s.off, s.offC, 2, Mathf.Min(1f, vol * 0.8f * Mathf.Cos(yuk * Mathf.PI * 0.5f)), mul);
                }
                suz.cutoffFrequency = (ic ? 1500f : 5500f) + (ic ? 2500f : 14000f) * Mathf.Clamp01(yuk * 0.6f + dev * 0.5f);
            }
            lastik.pitch = Mathf.Lerp(0.82f, 1.08f, Mathf.Clamp01(hiz / 35f));
            Cal(lastik, hiz > 1.5f || gaz > 0.5f ? Mathf.MoveTowards(lastik.volume, Mathf.Clamp01((kayma - 0.18f) * 1.4f) * 0.5f, dt * 4f) : Mathf.MoveTowards(lastik.volume, 0f, dt * 4f));
            float h = Mathf.Clamp01(hiz / 60f);
            yol.pitch = 0.75f + h * 0.5f;
            Cal(yol, h * (0.55f - 0.2f * (1f - h)) * (ic ? 1f : 0.75f));
        }

        void Tek(AudioClip c, float vol) { if (c != null && tek != null) tek.PlayOneShot(c, vol); }
    }

    /// <summary>Yakin trafik arabalarinin motoru, sehir ugultusu, gece bocekleri ve ayak sesleri.</summary>
    public class CevreSes : MonoBehaviour
    {
        const int N = 5;
        readonly AudioSource[] src = new AudioSource[N];
        readonly Vehicle[] hedef = new Vehicle[N];
        readonly float[] vol = new float[N];
        AudioSource sehir, gece;
        float tara, adim;
        Vector3 son;

        void Start()
        {
            for (int i = 0; i < N; i++)
            {
                GameObject go = new GameObject("trafik_ses");
                go.transform.SetParent(transform, false);
                AudioSource x = go.AddComponent<AudioSource>();
                x.loop = true; x.playOnAwake = false; x.spatialBlend = 1f; x.minDistance = 4f; x.maxDistance = 45f;
                x.rolloffMode = AudioRolloffMode.Linear; x.dopplerLevel = 0.5f; x.volume = 0f;
                src[i] = x;
            }
            sehir = Dongu("uzun_sehir"); gece = Dongu("uzun_gece");
        }

        AudioSource Dongu(string n) { AudioSource x = gameObject.AddComponent<AudioSource>(); x.clip = Sfx.Clip(n); x.loop = true; x.spatialBlend = 0f; x.playOnAwake = false; x.volume = 0f; return x; }

        static void Ayarla(AudioSource x, float v)
        {
            x.volume = Mathf.MoveTowards(x.volume, v, Time.unscaledDeltaTime * 0.3f);
            if (x.volume > 0.003f) { if (!x.isPlaying) x.Play(); } else if (x.isPlaying) x.Pause();
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.cam == null || g.city == null) return;
            bool oyun = g.state != GameState.Title && g.state != GameState.Paused;
            bool karanlik = Gece.IsNight;
            Ayarla(sehir, !oyun ? 0f : (g.inCar ? 0.22f : 0.5f) * (karanlik ? 0.55f : 1f));
            Ayarla(gece, oyun && karanlik && !g.inCar ? 0.35f : 0f);
            Trafik(g, oyun);
            Adim(g);
        }

        void Trafik(Game g, bool oyun)
        {
            Vector3 cp = g.cam.transform.position;
            tara -= Time.deltaTime;
            if (tara <= 0f)
            {
                tara = 0.4f;
                for (int i = 0; i < N; i++) if (hedef[i] != null && (!Uygun(hedef[i]) || (hedef[i].transform.position - cp).sqrMagnitude > 50f * 50f)) hedef[i] = null;
                for (int i = 0; i < N; i++)
                {
                    if (hedef[i] != null || vol[i] > 0.02f) continue;
                    float en = 42f * 42f; Vehicle b = null;
                    for (int k = 0; k < Vehicle.All.Count; k++)
                    {
                        Vehicle v = Vehicle.All[k];
                        if (!Uygun(v)) continue;
                        float d = (v.transform.position - cp).sqrMagnitude;
                        if (d >= en || System.Array.IndexOf(hedef, v) >= 0) continue;
                        en = d; b = v;
                    }
                    if (b == null) break;
                    hedef[i] = b;
                    bool agir = b.def != null && b.def.mass > 2500f;
                    src[i].Stop(); src[i].clip = Sfx.Clip(agir ? "motor_dizel" : (b.GetInstanceID() & 1) == 0 ? "motor_r4_1" : "motor_r4_2");
                    src[i].transform.position = b.transform.position;
                }
            }
            for (int i = 0; i < N; i++)
            {
                Vehicle v = hedef[i];
                float h = v != null ? Mathf.Abs(v.remote ? v.netSpeed : v.ForwardSpeed) : 0f;
                vol[i] = Mathf.MoveTowards(vol[i], v != null && oyun ? 0.16f + 0.3f * Mathf.Clamp01(h / 14f) : 0f, Time.deltaTime * 1.2f);
                AudioSource x = src[i];
                x.volume = vol[i];
                if (v != null)
                {
                    x.transform.position = v.transform.position;
                    bool agir = v.def != null && v.def.mass > 2500f;
                    float vt = Mathf.Repeat(h / 9f, 1f) * 0.25f;
                    x.pitch = Mathf.Lerp(x.pitch, agir ? 0.75f + h * 0.035f : 0.42f + h * 0.022f + (h > 2f ? vt : 0f), Time.deltaTime * 4f);
                }
                if (vol[i] > 0.01f) { if (!x.isPlaying && x.clip != null) { x.time = Random.value * x.clip.length * 0.9f; x.Play(); } }
                else if (x.isPlaying) x.Stop();
            }
        }

        static bool Uygun(Vehicle v) { return v != null && !v.isPlayer && !v.isParked && v.engineOn && v.health > 0f && v.gameObject.activeInHierarchy && MotorSes.Tip(v.def) != null; }

        void Adim(Game g)
        {
            Vector3 p = g.PlayerPos;
            Vector3 d = p - son; son = p;
            if (g.inCar || g.riding || g.state != GameState.Playing || g.player == null || !g.player.cc.enabled || !g.player.cc.isGrounded) { adim = 0.4f; return; }
            d.y = 0f;
            float m = d.magnitude;
            if (m > 2f) return;   // isinlanma
            float hiz = m / Mathf.Max(0.001f, Time.deltaTime);
            adim += m;
            if (adim >= (hiz > 4f ? 1.25f : 0.78f)) { adim = 0f; Sfx.Adim(p, hiz > 4f ? 0.55f : 0.35f); }
        }
    }
}
