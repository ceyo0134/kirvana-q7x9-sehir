#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

/// <summary>Android manifesti: APK kurma izni, kurulum ekranina dosya veren saglayici, oyunu gorebilme.</summary>
public class LauncherManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 10; } }
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string m = Path.Combine(path, "src/main/AndroidManifest.xml"), t = File.ReadAllText(m);
        if (t.Contains("CeyoLauncherProvider")) return;
        t = t.Insert(t.LastIndexOf("</application>"), "    <provider android:name=\"com.ceyo.launcher.CeyoLauncherProvider\" android:authorities=\"${applicationId}.apk\" android:exported=\"false\" android:grantUriPermissions=\"true\" />\n  ");
        t = t.Insert(t.IndexOf("<application"), "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  <queries><package android:name=\"com.ceyo.ceyocity\" /></queries>\n  ");
        string[] a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-ltestapk");
        if (i >= 0 && i + 1 < a.Length && a[i + 1] == "1" && !t.Contains("usesCleartextTraffic")) t = t.Replace("<application", "<application android:usesCleartextTraffic=\"true\"");   // sadece deneme: yerel sunucu
        File.WriteAllText(m, t);
    }
}
#endif
