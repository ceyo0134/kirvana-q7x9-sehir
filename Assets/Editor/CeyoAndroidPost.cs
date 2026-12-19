#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;

/// <summary>Oyun ici guncelleme icin APK sunucusu (kendi ContentProvider'imiz) + kurulum izni gradle manifestine eklenir.</summary>
public class CeyoAndroidPost : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 10; } }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string man = Path.Combine(path, "src/main/AndroidManifest.xml");
        if (!File.Exists(man)) return;
        string t = File.ReadAllText(man);
        if (t.Contains("ceyofp")) return;
        string provider =
            "    <provider android:name=\"com.ceyo.update.CeyoApkProvider\" android:authorities=\"${applicationId}.ceyofp\" android:exported=\"false\" android:grantUriPermissions=\"true\" />\n  ";
        int ap = t.LastIndexOf("</application>");
        if (ap < 0) return;
        t = t.Insert(ap, provider);
        if (!t.Contains("REQUEST_INSTALL_PACKAGES"))
        {
            int a0 = t.IndexOf("<application");
            if (a0 > 0) t = t.Insert(a0, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
        }
        File.WriteAllText(man, t);
    }
}
#endif
