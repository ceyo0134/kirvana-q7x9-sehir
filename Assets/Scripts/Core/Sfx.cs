using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyunun sesleri: Resources/Ses icindeki gercek kayitlar (kaynaklar: Assets/Resources/Ses/KAYNAKLAR.txt).</summary>
    public static class Sfx
    {
        public static AudioClip siren, horn, hornAir, crash, punch, pickup, pass, fail, wasted, gun, boom, cash, ring, shutter;
        static AudioClip[] guns, crashes, knocks, punches, steps, pops;
        static AudioSource ui;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] pool;
        static int sonra;
        static float sonCarpma;

        public static AudioClip Clip(string n)
        {
            AudioClip c;
            if (clips.TryGetValue(n, out c) && c != null) { if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); return c; }
            c = Resources.Load<AudioClip>("Ses/" + n);
            if (c == null) Debug.LogWarning("ses yok: " + n);
            else if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            clips[n] = c;
            return c;
        }

        static AudioClip[] Dizi(string n, int k) { AudioClip[] a = new AudioClip[k]; for (int i = 0; i < k; i++) a[i] = Clip(n + i); return a; }

        public static void Init(GameObject host)
        {
            ui = host.AddComponent<AudioSource>();
            ui.spatialBlend = 0f;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject go = new GameObject("ses_" + i);
                go.transform.SetParent(host.transform, false);
                AudioSource a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 7f; a.maxDistance = 90f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f;
                pool[i] = a;
            }
            guns = Dizi("silah_", 4); crashes = Dizi("carpma_", 4); knocks = Dizi("tok_", 5); punches = Dizi("yumruk_", 6); steps = Dizi("adim_", 8); pops = Dizi("egzoz_", 3);
            gun = guns[0]; crash = crashes[0]; punch = punches[0];
            horn = Clip("korna_0"); hornAir = Clip("korna_kamyon");
            siren = Clip("siren"); boom = Clip("patlama");
            pickup = Clip("para"); cash = Clip("kasa"); pass = Clip("gorev"); fail = Clip("basarisiz"); wasted = Clip("oldun");
            ring = Clip("zil"); shutter = Clip("deklansor");
            if (host.GetComponent<CevreSes>() == null) host.AddComponent<CevreSes>();
        }

        static AudioClip Sec(AudioClip[] a) { return a[Random.Range(0, a.Length)]; }
        public static AudioClip Egzoz() { return Sec(pops); }

        static void Cal(AudioClip c, Vector3 pos, float vol, float pitch)
        {
            if (c == null || pool == null) return;
            AudioSource a = null;
            for (int i = 0; i < pool.Length; i++) { AudioSource x = pool[(sonra + i) % pool.Length]; if (x != null && !x.isPlaying) { a = x; sonra = (sonra + i + 1) % pool.Length; break; } }
            if (a == null) { a = pool[sonra]; sonra = (sonra + 1) % pool.Length; }
            if (a == null) return;
            a.Stop();
            a.transform.position = pos; a.clip = c; a.volume = vol; a.pitch = pitch;
            a.Play();
        }

        static bool Uzak(Vector3 pos)
        {
            Camera cam = Game.I != null ? Game.I.cam : null;
            return cam != null && (cam.transform.position - pos).sqrMagnitude > 90f * 90f;
        }

        public static void Play(AudioClip c, Vector3 pos, float vol = 1f)
        {
            if (c == null || Uzak(pos)) return;
            if (c == crash)
            {
                if (Time.unscaledTime - sonCarpma < 0.12f) return;   // ayni kazada ust uste calmasin
                sonCarpma = Time.unscaledTime;
            }
            Erisim.Sound(c, pos);
            float p = Random.Range(0.95f, 1.05f);
            AudioClip k = c;
            if (c == gun) k = Sec(guns);
            else if (c == punch) k = Sec(punches);
            else if (c == crash) k = vol < 0.38f ? Sec(knocks) : vol > 0.75f ? crashes[Random.Range(1, 4)] : crashes[Random.Range(0, 3)];
            else if (c == horn) p = 1f;
            Cal(k, pos, vol, p);
        }

        /// <summary>Trafik kornasi: her araba ayni kornayi calmasin.</summary>
        public static void TrafikKorna(Vector3 pos, float vol, bool agir)
        {
            if (Uzak(pos)) return;
            Erisim.Sound(horn, pos);
            Cal(agir ? hornAir : Clip("korna_" + Random.Range(0, 3)), pos, vol, Random.Range(0.93f, 1.07f));
        }

        public static void Adim(Vector3 pos, float vol) { Cal(Sec(steps), pos, vol, Random.Range(0.92f, 1.08f)); }

        /// <summary>Perdesi ayarli tek seferlik 3B ses (korna tipleri).</summary>
        public static void PlayPitch(AudioClip c, Vector3 pos, float vol, float pitch)
        {
            if (c == null || Uzak(pos)) return;
            Erisim.Sound(c, pos);
            Cal(c, pos, vol, pitch);
        }

        public static void UI(AudioClip c, float vol = 1f)
        {
            if (c != null && ui != null) ui.PlayOneShot(c, vol);
            if (c == ring && Game.I != null && Game.I.cam != null) Erisim.Sound(c, Game.I.cam.transform.position + Game.I.cam.transform.forward);
        }
    }
}
