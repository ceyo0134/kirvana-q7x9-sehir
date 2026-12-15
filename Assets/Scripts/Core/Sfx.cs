using UnityEngine;

namespace Kirvana
{
    /// <summary>Tum sesler kodla uretilir (telifli ses yok).</summary>
    public static class Sfx
    {
        public static AudioClip engine, siren, horn, crash, punch, pickup, pass, fail, wasted, gun, boom, cash, ring, shutter;
        static AudioSource ui;
        const int SR = 22050;

        static float Saw(float ph) { return 2f * (ph - Mathf.Floor(ph + 0.5f)); }

        public static void Init(GameObject host)
        {
            ui = host.AddComponent<AudioSource>();
            ui.spatialBlend = 0f;
            System.Random r = new System.Random(3);
            // motor: 1 sn dongu, temel frekans 55 Hz, harmonikler + gurultu
            {
                int n = SR;
                float[] d = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float s = Saw(t * 55f) * 0.5f + Saw(t * 110f) * 0.25f + Mathf.Sin(t * 2f * Mathf.PI * 27.5f) * 0.4f;
                    float nz = (float)r.NextDouble() * 2f - 1f;
                    lp += (nz - lp) * 0.08f;
                    s += lp * 0.6f;
                    s *= 0.8f + 0.2f * Mathf.Sin(t * 2f * Mathf.PI * 13.75f);
                    d[i] = Mathf.Clamp(s * 0.45f, -1f, 1f);
                }
                engine = Make("motor", d);
            }
            // siren: iki tonlu wail
            {
                int n = SR * 2;
                float[] d = new float[n];
                float ph = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float f = 700f + 450f * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI));
                    ph += f / SR;
                    d[i] = (Mathf.Sin(ph * 2f * Mathf.PI) * 0.6f + Saw(ph) * 0.2f) * 0.55f;
                }
                siren = Make("siren", d);
            }
            // korna
            {
                int n = (int)(SR * 0.6f);
                float[] d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float env = Mathf.Min(1f, t * 40f) * Mathf.Min(1f, (0.6f - t) * 20f);
                    d[i] = (Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 392f)) * 0.3f + Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * 494f)) * 0.3f) * env * 0.5f;
                }
                horn = Make("korna", d);
            }
            // carpma
            {
                int n = (int)(SR * 0.5f);
                float[] d = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float nz = (float)r.NextDouble() * 2f - 1f;
                    lp += (nz - lp) * 0.25f;
                    d[i] = (lp * 0.9f + Mathf.Sin(t * 2f * Mathf.PI * 60f) * 0.5f) * Mathf.Exp(-t * 9f);
                }
                crash = Make("carpma", d);
            }
            // yumruk
            {
                int n = (int)(SR * 0.18f);
                float[] d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    d[i] = (((float)r.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 110f)) * Mathf.Exp(-t * 30f) * 0.8f;
                }
                punch = Make("yumruk", d);
            }
            // silah sesi
            {
                int n = (int)(SR * 0.35f);
                float[] d = new float[n];
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float nz = (float)r.NextDouble() * 2f - 1f;
                    lp += (nz - lp) * 0.5f;
                    d[i] = (lp * 1.2f + Mathf.Sin(t * 2f * Mathf.PI * 140f * Mathf.Exp(-t * 8f)) * 0.6f) * Mathf.Exp(-t * 18f);
                    d[i] = Mathf.Clamp(d[i], -1f, 1f);
                }
                gun = Make("silah", d);
            }
            // patlama
            {
                int n = (int)(SR * 1.6f);
                float[] d = new float[n];
                float lp = 0f, lp2 = 0f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float nz = (float)r.NextDouble() * 2f - 1f;
                    lp += (nz - lp) * 0.12f;
                    lp2 += (lp - lp2) * 0.2f;
                    d[i] = Mathf.Clamp((lp2 * 3f + Mathf.Sin(t * 2f * Mathf.PI * 45f) * 0.5f) * Mathf.Exp(-t * 2.5f), -1f, 1f);
                }
                boom = Make("patlama", d);
            }
            cash = Arp("kasa", new float[] { 1319f, 1760f, 2093f, 2637f }, 0.07f);
            pickup = Arp("para", new float[] { 880f, 1175f, 1568f }, 0.08f);
            pass = Arp("gorev", new float[] { 523f, 659f, 784f, 1047f, 1319f }, 0.13f);
            fail = Arp("basarisiz", new float[] { 440f, 349f, 262f }, 0.22f);
            wasted = Arp("oldun", new float[] { 220f, 196f, 165f, 131f }, 0.3f);
            // telefon zili: iki tonlu titresim
            {
                int n = (int)(SR * 0.9f);
                float[] d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float on = (t < 0.38f || (t > 0.48f && t < 0.86f)) ? 1f : 0f;
                    float f = Mathf.Repeat(t * 22f, 1f) < 0.5f ? 1320f : 1660f;
                    d[i] = Mathf.Sin(t * 2f * Mathf.PI * f) * 0.32f * on;
                }
                ring = Make("zil", d);
            }
            // deklansor: kisa gurultu patlamasi + tik
            {
                int n = (int)(SR * 0.18f);
                float[] d = new float[n];
                System.Random r2 = new System.Random(9);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR;
                    float nz = (float)r2.NextDouble() * 2f - 1f;
                    float env = t < 0.02f ? 1f : (t > 0.08f && t < 0.1f ? 0.8f : Mathf.Exp(-t * 60f));
                    d[i] = nz * env * 0.5f;
                }
                shutter = Make("deklansor", d);
            }
        }

        static AudioClip Arp(string name, float[] notes, float len)
        {
            int per = (int)(SR * len);
            float[] d = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)SR;
                    d[k * per + i] = (Mathf.Sin(t * 2f * Mathf.PI * notes[k]) * 0.5f + Mathf.Sin(t * 4f * Mathf.PI * notes[k]) * 0.15f) * Mathf.Exp(-t * 6f) * 0.6f;
                }
            return Make(name, d);
        }

        static AudioClip Make(string name, float[] d)
        {
            AudioClip c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        public static void Play(AudioClip c, Vector3 pos, float vol = 1f)
        {
            if (c == null) return;
            Camera cam = Game.I != null ? Game.I.cam : null;
            if (cam != null && Vector3.Distance(cam.transform.position, pos) > 80f) return;
            Erisim.Sound(c, pos);
            AudioSource.PlayClipAtPoint(c, pos, vol);
        }

        /// <summary>Perdesi ayarli tek seferlik 3B ses (korna tipleri).</summary>
        public static void PlayPitch(AudioClip c, Vector3 pos, float vol, float pitch)
        {
            if (c == null) return;
            Camera cam = Game.I != null ? Game.I.cam : null;
            if (cam != null && Vector3.Distance(cam.transform.position, pos) > 80f) return;
            Erisim.Sound(c, pos);
            GameObject go = new GameObject("hornP");
            go.transform.position = pos;
            AudioSource a = go.AddComponent<AudioSource>();
            a.clip = c; a.volume = vol; a.pitch = pitch; a.spatialBlend = 1f; a.minDistance = 6f; a.maxDistance = 60f;
            a.Play();
            Object.Destroy(go, c.length / Mathf.Max(0.2f, pitch) + 0.2f);
        }

        public static void UI(AudioClip c, float vol = 1f)
        {
            if (c != null && ui != null) ui.PlayOneShot(c, vol);
            if (c == ring && Game.I != null && Game.I.cam != null) Erisim.Sound(c, Game.I.cam.transform.position + Game.I.cam.transform.forward);
        }
    }
}
