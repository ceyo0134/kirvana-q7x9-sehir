using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Resimler: sikistirmasiz, mipmap'siz (arayuz keskin kalsin).</summary>
public class LauncherDoku : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        TextureImporter t = (TextureImporter)assetImporter;
        t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 2048; t.wrapMode = TextureWrapMode.Clamp;
        t.textureCompression = assetPath.Contains("/Fon/") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        t.alphaIsTransparency = assetPath.EndsWith("logo.png");
    }
}

public static class LauncherBuild
{
    public const string Surum = "1.0";
    public const string SurumAndroid = "1.0";

    public static void Windows() { Yap(BuildTarget.StandaloneWindows64, "build/StandaloneWindows64/CeyoLauncher.exe"); }
    public static void Linux() { Yap(BuildTarget.StandaloneLinux64, "build/StandaloneLinux64/CeyoLauncher"); }

    static string Arg(string ad)
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < a.Length; i++) if (a[i] == ad && !string.IsNullOrEmpty(a[i + 1])) return a[i + 1];
        return null;
    }

    /// <summary>Android launcher'i. Anahtar depoda durmaz: .github/scripts/launcher-anahtar.sh getirir. "-ltestapk 1": sanal telefon icin x86 da ekler.</summary>
    public static void Android()
    {
        try
        {
            bool test = Arg("-ltestapk") == "1";
            string yol = Arg("-customBuildPath") ?? "build/Android/CeyoLauncher.apk";
            Ortak(SurumAndroid);
            NamedBuildTarget nt = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(nt, "com.ceyo.launcher");
            PlayerSettings.SetScriptingBackend(nt, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(nt, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | (test ? AndroidArchitecture.X86_64 : 0);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            string[] s = SurumAndroid.Split('.');
            PlayerSettings.Android.bundleVersionCode = int.Parse(s[0]) * 1000 + int.Parse(s[1]);
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            const string ks = "imza.keystore";      // is akisi koyar, derleme sonunda siler (depoda yok)
            if (File.Exists(ks))
            {
                string sf = File.ReadAllText("imza.sifre").Trim();
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(ks); PlayerSettings.Android.keystorePass = sf;
                PlayerSettings.Android.keyaliasName = "ceyolauncher"; PlayerSettings.Android.keyaliasPass = sf;
            }
            else if (!test) throw new Exception("launcher anahtari yok");
            EditorUserBuildSettings.buildAppBundle = false;
            Kur(BuildTarget.Android, BuildTargetGroup.Android, yol);
        }
        catch (Exception e) { Debug.LogError("LAUNCHER BUILD HATASI: " + e); EditorApplication.Exit(1); }
    }

    static void Ortak(string surum)
    {
        PlayerSettings.companyName = "ceyo0134";
        PlayerSettings.productName = "Ceyo Launcher";
        PlayerSettings.bundleVersion = surum;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;   // sadece yerel deneme sunucusu icin; gercek adres https, dosyalar ayrica imzali
        Texture2D ikon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon.png");
        if (ikon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ikon }, IconKind.Any);
    }

    static void Kur(BuildTarget hedef, BuildTargetGroup grup, string yol)
    {
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), "Assets/Scenes/Launcher.unity");
        Directory.CreateDirectory(Path.GetDirectoryName(yol));
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Launcher.unity" }, locationPathName = yol, target = hedef, targetGroup = grup, options = BuildOptions.CompressWithLz4HC });
        Debug.Log("[LAUNCHER] " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB");
        if (r.summary.result != BuildResult.Succeeded) throw new Exception("derleme basarisiz");
    }

    static void Yap(BuildTarget hedef, string yol)
    {
        try
        {
            yol = Arg("-customBuildPath") ?? yol;
            if (hedef == BuildTarget.StandaloneWindows64 && !yol.EndsWith(".exe")) yol += ".exe";
            Ortak(Surum);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1200; PlayerSettings.defaultScreenHeight = 675;
            PlayerSettings.resizableWindow = false; PlayerSettings.allowFullscreenSwitch = false;
            PlayerSettings.runInBackground = true; PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
            if (hedef == BuildTarget.StandaloneWindows64)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(hedef, false);
                PlayerSettings.SetGraphicsAPIs(hedef, new[] { GraphicsDeviceType.Direct3D11 });
            }
            Kur(hedef, BuildTargetGroup.Standalone, yol);
        }
        catch (Exception e) { Debug.LogError("LAUNCHER BUILD HATASI: " + e); EditorApplication.Exit(1); }
    }
}
