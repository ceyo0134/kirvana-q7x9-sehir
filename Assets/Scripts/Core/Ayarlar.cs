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
        public static bool ceyoFizik = true;   // surus: Ceyo Fizigi (kapali = klasik surus)
        public static bool firlama = true;     // sert kazada surucu firlar
        public static bool alwaysDay;          // hep gunduz (saat ilerlemez gibi: ogle)
        // ---- erisilebilirlik
        public static bool epi;                // epilepsi guvenli modu: yanip sonen isik / flas yok, yumusak kamera
        public static bool epiAsked;           // ilk acilis uyarisi gosterildi mi
        public static int colorBlind;          // 0 yok, 1 kirmizi-yesil, 2 mavi-sari
        public static int textSize;            // 0 normal, 1 buyuk, 2 cok buyuk
        public static bool contrast;           // yuksek kontrast arayuz
        public static bool reader;             // sesli menu (dokunulan dugmeyi okur)
        public static bool soundInd;           // ses gostergeleri (siren, patlama yonu)
        public static bool subs;               // altyazilar
        public static bool vibrate = true;     // titresim
        public static bool mono;               // tek kanal ses
        public static bool oneHand;            // tek el modu (araba kontrolleri sagda)
        public static float btnScale = 1f;     // dugme boyutu 0.8 - 1.4
        public static bool autoGas;            // otomatik gaz
        public static bool nitroToggle;        // nitroya basili tutmak yerine dokun-ac/kapat
        public static bool assist;             // surus yardimi (virajda yavaslama)
        public static bool reduceMotion;       // hareketi azalt
        public static int slow;
        public static bool godHealth;          // can gitmesin (sadece offline)
        public static bool godCar;             // araba bozulmasin / patlamasin, gorsel ezilme kalir (sadece offline)
        public static bool GodHealth { get { return godHealth && !Online.InRoom; } }
        public static bool GodCar { get { return godCar && !Online.InRoom; } }
        public static int gauge;               // gosterge temasi: 0 klasik, 1 neon, 2 spor, 3 retro, 4 sade
        public static readonly string[] GaugeNames = { "Klasik", "Neon", "Spor", "Retro", "Sade" };                // yavas mod (sadece offline): 0 %100, 1 %75, 2 %50
        public static float TextScale { get { return textSize == 2 ? 1.3f : textSize == 1 ? 1.15f : 1f; } }
        public static float SlowFactor { get { return slow == 2 ? 0.5f : slow == 1 ? 0.75f : 1f; } }
        public static bool CalmCamera { get { return epi || reduceMotion; } }

        /// <summary>Renk korlugu: harita isaretleri ve GPS renkleri ayirt edilebilir renklere kaydirilir.</summary>
        public static Color CB(Color c)
        {
            if (colorBlind == 1)
            {
                // kirmizi-yesil: kirmizilar turuncuya, yesiller maviye
                if (c.r > c.g + 0.15f && c.r > c.b) return new Color(1f, 0.55f, 0.05f, c.a);
                if (c.g > c.r + 0.1f && c.g > c.b) return new Color(0.15f, 0.45f, 1f, c.a);
            }
            else if (colorBlind == 2)
            {
                // mavi-sari: maviler pembeye, sarilar kirmiziya
                if (c.b > c.r && c.b > c.g) return new Color(0.95f, 0.3f, 0.75f, c.a);
                if (c.r > 0.7f && c.g > 0.6f && c.b < 0.4f) return new Color(0.95f, 0.2f, 0.2f, c.a);
            }
            return c;
        }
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
            ceyoFizik = PlayerPrefs.GetInt("a_ceyofizik", 1) == 1;
            firlama = PlayerPrefs.GetInt("a_firlama", 1) == 1;
            alwaysDay = PlayerPrefs.GetInt("a_hepgunduz", 0) == 1;
            int defLang = Application.systemLanguage == SystemLanguage.Turkish ? 0 : 1;
            en = PlayerPrefs.GetInt("a_dil", defLang) == 1;
            epi = PlayerPrefs.GetInt("e_epi", 0) == 1;
            epiAsked = PlayerPrefs.GetInt("e_episoru", 0) == 1;
            colorBlind = PlayerPrefs.GetInt("e_renk", 0);
            textSize = PlayerPrefs.GetInt("e_yazi", 0);
            contrast = PlayerPrefs.GetInt("e_kontrast", 0) == 1;
            reader = PlayerPrefs.GetInt("e_okuyucu", 0) == 1;
            soundInd = PlayerPrefs.GetInt("e_sesgos", 0) == 1;
            subs = PlayerPrefs.GetInt("e_altyazi", 0) == 1;
            vibrate = PlayerPrefs.GetInt("e_titresim", 1) == 1;
            mono = PlayerPrefs.GetInt("e_mono", 0) == 1;
            oneHand = PlayerPrefs.GetInt("e_tekel", 0) == 1;
            btnScale = PlayerPrefs.GetFloat("e_dugme", 1f);
            autoGas = PlayerPrefs.GetInt("e_otogaz", 0) == 1;
            nitroToggle = PlayerPrefs.GetInt("e_nitrodok", 0) == 1;
            assist = PlayerPrefs.GetInt("e_yardim", 0) == 1;
            reduceMotion = PlayerPrefs.GetInt("e_hareket", 0) == 1;
            slow = PlayerPrefs.GetInt("e_yavas", 0);
            gauge = PlayerPrefs.GetInt("a_gosterge", 0);
            godHealth = PlayerPrefs.GetInt("o_can", 0) == 1;
            godCar = PlayerPrefs.GetInt("o_araba", 0) == 1;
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
            PlayerPrefs.SetInt("a_ceyofizik", ceyoFizik ? 1 : 0);
            PlayerPrefs.SetInt("a_firlama", firlama ? 1 : 0);
            PlayerPrefs.SetInt("a_hepgunduz", alwaysDay ? 1 : 0);
            PlayerPrefs.SetInt("a_dil", en ? 1 : 0);
            btnScale = Mathf.Clamp(btnScale, 0.8f, 1.4f);
            colorBlind = Mathf.Clamp(colorBlind, 0, 2); textSize = Mathf.Clamp(textSize, 0, 2); slow = Mathf.Clamp(slow, 0, 2);
            PlayerPrefs.SetInt("e_epi", epi ? 1 : 0);
            PlayerPrefs.SetInt("e_episoru", epiAsked ? 1 : 0);
            PlayerPrefs.SetInt("e_renk", colorBlind);
            PlayerPrefs.SetInt("e_yazi", textSize);
            PlayerPrefs.SetInt("e_kontrast", contrast ? 1 : 0);
            PlayerPrefs.SetInt("e_okuyucu", reader ? 1 : 0);
            PlayerPrefs.SetInt("e_sesgos", soundInd ? 1 : 0);
            PlayerPrefs.SetInt("e_altyazi", subs ? 1 : 0);
            PlayerPrefs.SetInt("e_titresim", vibrate ? 1 : 0);
            PlayerPrefs.SetInt("e_mono", mono ? 1 : 0);
            PlayerPrefs.SetInt("e_tekel", oneHand ? 1 : 0);
            PlayerPrefs.SetFloat("e_dugme", btnScale);
            PlayerPrefs.SetInt("e_otogaz", autoGas ? 1 : 0);
            PlayerPrefs.SetInt("e_nitrodok", nitroToggle ? 1 : 0);
            PlayerPrefs.SetInt("e_yardim", assist ? 1 : 0);
            PlayerPrefs.SetInt("e_hareket", reduceMotion ? 1 : 0);
            PlayerPrefs.SetInt("e_yavas", slow);
            gauge = (gauge % GaugeNames.Length + GaugeNames.Length) % GaugeNames.Length;
            PlayerPrefs.SetInt("a_gosterge", gauge);
            PlayerPrefs.SetInt("o_can", godHealth ? 1 : 0);
            PlayerPrefs.SetInt("o_araba", godCar ? 1 : 0);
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
