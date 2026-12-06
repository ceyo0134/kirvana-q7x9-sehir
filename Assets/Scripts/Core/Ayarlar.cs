using UnityEngine;

namespace Kirvana
{
    /// <summary>Oyuncu ayarlari (kamera, dil, ses, kontrol). Kayit: PlayerPrefs.</summary>
    public static class Ayarlar
    {
        public static float camDist = 1f;      // 0.7 - 1.6 (carpan)
        public static float camHeight = 0f;    // -0.5 - 1.5 m
        public static float fov = 60f;         // 50 - 80
        public static float sens = 1f;         // 0.4 - 2.0
        public static float volume = 1f;       // 0 - 1
        public static bool autoCenter = true;  // arac kamerasi kendiliginden arkaya donsun
        public static bool speedFov = true;    // hizlaninca gorus acisi acilsin
        public static bool en;                 // false = Turkce, true = Ingilizce
        public static bool smoke = true;       // drift dumani
        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            camDist = PlayerPrefs.GetFloat("a_kamuzak", 1f);
            camHeight = PlayerPrefs.GetFloat("a_kamyuk", 0f);
            fov = PlayerPrefs.GetFloat("a_fov", 60f);
            sens = PlayerPrefs.GetFloat("a_hass", 1f);
            volume = PlayerPrefs.GetFloat("a_ses", 1f);
            autoCenter = PlayerPrefs.GetInt("a_ortala", 1) == 1;
            speedFov = PlayerPrefs.GetInt("a_hizfov", 1) == 1;
            smoke = PlayerPrefs.GetInt("a_duman", 1) == 1;
            int defLang = Application.systemLanguage == SystemLanguage.Turkish ? 0 : 1;
            en = PlayerPrefs.GetInt("a_dil", defLang) == 1;
            AudioListener.volume = volume;
        }

        public static void Save()
        {
            camDist = Mathf.Clamp(camDist, 0.7f, 1.6f);
            camHeight = Mathf.Clamp(camHeight, -0.5f, 1.5f);
            fov = Mathf.Clamp(fov, 50f, 80f);
            sens = Mathf.Clamp(sens, 0.4f, 2f);
            volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("a_kamuzak", camDist);
            PlayerPrefs.SetFloat("a_kamyuk", camHeight);
            PlayerPrefs.SetFloat("a_fov", fov);
            PlayerPrefs.SetFloat("a_hass", sens);
            PlayerPrefs.SetFloat("a_ses", volume);
            PlayerPrefs.SetInt("a_ortala", autoCenter ? 1 : 0);
            PlayerPrefs.SetInt("a_hizfov", speedFov ? 1 : 0);
            PlayerPrefs.SetInt("a_duman", smoke ? 1 : 0);
            PlayerPrefs.SetInt("a_dil", en ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = volume;
        }

        public static void ResetCamera()
        {
            camDist = 1f; camHeight = 0f; fov = 60f; sens = 1f; autoCenter = true; speedFov = true;
            Save();
        }
    }
}
