using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Tarayici (WebGL) surumu icin ortak yardimcilar. Tarayicida is parcacigi, zamanlayici, mikrofon ve dosya sistemi farklidir.</summary>
    public static class Web
    {
        public const bool Var =
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif
        /// <summary>Relay baglanti turu: tarayici UDP acamaz, WSS kullanir. Hepsi ayni odada bulusur.</summary>
        public const string RelayTuru =
#if UNITY_WEBGL && !UNITY_EDITOR
            "wss";
#else
            "dtls";
#endif

        /// <summary>Task.Delay tarayicida hic bitmez (zamanlayici is parcacigi ister): gercek zamanla kare kare beklenir.</summary>
        public static async Task Bekle(int ms)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            float son = Time.realtimeSinceStartup + ms / 1000f;
            while (Time.realtimeSinceStartup < son) await Task.Yield();
#else
            await Task.Delay(ms);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void CeyoYenile();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void CeyoKaydet(string ad, byte[] veri, int n);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void CeyoSec(string nesne, string metot, string yol, string uzanti);
        public static void Yenile() { CeyoYenile(); }
        public static void Kaydet(string ad, byte[] veri) { CeyoKaydet(ad, veri, veri.Length); }
        public static void Sec(string nesne, string metot, string yol, string uzanti) { CeyoSec(nesne, metot, yol, uzanti); }
#else
        public static void Yenile() { }
        public static void Kaydet(string ad, byte[] veri) { }
        public static void Sec(string nesne, string metot, string yol, string uzanti) { }
#endif
    }

#if UNITY_WEBGL
    /// <summary>Unity'nin Microphone sinifi tarayicida yoktur: sesli mesaj "mikrofon bulunamadi" der, oyun bozulmaz.</summary>
    static class Microphone
    {
        public static readonly string[] devices = new string[0];
        public static AudioClip Start(string d, bool l, int s, int f) { return null; }
        public static int GetPosition(string d) { return 0; }
        public static void End(string d) { }
    }
#endif
}
