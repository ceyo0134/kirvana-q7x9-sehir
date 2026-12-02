using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Batchmode derleme: arac verilerini (KCR2) mesh/malzeme/prefab'a cevirir, sahneyi kurar,
/// oyuncu ayarlarini yapar ve Android APK uretir. game-ci: buildMethod = KirvanaBuild.Android
/// </summary>
public static class KirvanaBuild
{
    const string CarDir = "Assets/CarData";
    const string GenMesh = "Assets/Generated/Mesh";
    const string GenMat = "Assets/Generated/Mat";
    const string ResCars = "Assets/Resources/Cars";
    const string ResMat = "Assets/Resources/Mat";
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Kirvana/Hazirla")]
    public static void Prepare()
    {
        Log("Hazirlik basladi");
        EditorSettings.serializationMode = SerializationMode.ForceBinary;
        foreach (string d in new[] { "Assets/Generated", GenMesh, GenMat, "Assets/Resources", ResCars, ResMat, "Assets/Scenes" })
            if (!AssetDatabase.IsValidFolder(d))
            {
                string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
            }
        AssetDatabase.Refresh();
        Textures();
        Templates();
        Cars();
        MakeScene();
        Settings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Log("Hazirlik bitti");
    }

    [MenuItem("Kirvana/Android APK")]
    public static void Android()
    {
        try
        {
            Prepare();
            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/Android/KirvanaCity.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            BuildPlayerOptions o = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport r = BuildPipeline.BuildPlayer(o);
            Log("Derleme sonucu: " + r.summary.result + "  boyut: " + (r.summary.totalSize / (1024 * 1024)) + " MB  hata: " + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded)
            {
                foreach (BuildStep s in r.steps)
                    foreach (BuildStepMessage m in s.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) Log("HATA: " + m.content);
                throw new Exception("Derleme basarisiz: " + r.summary.result);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("KIRVANA BUILD HATASI: " + e);
            EditorApplication.Exit(1);
        }
    }

    static void Log(string s)
    {
        Debug.Log("[KIRVANA] " + s);
    }

    static string Arg(string name)
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == name) return a[i + 1];
        return null;
    }

    // ---------------------------------------------------------------- dokular
    static void Textures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CarDir, "Assets/Resources/Tex", "Assets/Icon" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool city = p.Contains("/Resources/Tex/");
            bool icon = p.Contains("/Icon/");
            bool changed = false;
            int max = icon ? 512 : (city ? 1024 : 512);
            if (ti.maxTextureSize != max) { ti.maxTextureSize = max; changed = true; }
            if (!ti.mipmapEnabled && !icon) { ti.mipmapEnabled = true; changed = true; }
            TextureWrapMode wm = city ? TextureWrapMode.Repeat : TextureWrapMode.Repeat;
            if (ti.wrapMode != wm) { ti.wrapMode = wm; changed = true; }
            if (city && ti.anisoLevel != 4) { ti.anisoLevel = 4; changed = true; }
            bool alpha = ti.DoesSourceTextureHaveAlpha();
            if (ti.alphaIsTransparency != alpha) { ti.alphaIsTransparency = alpha; changed = true; }
            if (ti.textureCompression != TextureImporterCompression.Compressed) { ti.textureCompression = TextureImporterCompression.Compressed; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
        Log("Dokular ayarlandi");
    }

    // ---------------------------------------------------------------- malzeme sablonlari
    static void SetMode(Material m, int mode)
    {
        switch (mode)
        {
            case 0:
                m.SetOverrideTag("RenderType", "");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.Zero);
                m.SetInt("_ZWrite", 1);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = -1;
                break;
            case 1:
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.Zero);
                m.SetInt("_ZWrite", 1);
                m.EnableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetFloat("_Cutoff", 0.5f);
                m.renderQueue = (int)RenderQueue.AlphaTest;
                break;
            case 2:
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
                break;
            default:
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
                break;
        }
        m.SetFloat("_Mode", mode);
    }

    static Material NewStd(string name)
    {
        Material m = new Material(Shader.Find("Standard"));
        m.name = name;
        return m;
    }

    static void Save(Material m, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static void Templates()
    {
        Material o = NewStd("Opaque"); SetMode(o, 0); Save(o, ResMat + "/Opaque.mat");
        Material e = NewStd("Emissive"); SetMode(e, 0); e.EnableKeyword("_EMISSION"); e.SetColor("_EmissionColor", Color.white);
        e.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; Save(e, ResMat + "/Emissive.mat");
        Material f = NewStd("Fade"); SetMode(f, 2); f.color = new Color(1, 1, 1, 0.4f); Save(f, ResMat + "/Fade.mat");
        Material c = NewStd("Cutout"); SetMode(c, 1); Save(c, ResMat + "/Cutout.mat");
        Material t = NewStd("Transparent"); SetMode(t, 3); t.color = new Color(1, 1, 1, 0.3f); Save(t, ResMat + "/Transparent.mat");
        // dokulu sablon (ana doku varyanti icin)
        Material ot = NewStd("OpaqueTex"); SetMode(ot, 0); ot.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Tex/asphalt.jpg"); Save(ot, ResMat + "/OpaqueTex.mat");
        Log("Malzeme sablonlari olusturuldu");
    }

    // ---------------------------------------------------------------- araclar
    static string ReadStr(BinaryReader br)
    {
        int n = br.ReadInt32();
        return System.Text.Encoding.UTF8.GetString(br.ReadBytes(n));
    }

    static string Safe(string s)
    {
        char[] c = s.ToCharArray();
        for (int i = 0; i < c.Length; i++) if (!char.IsLetterOrDigit(c[i]) && c[i] != '_') c[i] = '_';
        string r = new string(c);
        return r.Length > 40 ? r.Substring(0, 40) : r;
    }

    static void Cars()
    {
        string[] files = Directory.GetFiles(CarDir, "*.bytes");
        Array.Sort(files);
        foreach (string f in files)
        {
            try { ImportCar(f.Replace('\\', '/')); }
            catch (Exception e) { Debug.LogError("[KIRVANA] Arac aktarilamadi " + f + ": " + e); }
        }
        Log(files.Length + " arac aktarildi");
    }

    static void ImportCar(string path)
    {
        string key = Path.GetFileNameWithoutExtension(path);
        byte[] data = File.ReadAllBytes(path);
        using (BinaryReader br = new BinaryReader(new MemoryStream(data)))
        {
            string magic = new string(br.ReadChars(4));
            if (magic != "KCR2") throw new Exception("bicim hatali: " + magic);
            int nm = br.ReadInt32();
            Material[] mats = new Material[nm];
            for (int i = 0; i < nm; i++)
            {
                string name = ReadStr(br);
                Color col = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                float metal = br.ReadSingle(), smooth = br.ReadSingle();
                Color emis = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), 1f);
                int alpha = br.ReadInt32();
                string tex = ReadStr(br);
                Material m = NewStd(key + "_" + i + "_" + Safe(name));
                int mode = alpha == 1 ? 1 : (alpha == 2 ? 3 : 0);
                SetMode(m, mode);
                Color g = col.gamma;
                g.a = col.a;
                m.color = g;
                m.SetFloat("_Metallic", Mathf.Clamp(metal, 0f, 0.9f));
                m.SetFloat("_Glossiness", Mathf.Clamp(smooth, 0.05f, 0.93f));
                if (emis.r + emis.g + emis.b > 0.01f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emis.gamma);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                if (!string.IsNullOrEmpty(tex))
                {
                    Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(CarDir + "/" + tex + ".png");
                    if (t != null) m.mainTexture = t;
                }
                Save(m, GenMat + "/" + m.name + ".mat");
                mats[i] = m;
            }
            int np = br.ReadInt32();
            GameObject root = new GameObject(key);
            for (int p = 0; p < np; p++)
            {
                string pname = ReadStr(br);
                Vector3 pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                int ns = br.ReadInt32();
                List<Vector3> V = new List<Vector3>();
                List<Vector3> N = new List<Vector3>();
                List<Vector2> U = new List<Vector2>();
                List<int[]> T = new List<int[]>();
                List<Material> M = new List<Material>();
                for (int s = 0; s < ns; s++)
                {
                    int mi = br.ReadInt32();
                    int nv = br.ReadInt32();
                    int b = V.Count;
                    Vector3[] pv = new Vector3[nv];
                    for (int k = 0; k < nv; k++) pv[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int k = 0; k < nv; k++) N.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
                    for (int k = 0; k < nv; k++) U.Add(new Vector2(br.ReadSingle(), br.ReadSingle()));
                    V.AddRange(pv);
                    int ni = br.ReadInt32();
                    int[] idx = new int[ni];
                    for (int k = 0; k < ni; k++) idx[k] = br.ReadInt32() + b;
                    T.Add(idx);
                    M.Add(mi >= 0 && mi < mats.Length ? mats[mi] : mats[0]);
                }
                Mesh mesh = new Mesh();
                mesh.name = key + "_" + pname;
                mesh.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(V);
                mesh.SetNormals(N);
                mesh.SetUVs(0, U);
                mesh.subMeshCount = T.Count;
                for (int s = 0; s < T.Count; s++) mesh.SetTriangles(T[s], s, false);
                mesh.RecalculateBounds();
                MeshUtility.Optimize(mesh);
                string mp = GenMesh + "/" + key + "_" + pname + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
                AssetDatabase.CreateAsset(mesh, mp);
                GameObject part = new GameObject(pname);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = pivot;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterials = M.ToArray();
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
            string pp = ResCars + "/" + key + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, pp);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    // ---------------------------------------------------------------- sahne
    static void MakeScene()
    {
        Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject sun = new GameObject("Gunes");
        Light l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.shadows = LightShadows.Soft;
        l.intensity = 1.25f;
        sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
        GameObject boot = new GameObject("Oyun");
        boot.AddComponent<Kirvana.Game>();
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.sun = l;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.7f, 0.78f, 0.88f);
        RenderSettings.fogStartDistance = 150f;
        RenderSettings.fogEndDistance = 420f;
        Lightmapping.bakedGI = false;
        Lightmapping.realtimeGI = false;
        Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
        EditorSceneManager.SaveScene(sc, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Log("Sahne kaydedildi");
    }

    // ---------------------------------------------------------------- oyuncu ayarlari
    static void Settings()
    {
        PlayerSettings.companyName = "Ceyo";
        PlayerSettings.productName = "Kirvana City";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ceyo.kirvanacity");
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel21;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetMobileMTRendering(BuildTargetGroup.Android, true);
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.07f, 0.07f, 0.1f);
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        QualitySettings.realtimeReflectionProbes = true;
        Log("Oyuncu ayarlari yapildi");
    }
}
