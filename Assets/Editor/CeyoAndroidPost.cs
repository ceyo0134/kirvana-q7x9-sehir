#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;

/// <summary>Oyun ici guncelleme icin APK sunucusu (kendi ContentProvider'imiz) + kurulum izni, harita dosyasi secicisi gradle manifestine eklenir.</summary>
public class CeyoAndroidPost : IPostGenerateGradleAndroidProject
{
    /// <summary>Play Store derlemesi: uygulama kurma izni ve APK sunucusu eklenmez.</summary>
    public static bool play;
    public int callbackOrder { get { return 10; } }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string man = Path.Combine(path, "src/main/AndroidManifest.xml");
        if (!File.Exists(man)) return;
        string t = File.ReadAllText(man);
        int ap = t.LastIndexOf("</application>");
        if (ap < 0) return;
        if (!play && !t.Contains("ceyofp"))
        {
            string provider =
                "    <provider android:name=\"com.ceyo.update.CeyoApkProvider\" android:authorities=\"${applicationId}.ceyofp\" android:exported=\"false\" android:grantUriPermissions=\"true\" />\n  ";
            t = t.Insert(ap, provider);
            ap = t.LastIndexOf("</application>");
        }
        if (!t.Contains("CeyoPickActivity"))
        {
            string act = "    <activity android:name=\"com.ceyo.update.CeyoPickActivity\" android:exported=\"false\" android:excludeFromRecents=\"true\" android:theme=\"@android:style/Theme.Translucent.NoTitleBar\" />\n  ";
            t = t.Insert(ap, act);
        }
        if (!play && !t.Contains("REQUEST_INSTALL_PACKAGES"))
        {
            int a0 = t.IndexOf("<application");
            if (a0 > 0) t = t.Insert(a0, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
        }
        File.WriteAllText(man, t);
    }
}
#endif
