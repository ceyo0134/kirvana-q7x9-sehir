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

    public static void Windows() { Yap(BuildTarget.StandaloneWindows64, "build/StandaloneWindows64/CeyoLauncher.exe"); }
    public static void Linux() { Yap(BuildTarget.StandaloneLinux64, "build/StandaloneLinux64/CeyoLauncher"); }

    static void Yap(BuildTarget hedef, string yol)
    {
        try
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-customBuildPath" && !string.IsNullOrEmpty(a[i + 1])) yol = a[i + 1];
            if (hedef == BuildTarget.StandaloneWindows64 && !yol.EndsWith(".exe")) yol += ".exe";
            PlayerSettings.companyName = "ceyo0134";
            PlayerSettings.productName = "Ceyo Launcher";
            PlayerSettings.bundleVersion = Surum;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1200; PlayerSettings.defaultScreenHeight = 675;
            PlayerSettings.resizableWindow = false; PlayerSettings.allowFullscreenSwitch = false;
            PlayerSettings.runInBackground = true; PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;   // sadece yerel deneme sunucusu icin; gercek adres https, dosyalar ayrica imzali
            if (hedef == BuildTarget.StandaloneWindows64)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(hedef, false);
                PlayerSettings.SetGraphicsAPIs(hedef, new[] { GraphicsDeviceType.Direct3D11 });
            }
            Texture2D ikon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon.png");
            if (ikon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ikon }, IconKind.Any);
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), "Assets/Scenes/Launcher.unity");
            Directory.CreateDirectory(Path.GetDirectoryName(yol));
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Launcher.unity" }, locationPathName = yol, target = hedef, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.CompressWithLz4HC });
            Debug.Log("[LAUNCHER] " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB");
            if (r.summary.result != BuildResult.Succeeded) throw new Exception("derleme basarisiz");
        }
        catch (Exception e) { Debug.LogError("LAUNCHER BUILD HATASI: " + e); EditorApplication.Exit(1); }
    }
}
