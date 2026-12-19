#if UNITY_EDITOR
using System.IO;
using UnityEditor.Android;

/// <summary>Oyun ici guncelleme icin FileProvider + kurulum izni (gradle projesine eklenir).</summary>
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
            "    <provider android:name=\"androidx.core.content.FileProvider\" android:authorities=\"${applicationId}.ceyofp\" android:exported=\"false\" android:grantUriPermissions=\"true\">\n" +
            "      <meta-data android:name=\"android.support.FILE_PROVIDER_PATHS\" android:resource=\"@xml/ceyo_paths\" />\n" +
            "    </provider>\n  ";
        int ap = t.LastIndexOf("</application>");
        if (ap < 0) return;
        t = t.Insert(ap, provider);
        if (!t.Contains("REQUEST_INSTALL_PACKAGES"))
        {
            int a0 = t.IndexOf("<application");
            if (a0 > 0) t = t.Insert(a0, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
        }
        File.WriteAllText(man, t);
        string xmlDir = Path.Combine(path, "src/main/res/xml");
        Directory.CreateDirectory(xmlDir);
        File.WriteAllText(Path.Combine(xmlDir, "ceyo_paths.xml"),
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<paths>\n" +
            "  <cache-path name=\"c\" path=\".\" />\n  <files-path name=\"f\" path=\".\" />\n" +
            "  <external-cache-path name=\"ec\" path=\".\" />\n  <external-files-path name=\"ef\" path=\".\" />\n</paths>\n");
    }
}
#endif
