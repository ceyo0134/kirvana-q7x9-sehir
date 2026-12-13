using UnityEngine;

namespace Kirvana
{
    /// <summary>Arka plan muzigi: ana menu, oyun, yaris her yerde calar. Ayarlar > Ses'ten acilip kapatilir. Araba radyosu acikken kisilir.</summary>
    public class Muzik : MonoBehaviour
    {
        public static bool on = true;
        public static float level = 0.5f;
        AudioSource src;
        float cur;

        public static void Load() { on = PlayerPrefs.GetInt("muzik_ac", 1) == 1; level = PlayerPrefs.GetFloat("muzik_ses", 0.5f); }
        public static void Save() { PlayerPrefs.SetInt("muzik_ac", on ? 1 : 0); PlayerPrefs.SetFloat("muzik_ses", level); }

        void Start()
        {
            Load();
            src = gameObject.AddComponent<AudioSource>();
            src.clip = Resources.Load<AudioClip>("Muzik/ceyo_muzik");
            src.loop = true; src.spatialBlend = 0f; src.playOnAwake = false; src.volume = 0f;
            if (src.clip != null) src.Play();
        }

        void Update()
        {
            if (src == null || src.clip == null) return;
            level = Mathf.Clamp01(level);
            bool radio = Radyo.channel != 0 && Game.I != null && Game.I.inCar;
            float want = on && !radio ? level : 0f;
            cur = Mathf.MoveTowards(cur, want, Time.unscaledDeltaTime * 0.8f);
            src.volume = cur;
            if (cur > 0.001f && !src.isPlaying) src.Play();
            else if (cur <= 0.001f && want == 0f && src.isPlaying) src.Pause();
        }
    }
}
