using System;
using UnityEngine;

namespace CeyoLauncher
{
    /// <summary>Android: oyunun kurulu surumunu okur, indirilen APK'yi telefondaki oyunun ustune kurdurur, oyunu acar.</summary>
    public static class Telefon
    {
        public const string Paket = "com.ceyo.ceyocity";
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject Act { get { using (AndroidJavaClass c = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return c.GetStatic<AndroidJavaObject>("currentActivity"); } }

        /// <summary>Kurulu oyunun surumu ("3.189") ya da oyun yoksa null.</summary>
        public static string Surum()
        {
            try
            {
                using (AndroidJavaObject a = Act)
                using (AndroidJavaObject pm = a.Call<AndroidJavaObject>("getPackageManager"))
                using (AndroidJavaObject pi = pm.Call<AndroidJavaObject>("getPackageInfo", Paket, 0))
                    return pi.Get<string>("versionName");
            }
            catch { return null; }
        }

        public static long BosYer(string yol)
        {
            try { using (AndroidJavaObject s = new AndroidJavaObject("android.os.StatFs", yol)) return s.Call<long>("getAvailableBytes"); } catch { return long.MaxValue; }
        }

        public static bool Izin()
        {
            try { using (AndroidJavaObject a = Act) using (AndroidJavaObject pm = a.Call<AndroidJavaObject>("getPackageManager")) return pm.Call<bool>("canRequestPackageInstalls"); } catch { return true; }
        }

        public static void IzinAc()
        {
            using (AndroidJavaClass uc = new AndroidJavaClass("android.net.Uri"))
            using (AndroidJavaObject a = Act)
            using (AndroidJavaObject u = uc.CallStatic<AndroidJavaObject>("parse", "package:" + a.Call<string>("getPackageName")))
            using (AndroidJavaObject i = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", u))
                a.Call("startActivity", i);
        }

        public static void Kur(string dosyaAdi)
        {
            using (AndroidJavaClass uc = new AndroidJavaClass("android.net.Uri"))
            using (AndroidJavaObject a = Act)
            using (AndroidJavaObject u = uc.CallStatic<AndroidJavaObject>("parse", "content://" + a.Call<string>("getPackageName") + ".apk/" + dosyaAdi))
            using (AndroidJavaObject i = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
            {
                i.Call<AndroidJavaObject>("setDataAndType", u, "application/vnd.android.package-archive").Dispose();
                i.Call<AndroidJavaObject>("addFlags", 1 | 0x10000000).Dispose();   // okuma izni + yeni gorev
                a.Call("startActivity", i);
            }
        }

        public static bool Ac()
        {
            using (AndroidJavaObject a = Act)
            using (AndroidJavaObject pm = a.Call<AndroidJavaObject>("getPackageManager"))
            using (AndroidJavaObject i = pm.Call<AndroidJavaObject>("getLaunchIntentForPackage", Paket))
            {
                if (i == null) return false;
                a.Call("startActivity", i);
                return true;
            }
        }
#else
        public static string Surum() { return null; }
        public static long BosYer(string yol) { return long.MaxValue; }
        public static bool Izin() { return true; }
        public static void IzinAc() { }
        public static void Kur(string dosyaAdi) { }
        public static bool Ac() { return false; }
#endif
    }
}
