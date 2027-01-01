using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Kirvana
{
    /// <summary>
    /// Oyun ici guncelleme: GitHub'daki son surumu kontrol eder, "GUNCELLE" ile APK'yi oyun icinde indirir
    /// ve Android'in kurulum ekranini acar. Bilgisayarda guncellemeyi Ceyo Launcher yapar.
    /// Surumler sadece indirme deposundan (ceyo-city-indir) cekilir; oyunun kod deposuna bakilmaz.
    /// </summary>
    public class Updater : MonoBehaviour
    {
        public const string Repo = "ceyo0134/ceyo-city-indir";
        public static Updater I;
        public static bool available;
        public static string latest = "";
        public static string status = "";
        public static float progress;      // 0..1
        public static bool busy;
        string apkPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            GameObject go = new GameObject("Updater");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Updater>();
        }

#if CEYO_PLAY
        // Play Store surumu: APK indirip kurmak yasak. Guncelleme sadece magazadan.
        void Update()
        {
            available = Account.I != null && Account.I.outdated;
            if (available) latest = Account.I.latestVersion;
        }
        public void Recheck() { }
        public void StartUpdate() { Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier); }
    }
}
#else
        void Start() { if (!TourBot.Active) StartCoroutine(Check()); }

        static int BuildNo(string v)
        {
            if (string.IsNullOrEmpty(v)) return -1;
            string[] p = v.Trim().Split('.');
            int n;
            return int.TryParse(p[p.Length - 1], out n) ? n : -1;
        }

        public void Recheck() { if (!busy) StartCoroutine(Check()); }

        IEnumerator Check()
        {
            yield return new WaitForSeconds(4f);
            using (UnityWebRequest rq = UnityWebRequest.Get("https://api.github.com/repos/" + Repo + "/releases/latest"))
            {
                rq.SetRequestHeader("User-Agent", "CeyoCity");
                rq.SetRequestHeader("Accept", "application/vnd.github+json");
                rq.timeout = 15;
                yield return rq.SendWebRequest();
                if (!string.IsNullOrEmpty(rq.error) || rq.responseCode != 200) yield break;
                Match m = Regex.Match(rq.downloadHandler.text, "\"tag_name\"\\s*:\\s*\"build-(\\d+)\"");
                if (!m.Success) yield break;
                int remote = int.Parse(m.Groups[1].Value);
                latest = "3." + remote;
                available = remote > BuildNo(Application.version);
            }
        }

        /// <summary>"GUNCELLE" dugmesi.</summary>
        public void StartUpdate()
        {
            if (busy) return;
            if (!Application.isMobilePlatform) { PcUpdate(); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!CanInstall()) { OpenInstallPermission(); status = "İzni açıp geri dön, tekrar GÜNCELLE'ye bas."; return; }
#endif
            StartCoroutine(Download());
        }

        /// <summary>Bilgisayar: oyun Ceyo Launcher'dan acildiysa onu acip kapanir, degilse indirme sayfasini acar.</summary>
        void PcUpdate()
        {
            string[] a = Environment.GetCommandLineArgs();
            string lp = null;
            for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-launcher") lp = a[i + 1];
            if (!string.IsNullOrEmpty(lp) && File.Exists(lp))
            {
                try
                {
                    if (Game.I != null) Game.I.SaveAll();
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(lp) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(lp) });
                    Application.Quit();
                    return;
                }
                catch (Exception e) { Debug.LogWarning("launcher acilamadi: " + e.Message); }
            }
            status = "Güncellemek için oyunu Ceyo Launcher'dan aç.";
            Application.OpenURL("https://github.com/" + Repo + "/releases/latest");
        }

        IEnumerator Download()
        {
            busy = true; progress = 0f; status = "İndiriliyor...";
            apkPath = Path.Combine(Application.temporaryCachePath, "CeyoCity-guncel.apk");
            try { if (File.Exists(apkPath)) File.Delete(apkPath); } catch { }
            using (UnityWebRequest rq = new UnityWebRequest("https://github.com/" + Repo + "/releases/latest/download/CeyoCity.apk"))
            {
                rq.downloadHandler = new DownloadHandlerFile(apkPath);
                rq.SetRequestHeader("User-Agent", "CeyoCity");
                rq.redirectLimit = 10;
                UnityWebRequestAsyncOperation op = rq.SendWebRequest();
                while (!op.isDone) { progress = rq.downloadProgress; status = "İndiriliyor %" + Mathf.RoundToInt(progress * 100f); yield return null; }
                if (!string.IsNullOrEmpty(rq.error) || rq.responseCode != 200) { status = "İndirilemedi: " + (string.IsNullOrEmpty(rq.error) ? "HTTP " + rq.responseCode : rq.error); busy = false; yield break; }
            }
            long size = 0;
            try { size = new FileInfo(apkPath).Length; } catch { }
            if (size < 1000000) { status = "İndirilen dosya bozuk, tekrar dene."; busy = false; yield break; }
            progress = 1f; status = "Kurulum ekranı açılıyor...";
            Install();
            busy = false;
        }

        void Install()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaObject act = Activity();
                string auth = act.Call<string>("getPackageName") + ".ceyofp";
                AndroidJavaObject uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", "content://" + auth + "/apk/" + Path.GetFileName(apkPath));
                AndroidJavaObject it = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
                it.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive");
                it.Call<AndroidJavaObject>("addFlags", 1 | 0x10000000);
                act.Call("startActivity", it);
                status = "Kurulum ekranında 'Yükle'ye bas.";
            }
            catch (Exception e) { status = "Kurulum açılamadı: " + e.Message; Debug.LogWarning("guncelleme: " + e); }
#else
            status = "Sadece Android'de kurulur: " + apkPath;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject Activity()
        {
            return new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
        }

        static bool CanInstall()
        {
            try
            {
                AndroidJavaObject pm = Activity().Call<AndroidJavaObject>("getPackageManager");
                return pm.Call<bool>("canRequestPackageInstalls");
            }
            catch { return true; }
        }

        static void OpenInstallPermission()
        {
            try
            {
                AndroidJavaObject act = Activity();
                AndroidJavaClass uriC = new AndroidJavaClass("android.net.Uri");
                AndroidJavaObject uri = uriC.CallStatic<AndroidJavaObject>("parse", "package:" + act.Call<string>("getPackageName"));
                AndroidJavaObject it = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", uri);
                act.Call("startActivity", it);
            }
            catch (Exception e) { Debug.LogWarning("izin ekrani: " + e.Message); }
        }
#endif
    }
}
#endif
