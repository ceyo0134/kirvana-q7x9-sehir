using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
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
    const string PropDir = "Assets/PropData";
    const string ResProps = "Assets/Resources/Props";
    const string ResPropMat = "Assets/Resources/PropMat";

    [MenuItem("Kirvana/Hazirla")]
    public static void Prepare()
    {
        Log("Hazirlik basladi");
        EditorSettings.serializationMode = SerializationMode.ForceBinary;
        foreach (string d in new[] { "Assets/Generated", GenMesh, GenMat, "Assets/Resources", ResCars, ResMat, "Assets/Resources/People", ResProps, ResPropMat, "Assets/Scenes" })
            if (!AssetDatabase.IsValidFolder(d))
            {
                string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(d));
            }
        AssetDatabase.Refresh();
#if UNITY_2022_2_OR_NEWER
        // araba dokulari icin kalite kademesi gruplari (oyunda Game.CarTextureTier ayarlar)
        foreach (string gname in new[] { "Arac", "Arac4K" })
            if (!TextureMipmapLimitGroups.HasGroup(gname)) TextureMipmapLimitGroups.CreateGroup(gname);
#endif
        Textures();
        Templates();
        Cars();
        Props();
        People();
        MakeScene();
        Settings();
        PlayerAccountsSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Log("Hazirlik bitti");
    }

    // E-posta girisi (Unity Player Accounts): istemci kimligi projede acildi (sahibin hesabiyla, Unity API).
    const string PlayerAccountsClientId = "3020ea85-a06b-475b-97c3-b36c64775c99";

    static void PlayerAccountsSettings()
    {
        Type t = null;
        foreach (System.Reflection.Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType("Unity.Services.Authentication.PlayerAccounts.UnityPlayerAccountSettings");
            if (t != null) break;
        }
        if (t == null) { Log("UYARI: UnityPlayerAccountSettings bulunamadi, e-posta girisi calismaz"); return; }
        const string path = "Assets/Resources/UnityPlayerAccountSettings.asset";
        ScriptableObject so = AssetDatabase.LoadAssetAtPath(path, t) as ScriptableObject;
        bool yeni = so == null;
        if (yeni) so = ScriptableObject.CreateInstance(t);
        System.Reflection.FieldInfo f = t.GetField("clientId", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        if (f == null) { Log("UYARI: clientId alani yok"); return; }
        f.SetValue(so, PlayerAccountsClientId);
        if (yeni) AssetDatabase.CreateAsset(so, path); else EditorUtility.SetDirty(so);
        Log("E-posta girisi ayari yazildi: " + path);
    }

    [MenuItem("Kirvana/Android APK")]
    public static void Android()
    {
        try
        {
            Prepare();
            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/Android/CeyoCity.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorUserBuildSettings.buildAppBundle = false;
#if !UNITY_2022_1_OR_NEWER
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
#endif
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

    /// <summary>Play Store paketi (AAB): kendi kendini guncelleme yok, hedef Android 16 (API 36), buyuk dosyalar ayri varlik paketinde.</summary>
    public static void AndroidPlay()
    {
        try
        {
            Prepare();
            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/Android/CeyoCity.aab";
            if (!path.EndsWith(".aab")) path += ".aab";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            CeyoAndroidPost.play = true;
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.splitApplicationBinary = true;
            string[] sp = PlayerSettings.bundleVersion.Split('.');
            int no; if (!int.TryParse(sp[sp.Length - 1], out no)) no = 0;
            PlayerSettings.Android.bundleVersionCode = 70000 + no;   // Play her yuklemede daha buyuk numara ister
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                extraScriptingDefines = new[] { "CEYO_PLAY" },
                options = BuildOptions.None
            });
            Log("Play derleme: " + r.summary.result + "  " + (r.summary.totalSize / (1024 * 1024)) + " MB  hata: " + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded) throw new Exception("Play derleme basarisiz");
        }
        catch (Exception e)
        {
            Debug.LogError("KIRVANA BUILD HATASI: " + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>Bilgisayar surumu (Windows 64 bit). Ceyo Launcher bu klasoru ZIP olarak indirir.</summary>
    public static void Windows()
    {
        try
        {
            Prepare();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;        // online odada pencere degisince oyun donmasin
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/StandaloneWindows64/CeyoCity.exe";
            if (!path.EndsWith(".exe")) path += ".exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.CompressWithLz4HC
            });
            Log("Windows derleme: " + r.summary.result + "  " + (r.summary.totalSize / (1024 * 1024)) + " MB  hata: " + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded) throw new Exception("Windows derleme basarisiz");
        }
        catch (Exception e)
        {
            Debug.LogError("KIRVANA BUILD HATASI: " + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>Test icin Linux oyuncusu (sanal makinede xvfb ile calistirilip ekran goruntusu alinir).</summary>
    public static void Linux()
    {
        try
        {
            Prepare();
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
#else
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
#endif
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore });
            string path = Arg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/StandaloneLinux64/CeyoCity";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            });
            Log("Linux derleme: " + r.summary.result + "  " + (r.summary.totalSize / (1024 * 1024)) + " MB");
            if (r.summary.result != BuildResult.Succeeded) throw new Exception("Linux derleme basarisiz");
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
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CarDir, "Assets/Resources/Tex", "Assets/Icon", PropDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool city = p.Contains("/Resources/Tex/");
            bool icon = p.Contains("/Icon/");
            bool changed = false;
            bool prop = p.Contains("/PropData/");
            bool car = p.StartsWith(CarDir + "/");
            bool splash = p.Contains("/Icon/splash_");
            if (p.EndsWith("/Tex/gurultu.png"))
            {
                // golgelendirici gurultusu: renk degil veri (dogrusal, sikistirmasiz)
                if (ti.sRGBTexture || ti.textureCompression != TextureImporterCompression.Uncompressed)
                { ti.sRGBTexture = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 512; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport(); }
                continue;
            }
            if (splash)
            {
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = false; ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
                continue;
            }
            int srcW = 0, srcH = 0;
#if UNITY_2021_2_OR_NEWER
            if (car) ti.GetSourceTextureWidthAndHeight(out srcW, out srcH);
#endif
            bool realProp = prop && Path.GetFileName(p).StartsWith("r_");
            int max = icon ? 512 : (city ? 1024 : (realProp ? (Path.GetFileName(p).StartsWith("r_b") ? 2048 : 1024) : (prop ? 256 : (car ? 4096 : 512))));
            if (ti.maxTextureSize != max) { ti.maxTextureSize = max; changed = true; }
            if (realProp)
            {
                TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings("Android");
                if (!ps.overridden || ps.format != TextureImporterFormat.ASTC_6x6 || ps.maxTextureSize != max)
                {
                    ps.overridden = true; ps.format = TextureImporterFormat.ASTC_6x6; ps.maxTextureSize = max; ps.compressionQuality = 50;
                    ti.SetPlatformTextureSettings(ps);
                    changed = true;
                }
                if (ti.anisoLevel != 4) { ti.anisoLevel = 4; changed = true; }
            }
            if (car)
            {
                bool big = Mathf.Max(srcW, srcH) >= 4096;
#if UNITY_2022_2_OR_NEWER
                string grp = big ? "Arac4K" : "Arac";
                if (ti.mipmapLimitGroupName != grp) { ti.mipmapLimitGroupName = grp; changed = true; }
#endif
                // Android: 4K dokular ASTC 8x8 (2 bit/piksel), digerleri ASTC 6x6 -> APK boyutu makul kalir
                TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings("Android");
                TextureImporterFormat fmt = big ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6;
                if (!ps.overridden || ps.format != fmt || ps.maxTextureSize != max)
                {
                    ps.overridden = true; ps.format = fmt; ps.maxTextureSize = max;
                    ps.compressionQuality = 50;
                    ti.SetPlatformTextureSettings(ps);
                    changed = true;
                }
            }
            if (!ti.mipmapEnabled && !icon) { ti.mipmapEnabled = true; changed = true; }
            TextureWrapMode wm = city ? TextureWrapMode.Repeat : TextureWrapMode.Repeat;
            if (ti.wrapMode != wm) { ti.wrapMode = wm; changed = true; }
            if (p.EndsWith("/Tex/agac.png") && !ti.mipMapsPreserveCoverage) { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.45f; changed = true; }   // uzakta yapraklar erimesin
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

    static Shader ceyoSh;
    static Material NewStd(string name)
    {
        if (ceyoSh == null) ceyoSh = Shader.Find("Ceyo/Standart");
        if (ceyoSh == null) { Debug.LogError("[KIRVANA] Ceyo/Standart bulunamadi, Standard kullaniliyor"); ceyoSh = Shader.Find("Standard"); }
        Material m = new Material(ceyoSh);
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
        Shader ish = Shader.Find("Ceyo/Isik");
        if (ish != null) { Material im = new Material(ish); im.name = "Isik"; Save(im, ResMat + "/Isik.mat"); }
        else Debug.LogError("[KIRVANA] Ceyo/Isik bulunamadi");
        Log("Malzeme sablonlari olusturuldu");
    }

    // ---------------------------------------------------------------- araclar
    static bool IsLogoMat(Material m) { return m != null && m.name.EndsWith("LOGO_BLACK"); }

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
            if (f.EndsWith(".lod.bytes")) continue;
            try { ImportCar(f.Replace('\\', '/')); }
            catch (Exception e) { Debug.LogError("[KIRVANA] Arac aktarilamadi " + f + ": " + e); }
        }
        Log(files.Length + " arac aktarildi");
    }

    class CarSub { public int mi; public Vector3[] V; public Vector3[] N; public Vector2[] U; public int[] I; }
    class CarPart { public string name; public Vector3 pivot; public readonly List<CarSub> subs = new List<CarSub>(); }

    /// <summary>
    /// KCR2 -> prefab. Performans: duz renkli malzemeler tek "palet" malzemesinde birlesir (cizim cagrisi 5-10 kat azalir),
    /// uzak mesafe icin tek malzemeli, sadelestirilmis LOD1 modeli + LODGroup uretilir.
    /// </summary>
    static void ImportCar(string path)
    {
        string key = Path.GetFileNameWithoutExtension(path);
        byte[] data = File.ReadAllBytes(path);
        Material[] mats;
        int[] alphaMode;
        bool[] emissive;
        string[] texName;
        List<CarPart> parts = new List<CarPart>();
        float[] area;
        using (BinaryReader br = new BinaryReader(new MemoryStream(data)))
        {
            string magic = new string(br.ReadChars(4));
            if (magic != "KCR2") throw new Exception("bicim hatali: " + magic);
            int nm = br.ReadInt32();
            mats = new Material[nm];
            alphaMode = new int[nm];
            emissive = new bool[nm];
            texName = new string[nm];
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
                alphaMode[i] = alpha;
                texName[i] = tex;
                if (emis.r + emis.g + emis.b > 0.01f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emis.gamma);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    emissive[i] = true;
                }
                if (!string.IsNullOrEmpty(tex))
                {
                    Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(CarDir + "/" + tex + ".png");
                    if (t == null) t = AssetDatabase.LoadAssetAtPath<Texture2D>(CarDir + "/" + tex + ".jpg");
                    if (t != null) m.mainTexture = t;
                }
                mats[i] = m;
            }
            area = new float[Mathf.Max(1, nm)];
            int np = br.ReadInt32();
            for (int p = 0; p < np; p++)
            {
                CarPart cp = new CarPart();
                cp.name = ReadStr(br);
                cp.pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                int ns = br.ReadInt32();
                for (int s = 0; s < ns; s++)
                {
                    CarSub sb = new CarSub();
                    sb.mi = br.ReadInt32();
                    int nv = br.ReadInt32();
                    sb.V = new Vector3[nv]; sb.N = new Vector3[nv]; sb.U = new Vector2[nv];
                    for (int k = 0; k < nv; k++) sb.V[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int k = 0; k < nv; k++) sb.N[k] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int k = 0; k < nv; k++) sb.U[k] = new Vector2(br.ReadSingle(), br.ReadSingle());
                    int ni = br.ReadInt32();
                    sb.I = new int[ni];
                    for (int k = 0; k < ni; k++) sb.I[k] = br.ReadInt32();
                    if (sb.mi < 0 || sb.mi >= nm) sb.mi = 0;
                    for (int k = 0; k + 2 < ni; k += 3)
                        area[sb.mi] += Vector3.Cross(sb.V[sb.I[k + 1]] - sb.V[sb.I[k]], sb.V[sb.I[k + 2]] - sb.V[sb.I[k]]).magnitude * 0.5f;
                    cp.subs.Add(sb);
                }
                parts.Add(cp);
            }
        }
        // --- marka logolari: eskiden siyaha boyaniyordu ama siyah sekil logonun kendisi olarak gorunuyordu -> tamamen sil
        int logoTris = 0;
        foreach (CarPart cp in parts)
        {
            if (!cp.subs.Exists(sb => !IsLogoMat(mats[sb.mi]))) continue;   // parca tamamen logoysa (olmamali) bos birakma
            foreach (CarSub sb in cp.subs) if (IsLogoMat(mats[sb.mi])) logoTris += sb.I.Length / 3;
            cp.subs.RemoveAll(sb => IsLogoMat(mats[sb.mi]));
        }
        if (logoTris > 0) Debug.Log("logo silindi: " + key + " ucgen=" + logoTris);
        // --- malzeme istatistikleri: alan, teker alani, agirlik merkezi
        int n = mats.Length;
        Vector3[] cen = new Vector3[n];
        float[] cw = new float[n], wheelA = new float[n];
        float zmin = float.MaxValue, zmax = float.MinValue, ymin = float.MaxValue, ymax = float.MinValue;
        foreach (CarPart cp in parts)
        {
            bool wheelPart = cp.name.StartsWith("wheel");
            foreach (CarSub sb in cp.subs)
                for (int k = 0; k + 2 < sb.I.Length; k += 3)
                {
                    Vector3 a = sb.V[sb.I[k]] + cp.pivot, b = sb.V[sb.I[k + 1]] + cp.pivot, c = sb.V[sb.I[k + 2]] + cp.pivot;
                    float ar = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                    cen[sb.mi] += (a + b + c) / 3f * ar; cw[sb.mi] += ar;
                    if (wheelPart) wheelA[sb.mi] += ar;
                    zmin = Mathf.Min(zmin, a.z); zmax = Mathf.Max(zmax, a.z);
                    ymin = Mathf.Min(ymin, a.y); ymax = Mathf.Max(ymax, a.y);
                }
        }
        float[] lum = new float[n];
        for (int i = 0; i < n; i++)
        {
            Color c = mats[i].color;
            if (mats[i].mainTexture != null && !string.IsNullOrEmpty(texName[i])) { Color t = AvgTex(texName[i]); c = new Color(c.r * t.r, c.g * t.g, c.b * t.b); }
            lum[i] = Lum(c);
        }
        int paintIdx = PickPaint(mats, alphaMode, cw, wheelA, cen, lum, ymin, ymax - ymin);
        if (key == "bavaro_m") paintIdx = 0;
        // kitli modellerde otomatik secim tutmayanlar: boya malzemesi adiyla
        if (key == "g_entity_kit" && n > 15) paintIdx = 15;   // kirmizi govde (malzeme adlari anlamsiz)
        { int ov = PaintOverride(key); if (ov >= 0 && ov < n) paintIdx = ov; }   // tools: gorunur dis yuzeye gore secilmis boya
        TuneCarMats(mats, area, paintIdx);
        FixBavaro(key, mats);
        FixCivil(key, mats);
        if (paintIdx >= 0 && paintIdx < n && mats[paintIdx].HasProperty("_Vernik")) { mats[paintIdx].SetFloat("_Vernik", 1f); mats[paintIdx].EnableKeyword("_VERNIK"); }   // cila katmani (sadece boya: fazladan yansima okur)

        // --- modifiye icin malzeme rolleri: boya, jant, cam, on far (bunlar palete girmez, calisirken boyanir)
        bool[] own = new bool[n];
        List<string> rimL = new List<string>(), glassL = new List<string>(), headL = new List<string>();
        {
            float zl = Mathf.Max(0.5f, zmax - zmin);
            int rim = PickRim(mats, alphaMode, wheelA, lum);
            if (rim >= 0 && rim != paintIdx) { own[rim] = true; rimL.Add(mats[rim].name); }
            for (int i = 0; i < n; i++)
            {
                if (cw[i] <= 0f) continue;
                string nm = mats[i].name.ToLowerInvariant();
                Vector3 cc = cen[i] / cw[i];
                bool front = cc.z > zmin + zl * 0.72f;
                if (alphaMode[i] == 2 && wheelA[i] <= 0f && !front && !nm.Contains("light") && !nm.Contains("plate")) { own[i] = true; glassL.Add(mats[i].name); }
                else if (front && (emissive[i] || nm.Contains("headl") || nm.Contains("head_l") || nm.Contains("xenon")) && wheelA[i] <= 0f && alphaMode[i] != 2)
                { own[i] = true; headL.Add(mats[i].name); }
            }
            if (paintIdx >= 0) own[paintIdx] = true;
        }

        // --- palet sinifi: 0 opak duz, 1 saydam duz, -1 kendi malzemesi (dokulu / isikli)
        int[] cls = new int[n];
        List<int> palO = new List<int>(), palT = new List<int>();
        int[] slot = new int[n];
        for (int i = 0; i < n; i++)
        {
            bool tex = mats[i].mainTexture != null;
            if (tex || emissive[i] || own[i]) { cls[i] = -1; continue; }
            if (alphaMode[i] == 2) { cls[i] = 1; slot[i] = palT.Count; palT.Add(i); }
            else { cls[i] = 0; slot[i] = palO.Count; palO.Add(i); }
        }
        Material matO = palO.Count > 0 ? PaletteMat(key + "_paletO", palO, mats, false, 0) : null;
        Material matT = palT.Count > 0 ? PaletteMat(key + "_paletT", palT, mats, true, 3) : null;
        for (int i = 0; i < n; i++) if (cls[i] < 0) Save(mats[i], GenMat + "/" + mats[i].name + ".mat");
        int sideO = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1, palO.Count))));
        int sideT = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1, palT.Count))));

        GameObject root = new GameObject(key);
        List<Renderer> lod0 = new List<Renderer>();
        int drawBefore = 0, drawAfter = 0;
        foreach (CarPart cp in parts)
        {
            // malzemeye gore grupla
            Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();
            List<Material> order = new List<Material>();
            List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            List<Vector2> U = new List<Vector2>();
            foreach (CarSub sb in cp.subs)
            {
                drawBefore++;
                int c = cls[sb.mi];
                Material fm = c == 0 ? matO : c == 1 ? matT : mats[sb.mi];
                int b = V.Count;
                V.AddRange(sb.V);
                N.AddRange(sb.N);
                if (c < 0) U.AddRange(sb.U);
                else
                {
                    int side = c == 0 ? sideO : sideT;
                    int sl = slot[sb.mi];
                    Vector2 uv = new Vector2((sl % side + 0.5f) / side, (sl / side + 0.5f) / side);
                    for (int k = 0; k < sb.V.Length; k++) U.Add(uv);
                }
                List<int> l;
                if (!tris.TryGetValue(fm, out l)) { l = new List<int>(); tris[fm] = l; order.Add(fm); }
                for (int k = 0; k < sb.I.Length; k++) l.Add(sb.I[k] + b);
            }
            // saydamlar sona
            order.Sort((x, y) => x.renderQueue.CompareTo(y.renderQueue));
            Mesh mesh = new Mesh();
            mesh.name = key + "_" + cp.name;
            mesh.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, U);
            mesh.subMeshCount = order.Count;
            for (int s = 0; s < order.Count; s++) mesh.SetTriangles(tris[order[s]], s, false);
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            drawAfter += order.Count;
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);   // APK'da yer: gozle fark edilmez
            string mp = GenMesh + "/" + key + "_" + cp.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
            GameObject part = new GameObject(cp.name);
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = cp.pivot;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = part.AddComponent<MeshRenderer>();
            mr.sharedMaterials = order.ToArray();
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            lod0.Add(mr);
        }

        // --- LOD1: tum parcalar tek mesh, tek malzeme, sadelestirilmis
        int lodTris = 0;
        if (parts.Count > 1 || data.Length > 200000)
        {
            Mesh lm = BuildLod1(key, parts, mats, texName, out lodTris);
            if (lm != null)
            {
                GameObject lg = new GameObject("lod1");
                lg.transform.SetParent(root.transform, false);
                lg.AddComponent<MeshFilter>().sharedMesh = lm;
                MeshRenderer lr = lg.AddComponent<MeshRenderer>();
                lr.sharedMaterial = lodMat;
                lr.shadowCastingMode = ShadowCastingMode.On;
                lr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                // uzak modelde tekerler: kendi teker transformunun cocugu -> uzaktaki trafikte de doner
                List<Renderer> lod1R = new List<Renderer> { lr };
                foreach (KeyValuePair<string, Mesh> wl in lodWheels)
                {
                    Transform wt = root.transform.Find(wl.Key);
                    if (wt == null) continue;
                    GameObject wg = new GameObject("lod1w");
                    wg.transform.SetParent(wt, false);
                    wg.AddComponent<MeshFilter>().sharedMesh = wl.Value;
                    MeshRenderer wr = wg.AddComponent<MeshRenderer>();
                    wr.sharedMaterial = lodMat;
                    wr.shadowCastingMode = ShadowCastingMode.On;
                    wr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                    lod1R.Add(wr);
                    lodTris += wl.Value.triangles.Length / 3;
                }
                LODGroup grp = root.AddComponent<LODGroup>();
                // agir modeller (polis, Civic, RAV4...) trafikte daha erken sade modele gecer; oyuncunun arabasi hep tam model (ForceLOD 0)
                int fullTris = 0;
                foreach (CarPart cpp in parts) foreach (CarSub sb in cpp.subs) fullTris += sb.I.Length / 3;
                float lod0h = fullTris > 180000 ? 0.24f : (fullTris > 100000 ? 0.2f : 0.16f);
                // uzak model (tools/bina_lod/araba.py): tekerler dahil tek parca, ~2 bin ucgen, ~45 m sonrasi
                MeshRenderer ur = Lod2(key, root.transform, mats);
                if (ur != null) grp.SetLODs(new[] { new LOD(lod0h, lod0.ToArray()), new LOD(0.09f, lod1R.ToArray()), new LOD(0.012f, new Renderer[] { ur }) });
                else grp.SetLODs(new[]
                {
                    new LOD(lod0h, lod0.ToArray()),
                    new LOD(0.012f, lod1R.ToArray())
                });
                grp.RecalculateBounds();
            }
        }
        Log(key + ": cizim " + drawBefore + " -> " + drawAfter + ", LOD1 ucgen " + lodTris + ", boya " + (paintIdx >= 0 ? mats[paintIdx].name : "-") + ", jant " + string.Join(",", rimL.ToArray()) + ", cam " + glassL.Count + ", far " + headL.Count);
        Kirvana.CarMeta meta = root.AddComponent<Kirvana.CarMeta>();
        meta.paint = paintIdx >= 0 ? mats[paintIdx].name : "";
        meta.paintTexKeep = paintIdx >= 0 && mats[paintIdx].mainTexture != null && !string.IsNullOrEmpty(texName[paintIdx]) && Lum(AvgTex(texName[paintIdx])) > 0.5f;
        if (meta.paintTexKeep && key.StartsWith("k_")) meta.paintGray = GrayPaintTex(key, texName[paintIdx]);
        meta.rims = rimL.ToArray();
        meta.glass = glassL.ToArray();
        meta.heads = headL.ToArray();
        meta.paintIndex = paintIdx;
        meta.lodSide = lastLodSide;
        meta.lodPal = lastLodPal ?? new Color[0];
        lastLodPal = null;
        string pp = ResCars + "/" + key + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, pp);
        UnityEngine.Object.DestroyImmediate(root);
    }

    static Material lodMat;
    static Color[] lastLodPal;
    static int lastLodSide = 1;
    static float Lum(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }
    // Unity 2019 palet dokularini dogrusal okuyordu (renkler bu goruntuye gore ayarli); Unity 6'da ayni gorunum icin dogrusal
#if UNITY_2022_1_OR_NEWER
    const bool PalLinear = true;
#else
    const bool PalLinear = false;
#endif

    /// <summary>
    /// Palet dokusu dogrusal okundugu icin koyu renkler grilesiyordu (siyah plastik / ic mekan soluk gri). Ic mekan renkleri ve
    /// koyu tonlar gercek degerine cevrilir; orta ve acik renkler eski gorunumunde kalir.
    /// </summary>
    static Color PalRenk(Color c, string ad)
    {
        if (!PalLinear) return c;
        Color d = c.linear; d.a = c.a;
        if (ad.Contains("_ic_")) return d;
        return Color.Lerp(d, c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.55f, Lum(c))));
    }

    /// <summary>Renk + (metal, puruzsuzluk) paleti dokulu tek malzeme.</summary>
    static Material PaletteMat(string name, List<int> ids, Material[] mats, bool transparent, int mode)
    {
        int side = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(ids.Count)));
        Texture2D alb = new Texture2D(side, side, TextureFormat.RGBA32, false, PalLinear);
        Texture2D mg = new Texture2D(side, side, TextureFormat.RGBA32, false, true);
        alb.filterMode = FilterMode.Point; mg.filterMode = FilterMode.Point;
        alb.wrapMode = TextureWrapMode.Clamp; mg.wrapMode = TextureWrapMode.Clamp;
        Color[] pa = new Color[side * side], pm = new Color[side * side];
        for (int k = 0; k < pa.Length; k++) { pa[k] = Color.gray; pm[k] = new Color(0, 0, 0, 0.5f); }
        for (int k = 0; k < ids.Count; k++)
        {
            Material m = mats[ids[k]];
            Color c = m.color;
            if (!transparent) c.a = 1f;
            pa[k] = transparent ? c : PalRenk(c, m.name);
            pm[k] = new Color(m.GetFloat("_Metallic"), 0f, 0f, m.GetFloat("_Glossiness"));
        }
        alb.SetPixels(pa); alb.Apply(false, false);
        mg.SetPixels(pm); mg.Apply(false, false);
        string ap = GenMat + "/" + name + "_renk.asset", gp = GenMat + "/" + name + "_metal.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(ap) != null) AssetDatabase.DeleteAsset(ap);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(gp) != null) AssetDatabase.DeleteAsset(gp);
        AssetDatabase.CreateAsset(alb, ap);
        AssetDatabase.CreateAsset(mg, gp);
        Material pmat = NewStd(name);
        SetMode(pmat, mode);
        pmat.color = Color.white;
        pmat.mainTexture = alb;
        pmat.SetTexture("_MetallicGlossMap", mg);
        pmat.EnableKeyword("_METALLICGLOSSMAP");
        pmat.SetFloat("_GlossMapScale", 1f);
        pmat.SetFloat("_Metallic", 0f);
        Save(pmat, GenMat + "/" + name + ".mat");
        return pmat;
    }

    static readonly Dictionary<string, Color> texAvg = new Dictionary<string, Color>();

    static Color AvgTex(string tex)
    {
        Color c;
        if (texAvg.TryGetValue(tex, out c)) return c;
        c = Color.gray;
        string f = CarDir + "/" + tex + ".png";
        if (!File.Exists(f)) f = CarDir + "/" + tex + ".jpg";
        if (File.Exists(f))
        {
            Texture2D t = new Texture2D(2, 2);
            if (t.LoadImage(File.ReadAllBytes(f)))
            {
                Color32[] px = t.GetPixels32();
                long r = 0, g = 0, b = 0, cnt = 0;
                for (int i = 0; i < px.Length; i += 7) { r += px[i].r; g += px[i].g; b += px[i].b; cnt++; }
                if (cnt > 0) c = new Color(r / (255f * cnt), g / (255f * cnt), b / (255f * cnt), 1f);
            }
            UnityEngine.Object.DestroyImmediate(t);
        }
        texAvg[tex] = c;
        return c;
    }

    /// <summary>Uzak gorunum: vertex kumeleme ile sadelestirilmis tek parca, tek malzemeli arac.</summary>
    static List<KeyValuePair<string, Mesh>> lodWheels = new List<KeyValuePair<string, Mesh>>();

    /// <summary>KLD2 teker parcasi: govde LOD'u ile ayni palet UV'si, tekerin kendi (donen) transformuna baglanir.</summary>
    static Mesh WheelLod(string key, string name, int n, List<Vector3> P, List<Vector3> N, List<int> M, List<int> T)
    {
        int side = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(n)));
        Vector2[] uv = new Vector2[P.Count];
        for (int i = 0; i < P.Count; i++) { int mi = Mathf.Clamp(M[i], 0, n - 1); uv[i] = new Vector2((mi % side + 0.5f) / side, (mi / side + 0.5f) / side); }
        Mesh m = new Mesh();
        m.name = key + "_lod1_" + name;
        m.SetVertices(P);
        m.SetNormals(N);
        m.uv = uv;
        m.SetTriangles(T, 0, false);
        m.RecalculateBounds();
        string mp = GenMesh + "/" + m.name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(m, mp);
        return m;
    }

    static Mesh BuildLod1(string key, List<CarPart> parts, Material[] mats, string[] texName, out int triCount)
    {
        triCount = 0;
        lodWheels.Clear();
        int n = mats.Length;
        // her malzeme icin LOD rengi
        if (lodMat == null)
        {
            lodMat = NewStd("arac_lod");
            SetMode(lodMat, 0);
            lodMat.color = Color.white;
            lodMat.EnableKeyword("_METALLICGLOSSMAP");
            lodMat.SetFloat("_GlossMapScale", 1f);
        }
        string lodFile = CarDir + "/" + key + ".lod.bytes";
        List<Vector3> P = new List<Vector3>(), Nn = new List<Vector3>();
        List<int> cntL = new List<int>(), matL = new List<int>();
        List<int> T = new List<int>();
        bool fromFile = false;
        if (File.Exists(lodFile))
        {
            // tools/make_lods.py: malzeme grubu basina quadric sadelestirme (kenarlar ve camlar korunur)
            using (BinaryReader lr = new BinaryReader(new MemoryStream(File.ReadAllBytes(lodFile))))
            {
                string magic = new string(lr.ReadChars(4));
                if (magic == "KLD2")
                {
                    int np = lr.ReadInt32();
                    for (int pi = 0; pi < np; pi++)
                    {
                        string pname = new string(lr.ReadChars(lr.ReadInt32()));
                        lr.ReadSingle(); lr.ReadSingle(); lr.ReadSingle();   // pivot (prefab'daki parca transformunda zaten var)
                        int nv = lr.ReadInt32();
                        List<Vector3> pp = new List<Vector3>(nv), pn = new List<Vector3>(nv);
                        List<int> pm = new List<int>(nv), pt = new List<int>();
                        for (int k = 0; k < nv; k++) pp.Add(new Vector3(lr.ReadSingle(), lr.ReadSingle(), lr.ReadSingle()));
                        for (int k = 0; k < nv; k++) pn.Add(new Vector3(lr.ReadSingle(), lr.ReadSingle(), lr.ReadSingle()));
                        for (int k = 0; k < nv; k++) pm.Add(Mathf.Clamp(lr.ReadInt32(), 0, n - 1));
                        int ni = lr.ReadInt32();
                        for (int k = 0; k < ni; k++) pt.Add(lr.ReadInt32());
                        if (pname == "body")
                        {
                            // uzak model (LOD1): logo ucgenlerini at
                            List<int> pt2 = new List<int>(pt.Count);
                            for (int k = 0; k + 2 < pt.Count; k += 3)
                                if (!IsLogoMat(mats[pm[pt[k]]]) && !IsLogoMat(mats[pm[pt[k + 1]]]) && !IsLogoMat(mats[pm[pt[k + 2]]])) { pt2.Add(pt[k]); pt2.Add(pt[k + 1]); pt2.Add(pt[k + 2]); }
                            P.AddRange(pp); Nn.AddRange(pn); matL.AddRange(pm); T.AddRange(pt2);
                            pt = pt2;
                            for (int k = 0; k < nv; k++) cntL.Add(1);
                        }
                        else if (pt.Count > 0) lodWheels.Add(new KeyValuePair<string, Mesh>(pname, WheelLod(key, pname, n, pp, pn, pm, pt)));
                    }
                    fromFile = true;
                }
                else if (magic == "KLD1")
                {
                    int nv = lr.ReadInt32();
                    for (int k = 0; k < nv; k++) P.Add(new Vector3(lr.ReadSingle(), lr.ReadSingle(), lr.ReadSingle()));
                    for (int k = 0; k < nv; k++) { Nn.Add(new Vector3(lr.ReadSingle(), lr.ReadSingle(), lr.ReadSingle())); cntL.Add(1); }
                    for (int k = 0; k < nv; k++) matL.Add(Mathf.Clamp(lr.ReadInt32(), 0, n - 1));
                    int ni = lr.ReadInt32();
                    for (int k = 0; k < ni; k++) T.Add(lr.ReadInt32());
                    fromFile = true;
                }
            }
        }
        if (!fromFile) BuildClusters(parts, P, Nn, cntL, matL, T);
        if (T.Count == 0) return null;
        return FinishLod1(key, mats, texName, P, Nn, cntL, matL, T, fromFile, out triCount);
    }

    static MeshRenderer Lod2(string key, Transform root, Material[] mats)
    {
        string f = CarDir + "/" + key + ".lod2";
        if (!File.Exists(f)) return null;
        List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); List<Vector2> U = new List<Vector2>(); List<int> M = new List<int>(), T = new List<int>();
        int n = mats.Length, side = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(n)));
        using (BinaryReader r = new BinaryReader(new MemoryStream(File.ReadAllBytes(f))))
        {
            int nv = r.ReadInt32();
            for (int k = 0; k < nv; k++) P.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
            for (int k = 0; k < nv; k++) N.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
            for (int k = 0; k < nv; k++) { int mi = Mathf.Clamp(r.ReadInt32(), 0, n - 1); M.Add(mi); U.Add(new Vector2((mi % side + 0.5f) / side, (mi / side + 0.5f) / side)); }
            int ni = r.ReadInt32();
            for (int k = 0; k + 2 < ni; k += 3)
            {
                int a = r.ReadInt32(), b = r.ReadInt32(), c = r.ReadInt32();
                if (!IsLogoMat(mats[M[a]])) { T.Add(a); T.Add(b); T.Add(c); }
            }
        }
        Mesh m = new Mesh(); m.name = key + "_lod2";
        m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0, false); m.RecalculateBounds(); MeshUtility.Optimize(m);
        string mp = GenMesh + "/" + m.name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(m, mp);
        GameObject g = new GameObject("lod2"); g.transform.SetParent(root, false);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterial = lodMat; mr.shadowCastingMode = ShadowCastingMode.On; mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        return mr;
    }

    static void BuildClusters(List<CarPart> parts, List<Vector3> P, List<Vector3> Nn, List<int> cntL, List<int> matL, List<int> T)
    {
        Bounds bb = new Bounds();
        bool first = true;
        foreach (CarPart cp in parts)
            foreach (CarSub sb in cp.subs)
                foreach (Vector3 v in sb.V)
                {
                    Vector3 w = v + cp.pivot;
                    if (first) { bb = new Bounds(w, Vector3.zero); first = false; } else bb.Encapsulate(w);
                }
        float cell = Mathf.Max(bb.size.x, bb.size.z) / 34f;
        Dictionary<long, int> map = new Dictionary<long, int>();
        HashSet<long> triSeen = new HashSet<long>();
        foreach (CarPart cp in parts)
            foreach (CarSub sb in cp.subs)
            {
                int[] idmap = new int[sb.V.Length];
                for (int k = 0; k < sb.V.Length; k++)
                {
                    Vector3 w = sb.V[k] + cp.pivot;
                    long qx = Mathf.FloorToInt((w.x - bb.min.x) / cell), qy = Mathf.FloorToInt((w.y - bb.min.y) / cell), qz = Mathf.FloorToInt((w.z - bb.min.z) / cell);
                    long kk = ((qx * 256 + qy) * 256 + qz) * 512 + sb.mi;
                    int id;
                    if (!map.TryGetValue(kk, out id))
                    {
                        id = P.Count;
                        map[kk] = id;
                        P.Add(Vector3.zero); Nn.Add(Vector3.zero); cntL.Add(0); matL.Add(sb.mi);
                    }
                    P[id] += w; Nn[id] += sb.N[k]; cntL[id]++;
                    idmap[k] = id;
                }
                for (int k = 0; k + 2 < sb.I.Length; k += 3)
                {
                    int a = idmap[sb.I[k]], b = idmap[sb.I[k + 1]], c = idmap[sb.I[k + 2]];
                    if (a == b || b == c || a == c) continue;
                    int lo = Mathf.Min(a, Mathf.Min(b, c)), hi = Mathf.Max(a, Mathf.Max(b, c)), mid = a + b + c - lo - hi;
                    long tk = ((long)lo * 200003L + mid) * 200003L + hi;
                    if (!triSeen.Add(tk)) continue;
                    T.Add(a); T.Add(b); T.Add(c);
                }
            }
    }

    static Mesh FinishLod1(string key, Material[] mats, string[] texName, List<Vector3> P, List<Vector3> Nn, List<int> cntL, List<int> matL, List<int> T, bool fromFile, out int triCount)
    {
        int n = mats.Length;
        // palet: malzeme basina bir renk (dokuluysa ortalama renk)
        int side = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(n)));
        Texture2D alb = new Texture2D(side, side, TextureFormat.RGBA32, false, PalLinear);
        Texture2D mg = new Texture2D(side, side, TextureFormat.RGBA32, false, true);
        alb.filterMode = FilterMode.Point; mg.filterMode = FilterMode.Point;
        alb.wrapMode = TextureWrapMode.Clamp; mg.wrapMode = TextureWrapMode.Clamp;
        Color[] pa = new Color[side * side], pm = new Color[side * side];
        for (int i = 0; i < n; i++)
        {
            Material m = mats[i];
            Color c = m.color;
            if (!string.IsNullOrEmpty(texName[i]) && m.mainTexture != null) { Color t = AvgTex(texName[i]); c = new Color(c.r * t.r, c.g * t.g, c.b * t.b, 1f); }
            if (m.IsKeywordEnabled("_EMISSION")) c = Color.Lerp(c, m.GetColor("_EmissionColor"), 0.6f);
            if (c.a < 0.95f) c = new Color(c.r * 0.35f, c.g * 0.38f, c.b * 0.42f, 1f);
            c.a = 1f;
            pa[i] = PalRenk(c, m.name);
            pm[i] = new Color(m.GetFloat("_Metallic"), 0f, 0f, m.GetFloat("_Glossiness"));
        }
        alb.SetPixels(pa); alb.Apply(false, false);
        mg.SetPixels(pm); mg.Apply(false, false);
        lastLodPal = (Color[])pa.Clone();
        lastLodSide = side;
        // arac basina palet dokusu: ortak malzeme yerine MaterialPropertyBlock kullanmamak icin her araca kendi LOD malzemesi
        string ap = GenMat + "/" + key + "_lod_renk.asset", gp = GenMat + "/" + key + "_lod_metal.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(ap) != null) AssetDatabase.DeleteAsset(ap);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(gp) != null) AssetDatabase.DeleteAsset(gp);
        AssetDatabase.CreateAsset(alb, ap);
        AssetDatabase.CreateAsset(mg, gp);
        Material lm = new Material(lodMat);
        lm.name = key + "_lod";
        lm.mainTexture = alb;
        lm.SetTexture("_MetallicGlossMap", mg);
        Save(lm, GenMat + "/" + lm.name + ".mat");
        lodMat = lm;   // cagiran bu araca bunu atar (bir sonraki arac yeni kopya olusturur)
        Vector3[] outP = new Vector3[P.Count];
        Vector3[] outN = new Vector3[P.Count];
        Vector2[] outU = new Vector2[P.Count];
        for (int i = 0; i < P.Count; i++)
        {
            outP[i] = P[i] / Mathf.Max(1, cntL[i]);
            // bozuk (sifir/NaN) normal shader'da NaN/sonsuz parlaklik uretir -> bloom ekrani beyaza boyar
            Vector3 nn = Nn[i];
            bool bad = float.IsNaN(nn.x) || float.IsNaN(nn.y) || float.IsNaN(nn.z) || nn.sqrMagnitude < 1e-8f;
            outN[i] = bad ? Vector3.up : nn.normalized;
            Vector3 pp = outP[i];
            if (float.IsNaN(pp.x) || float.IsNaN(pp.y) || float.IsNaN(pp.z)) outP[i] = Vector3.zero;
            int mi = matL[i];
            outU[i] = new Vector2((mi % side + 0.5f) / side, (mi / side + 0.5f) / side);
        }
        Mesh mesh = new Mesh();
        mesh.name = key + "_lod1";
        mesh.indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.vertices = outP;
        mesh.normals = outN;
        mesh.uv = outU;
        mesh.SetTriangles(T, 0, false);
        // dosyadan gelen normaller make_lods.py'de iki yuzlu parcalar ayrilarak hesaplandi (RecalculateNormals
        // ust uste binen on/arka yuzleri sifirlayip beyaz leke yapiyordu)
        mesh.RecalculateBounds();
        MeshUtility.Optimize(mesh);
        triCount = T.Count / 3;
        MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);
        string mp = GenMesh + "/" + key + "_lod1.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(mesh, mp);
        return mesh;
    }

    /// <summary>
    /// Arac malzemeleri: en genis opak yuzey = boya (cila gibi parlak), cam/krom parlak, lastik mat.
    /// GTA/Sketchfab modellerinde puruzluluk dokulari kayboldugu icin hepsi 0.4 duz gorunuyordu.
    /// </summary>
    // Bavaro M-Spor: dis kaplama (malzeme 2) kaynakta ayna gibi (metal .9, parlaklik .93) ve karbon izgara dokusu
    // govdeye kaplanmis -> gokyuzunu yansitip lekeli/mavi boyali gorunuyordu. Gercek boya + mat ic mekan veriyoruz.
    /// <summary>
    /// Sivil surumler: kaynak modelde polis/taksi giydirmesi dokuda. Govde dokusunu kaldirip duz metalik boya verir.
    /// </summary>
    static void FixCivil(string key, Material[] mats)
    {
        Color col;
        if (key == "g_interceptor_sivil") col = new Color(0.08f, 0.1f, 0.14f);        // koyu lacivert
        else if (key == "g_stanier_sivil") col = new Color(0.12f, 0.24f, 0.18f);      // koyu yesil
        else return;
        foreach (Material m in mats)
        {
            if (m == null) continue;
            string n = m.name.ToLowerInvariant();
            if (!(n.EndsWith("_body") || n.Contains("bodymat"))) continue;
            m.mainTexture = null;
            m.color = col;
            m.SetFloat("_Metallic", 0.45f);
            m.SetFloat("_Glossiness", 0.8f);
            EditorUtility.SetDirty(m);
        }
    }

    static void FixBavaro(string key, Material[] mats)
    {
        // yeni Bavaro (Sketchfab "BMW M3 (G80)"): 0 = bodyColor boya, 3 = LOGO_BLACK (logolar siyah)
        if (key != "bavaro_m" || mats.Length < 1) return;
        Material body = mats[0];
        body.mainTexture = null;
        body.color = new Color(0.04f, 0.16f, 0.62f, 1f);
        body.SetFloat("_Metallic", 0.35f);
        body.SetFloat("_Glossiness", 0.86f);
        EditorUtility.SetDirty(body);
        // tavan/ayna kapaklari (blackBodyColor): parlak karbon siyahi
        if (mats.Length > 1 && mats[1] != null)
        {
            mats[1].mainTexture = null;
            mats[1].color = new Color(0.018f, 0.018f, 0.02f, 1f);
            mats[1].SetFloat("_Metallic", 0.2f);
            mats[1].SetFloat("_Glossiness", 0.82f);
            EditorUtility.SetDirty(mats[1]);
        }
    }

    static readonly string[] PaintGood = { "paint", "body", "carros", "kaross", "color", "colour", "clr", "metallic", "lack", "coat", "exterior" };
    static readonly string[] PaintBad = { "black", "trim", "under", "chassis", "chrom", "rubber", "tire", "tyre", "pneu", "plast", "interior", "seat", "cuir", "leather", "grill", "mirror", "miror", "logo", "glass", "light", "lamp", "ligt", "rim", "wheel", "jant", "disk", "disc", "brake", "frein", "metal", "engine", "exhaust", "int_", "dash", "badge", "plate", "window", "floor", "bottom", "ucb" };
    static readonly string[] GoodVeto = { "black", "trim", "under", "bottom", "ucb", "interior" };
    static readonly string[] TireN = { "tire", "tyre", "pneu", "rubber", "reifen", "lastik" };
    static readonly string[] RimN = { "rim", "jant", "jante", "wheel", "disk", "disc", "felge", "alloy" };

    static bool Has(string s, string[] keys) { foreach (string k in keys) if (s.Contains(k)) return true; return false; }

    /// <summary>Boya malzemesi: genis, gorunur (alt govde degil), adinda body/paint gecen; tekerde/lastikte/ic mekanda olmayan.</summary>
    static int PickPaint(Material[] mats, int[] alphaMode, float[] area, float[] wheelA, Vector3[] cen, float[] lum, float ymin, float H)
    {
        int best = -1; float bs = 0f;
        for (int i = 0; i < mats.Length; i++)
        {
            if (alphaMode[i] != 0 || area[i] <= 0f || wheelA[i] > area[i] * 0.15f) continue;
            string l = mats[i].name.ToLowerInvariant();
            if (l.Contains("_ic_") || l.EndsWith("_opak")) continue;      // ic mekan malzemesi boya olamaz
            float s = area[i];
            bool good = Has(l, PaintGood);
            if (good && !Has(l, GoodVeto)) s *= 3f;
            else if (Has(l, PaintBad)) s *= 0.15f;
            if (lum[i] < 0.06f && !good) s *= 0.3f;
            if (cen[i].y / area[i] < ymin + H * 0.3f) s *= 0.3f;
            if (s > bs) { bs = s; best = i; }
        }
        return best;
    }

    /// <summary>Jant: tekerdeki belirgin malzemelerden lastik olmayan en genisi (adinda rim/wheel gecen oncelikli).</summary>
    static int PickRim(Material[] mats, int[] alphaMode, float[] wheelA, float[] lum)
    {
        float wt = 0f;
        for (int i = 0; i < mats.Length; i++) wt += wheelA[i];
        if (wt <= 0f) return -1;
        List<int> sig = new List<int>();
        for (int i = 0; i < mats.Length; i++) if (wheelA[i] > wt * 0.08f && alphaMode[i] != 2) sig.Add(i);
        int tire = -1; float ta = 0f, tl = 9f;
        foreach (int i in sig) if (Has(mats[i].name.ToLowerInvariant(), TireN) && wheelA[i] > ta) { ta = wheelA[i]; tire = i; }
        if (tire < 0) foreach (int i in sig) if (!Has(mats[i].name.ToLowerInvariant(), RimN) && lum[i] < tl) { tl = lum[i]; tire = i; }
        int rim = -1; float rs = 0f;
        foreach (int i in sig)
        {
            string l = mats[i].name.ToLowerInvariant();
            if (i == tire || Has(l, TireN) || l.Contains("logo") || l.Contains("bottom") || l.Contains("ucb")) continue;
            float s = wheelA[i] * (Has(l, RimN) ? 4f : 1f);
            if (s > rs) { rs = s; rim = i; }
        }
        return rim;
    }

    static Dictionary<string, int> paintOv;
    static int PaintOverride(string key)
    {
        if (paintOv == null)
        {
            paintOv = new Dictionary<string, int>();
            string f = CarDir + "/boya_secim.txt";
            if (File.Exists(f))
                foreach (string line in File.ReadAllLines(f))
                {
                    string[] a = line.Trim().Split(' ');
                    int v;
                    if (a.Length == 2 && int.TryParse(a[1], out v)) paintOv[a[0]] = v;
                }
        }
        int r;
        return paintOv.TryGetValue(key, out r) ? r : -1;
    }

    /// <summary>Boyanirken renk carpilsin diye boya dokusunun gri (parlaklik) kopyasi: renkli dokuda boya rengi bozulmasin.</summary>
    static Texture2D GrayPaintTex(string key, string tex)
    {
        string f = CarDir + "/" + tex + ".png";
        if (!File.Exists(f)) f = CarDir + "/" + tex + ".jpg";
        if (!File.Exists(f)) return null;
        Texture2D src = new Texture2D(2, 2);
        if (!src.LoadImage(File.ReadAllBytes(f))) return null;
        int w = src.width, h = src.height, st = 1;
        while (w / st > 512 || h / st > 512) st *= 2;
        int W2 = Mathf.Max(1, w / st), H2 = Mathf.Max(1, h / st);
        Color32[] px = src.GetPixels32();
        float[] L = new float[W2 * H2];
        double sum = 0;
        for (int y = 0; y < H2; y++)
            for (int x = 0; x < W2; x++)
            {
                Color32 c = px[(y * st) * w + x * st];
                float l = (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
                L[y * W2 + x] = l; sum += l;
            }
        float k = 0.92f / Mathf.Max(0.05f, (float)(sum / L.Length));
        Color32[] o = new Color32[L.Length];
        for (int i = 0; i < L.Length; i++) { byte v = (byte)Mathf.Clamp(L[i] * k * 255f, 0f, 255f); o[i] = new Color32(v, v, v, 255); }
        Texture2D t = new Texture2D(W2, H2, TextureFormat.RGBA32, true);
        t.SetPixels32(o); t.Apply(true);
        EditorUtility.CompressTexture(t, TextureFormat.ETC2_RGB, 50);
        string ap = GenMat + "/" + key + "_boya_gri.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(ap) != null) AssetDatabase.DeleteAsset(ap);
        AssetDatabase.CreateAsset(t, ap);
        UnityEngine.Object.DestroyImmediate(src);
        return t;
    }

    static int TuneCarMats(Material[] mats, float[] area, int given)
    {
        int paint = -1;
        float best = 0f;
        for (int i = 0; i < mats.Length; i++)
        {
            Material m = mats[i];
            if (m == null) continue;
            string n = m.name.ToLowerInvariant();
            bool glass = n.Contains("glass") || n.Contains("window") || n.Contains("lens") || n.Contains("optic");
            if (glass || n.Contains("logo") || n.Contains("tire") || n.Contains("tyre") || n.Contains("wheel") || n.Contains("light")) continue;
            if (m.color.a < 0.95f) continue;
            float a = area[i];
            if (n.Contains("paint") || n.Contains("body") || n.Contains("clr")) a *= 3f;
            if (a > best) { best = a; paint = i; }
        }
        if (given >= 0) paint = given;
        for (int i = 0; i < mats.Length; i++)
        {
            Material m = mats[i];
            if (m == null) continue;
            string n = m.name.ToLowerInvariant();
            float met = m.GetFloat("_Metallic"), sm = m.GetFloat("_Glossiness");
            Color c = m.color;
            float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            bool glass = n.Contains("glass") || n.Contains("window") || n.Contains("lens") || n.Contains("optic");
            if (met > 0.7f && sm < 0.1f) { met = 0.3f; sm = 0.6f; }
            if (glass) { sm = 0.96f; }
            else if (n.Contains("chrome") || n.Contains("rim") || n.Contains("alumin") || n.Contains("exhaust")) { met = Mathf.Max(met, 0.85f); sm = Mathf.Max(sm, 0.8f); }
            else if (n.Contains("paint") && m.mainTexture == null) { sm = 0.42f; met = 0.08f; }      // arkadas paketi (k_): duz boya, aynasiz
            else if (i == paint) { sm = Mathf.Max(sm, m.mainTexture != null ? 0.78f : 0.88f); met = Mathf.Clamp(met, 0.15f, 0.4f); }
            else if (n.Contains("tire") || n.Contains("tyre") || n.Contains("rubber")) { sm = 0.25f; met = 0f; }
            else if (lum < 0.04f) { sm = Mathf.Min(Mathf.Max(sm, 0.3f), 0.45f); }
            else if (Mathf.Abs(sm - 0.4f) < 0.02f) { sm = 0.62f; }
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Glossiness", sm);
            EditorUtility.SetDirty(m);
        }
        return paint;
    }

    // ---------------------------------------------------------------- goruntu efektleri
    static PostProcessProfile MakeProfile()
    {
        string p = "Assets/Generated/Efekt.asset";
        if (AssetDatabase.LoadAssetAtPath<PostProcessProfile>(p) != null) AssetDatabase.DeleteAsset(p);
        PostProcessProfile prof = ScriptableObject.CreateInstance<PostProcessProfile>();
        AssetDatabase.CreateAsset(prof, p);
        Bloom b = prof.AddSettings<Bloom>();
        b.enabled.Override(true);
        b.intensity.Override(1.35f);
        b.threshold.Override(1.0f);
        b.softKnee.Override(0.55f);
        b.diffusion.Override(7.5f);
        b.fastMode.Override(true);
        // asiri parlak tek piksel (bozuk normal, gunes yansimasi) tum ekrani beyaz lekeyle kaplamasin
        b.clamp.Override(4f);   // gama biriminde: dogrusal ~21
        ColorGrading cg = prof.AddSettings<ColorGrading>();
        cg.enabled.Override(true);
        cg.gradingMode.Override(GradingMode.HighDefinitionRange);
        cg.tonemapper.Override(Tonemapper.ACES);
        cg.postExposure.Override(0.55f);
        cg.temperature.Override(5f);
        cg.saturation.Override(14f);
        cg.contrast.Override(12f);
        Vignette v = prof.AddSettings<Vignette>();
        v.enabled.Override(true);
        v.intensity.Override(0.28f);
        v.smoothness.Override(0.45f);
        AmbientOcclusion ao = prof.AddSettings<AmbientOcclusion>();
        ao.enabled.Override(true);
        ao.mode.Override(AmbientOcclusionMode.ScalableAmbientObscurance);
        ao.intensity.Override(0.65f);
        ao.radius.Override(0.7f);
        ao.quality.Override(AmbientOcclusionQuality.Low);
        foreach (PostProcessEffectSettings e in prof.settings)
        {
            e.name = e.GetType().Name;
            e.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(e, prof);
        }
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<PostProcessProfile>(p);
    }

    static void GraphicsTiers()
    {
        foreach (BuildTargetGroup g in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
            foreach (GraphicsTier t in new[] { GraphicsTier.Tier1, GraphicsTier.Tier2, GraphicsTier.Tier3 })
            {
                TierSettings ts = EditorGraphicsSettings.GetTierSettings(g, t);
                ts.hdr = true;
                ts.hdrMode = CameraHDRMode.R11G11B10;
                ts.standardShaderQuality = ShaderQuality.Medium;
                ts.reflectionProbeBoxProjection = false;   // tek yansima haritasi var: harmanlama ikinci bir kup okuyup ayni sonucu veriyordu
                ts.reflectionProbeBlending = false;
                ts.cascadedShadowMaps = false;   // ekran-uzayi golge derinlik gecisi yapar (sahneyi iki kez cizer): kapali, golge dogrudan okunur
                ts.renderingPath = RenderingPath.Forward;
                EditorGraphicsSettings.SetTierSettings(g, t, ts);
            }
    }

    // ---------------------------------------------------------------- sehir modelleri (Kenney / KayKit, CC0)
    static void Props()
    {
        Dictionary<string, Material> cache = new Dictionary<string, Material>();
        string[] files = Directory.GetFiles(PropDir, "*.bytes");
        Array.Sort(files);
        int n = 0;
        foreach (string f in files)
        {
            try { ImportProp(f.Replace('\\', '/'), cache); n++; }
            catch (Exception e) { Debug.LogError("[KIRVANA] Model aktarilamadi " + f + ": " + e); }
        }
        int nv = 0;
        foreach (string png in Directory.GetFiles(PropDir, "var_*.png"))
        {
            string nm = Path.GetFileNameWithoutExtension(png);
            string[] sp = nm.Split('_');
            if (sp.Length < 3) continue;
            Material bm;
            if (!cache.TryGetValue(sp[1], out bm)) continue;
            Material v = new Material(bm);
            v.name = "pm_" + sp[1] + "_v" + sp[2];
            v.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(png.Replace('\\', '/'));
            Save(v, ResPropMat + "/" + v.name + ".mat");
            nv++;
        }
        Log(n + " sehir modeli, " + cache.Count + " ortak malzeme, " + nv + " renk cesidi");
    }

    static string Md5(string path)
    {
        using (System.Security.Cryptography.MD5 md = System.Security.Cryptography.MD5.Create())
        {
            byte[] h = md.ComputeHash(File.ReadAllBytes(path));
            return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant().Substring(0, 8);
        }
    }

    static bool Bina(string k)
    {
        foreach (string p in new[] { "r_bs_", "r_bt_", "r_bh_", "r_bi_", "kay_", "kc_", "ks_", "ksub_", "kind_" }) if (k.StartsWith(p)) return true;
        return false;
    }
    static bool Yaprakli(string k) { return k.StartsWith("r_tree") || k.StartsWith("r_bush"); }

    /// <summary>Yaprak kartlarinin normallerini agac tacinin merkezinden disari cevirir: agac kart kart degil, hacimli gorunur.</summary>
    static void YumusakYaprak(List<Vector3> V, List<Vector3> N, Dictionary<Material, List<int>> tris)
    {
        foreach (KeyValuePair<Material, List<int>> kv in tris)
        {
            if (!kv.Key.IsKeywordEnabled("_YAPRAK") || kv.Value.Count == 0) continue;
            Bounds b = new Bounds(V[kv.Value[0]], Vector3.zero);
            foreach (int i in kv.Value) b.Encapsulate(V[i]);
            Vector3 c = b.center - Vector3.up * b.extents.y * 0.35f;
            foreach (int i in kv.Value)
            {
                Vector3 d = V[i] - c;
                N[i] = d.sqrMagnitude > 1e-5f ? d.normalized : Vector3.up;
            }
        }
    }

    static void PropParca(BinaryReader br, Material[] mats, Vector3 pivot, List<Vector3> V, List<Vector3> N, List<Vector2> U, Dictionary<Material, List<int>> tris)
    {
        int mi = br.ReadInt32();
        int nv = br.ReadInt32();
        int b = V.Count;
        for (int k = 0; k < nv; k++) V.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()) + pivot);
        for (int k = 0; k < nv; k++) N.Add(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
        for (int k = 0; k < nv; k++) U.Add(new Vector2(br.ReadSingle(), br.ReadSingle()));
        int ni = br.ReadInt32();
        Material m = mi >= 0 && mi < mats.Length ? mats[mi] : mats[0];
        List<int> l;
        if (!tris.TryGetValue(m, out l)) { l = new List<int>(); tris[m] = l; }
        for (int k = 0; k < ni; k++) l.Add(br.ReadInt32() + b);
    }

    static Mesh PropMesh(string key, string ek, List<Vector3> V, List<Vector3> N, List<Vector2> U, Dictionary<Material, List<int>> tris, out Material[] mm)
    {
        Mesh mesh = new Mesh();
        mesh.name = "prop_" + key + ek;
        mesh.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        if (Yaprakli(key)) YumusakYaprak(V, N, tris);
        mesh.SetVertices(V);
        mesh.SetNormals(N);
        mesh.SetUVs(0, U);
        List<Material> ml = new List<Material>(tris.Keys);
        mesh.subMeshCount = ml.Count;
        for (int s = 0; s < ml.Count; s++) mesh.SetTriangles(tris[ml[s]], s, false);
        mesh.RecalculateBounds();
        MeshUtility.Optimize(mesh);
        string mp = GenMesh + "/prop_" + key + ek + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(mesh, mp);
        mm = ml.ToArray();
        return mesh;
    }

    static void ImportProp(string path, Dictionary<string, Material> cache)
    {
        string key = Path.GetFileNameWithoutExtension(path);
        using (BinaryReader br = new BinaryReader(new MemoryStream(File.ReadAllBytes(path))))
        {
            string magic = new string(br.ReadChars(4));
            if (magic != "KCR2") throw new Exception("bicim hatali: " + magic);
            int nm = br.ReadInt32();
            Material[] mats = new Material[nm];
            for (int i = 0; i < nm; i++)
            {
                string name = ReadStr(br);
                Color col = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                float metal = br.ReadSingle(), smooth = br.ReadSingle();   // carconv: (metal, 1 - puruzluluk)
                br.ReadSingle(); br.ReadSingle(); br.ReadSingle();
                int alphaMode = br.ReadInt32();
                string tex = ReadStr(br);
                string tp = PropDir + "/" + tex + ".png";
                if (!File.Exists(tp)) tp = PropDir + "/" + tex + ".jpg";
                bool real = key.StartsWith("r_");   // gercekci (Sketchfab) sehir modelleri
                bool hasTex = !string.IsNullOrEmpty(tex) && File.Exists(tp);
                // yaprak/cit gibi saydam dokular: kesik (cutout); dokusuz saydam (cam): yari saydam
                int mode = 0;
                if (real && alphaMode != 0) mode = hasTex ? 1 : 2;
                string ck = hasTex ? Md5(tp) : "c" + ColorUtility.ToHtmlStringRGBA(col);
                if (real) ck = "r" + ck + "_" + mode + "_" + ColorUtility.ToHtmlStringRGB(col);
                Material m;
                if (!cache.TryGetValue(ck, out m))
                {
                    m = NewStd("pm_" + ck);
                    SetMode(m, mode);
                    if (real)
                    {
                        Color g = col.gamma;
                        g.a = mode == 2 ? Mathf.Clamp(col.a, 0.25f, 0.85f) : 1f;
                        m.color = g;
                        m.SetFloat("_Metallic", Mathf.Clamp(metal, 0f, 0.5f));
                        m.SetFloat("_Glossiness", mode == 2 ? 0.85f : Mathf.Clamp(smooth, 0.08f, 0.6f));
                    }
                    else
                    {
                        Color g = !hasTex ? col.gamma : Color.white;
                        g.a = 1f;
                        m.color = g;
                        m.SetFloat("_Metallic", 0f);
                        m.SetFloat("_Glossiness", 0.24f);
                    }
                    if (hasTex) m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                    foreach (string kk in new[] { "r_lamp", "r_bench", "r_trash", "r_hydrant", "r_dumpster", "r_box" }) if (key.StartsWith(kk)) m.enableInstancing = true;   // yuzlerce ayni esya tek cizimde
                    if (Yaprakli(key)) m.enableInstancing = true;
                    if (Bina(key) && mode == 0) m.EnableKeyword("_PENCERE");
                    if (Yaprakli(key) && mode == 1)
                    {
                        m.EnableKeyword("_YAPRAK");
                        m.SetFloat("_Cull", 0f);              // yaprak kartlari iki yuzden gorunur (yarisi kayipti)
                        if (key == "r_tree_c") m.color = new Color(1.5f, 1.55f, 1.3f, 1f);   // cam agaci dokusu cok koyu
                        m.SetFloat("_Cutoff", 0.4f);
                        m.SetFloat("_Glossiness", 0.12f);
                    }
                    Save(m, ResPropMat + "/" + m.name + ".mat");
                    cache[ck] = m;
                }
                mats[i] = m;
            }
            List<Mesh> kad = new List<Mesh>(); List<Material[]> kadM = new List<Material[]>(); float[] kutu = null; List<int> kadU = new List<int>();
            string lodp = PropDir + "/" + key + ".lod";
            if (File.Exists(lodp))
            {
                // sehir dizilimi modelin boyuna bagli: olcu ilk modelden alinir, evlerin yeri hic degismez
                List<Vector3> oV = new List<Vector3>(), oN = new List<Vector3>(); List<Vector2> oU = new List<Vector2>();
                Dictionary<Material, List<int>> oT = new Dictionary<Material, List<int>>();
                for (int p = 0, np = br.ReadInt32(); p < np; p++)
                {
                    ReadStr(br);
                    Vector3 pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int s = 0, ns = br.ReadInt32(); s < ns; s++) PropParca(br, mats, pivot, oV, oN, oU, oT);
                }
                Mesh olcu = new Mesh(); olcu.indexFormat = IndexFormat.UInt32; olcu.SetVertices(oV); olcu.RecalculateBounds();
                // tools/bina_lod/uret.py: yakin / ~45 m / ~120 m modelleri + arkasini kapatan kutu
                using (BinaryReader lr = new BinaryReader(new MemoryStream(File.ReadAllBytes(lodp))))
                {
                    lr.ReadChars(4);
                    int nk = lr.ReadInt32();
                    for (int k = 0; k < nk; k++)
                    {
                        List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); List<Vector2> U = new List<Vector2>();
                        Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();
                        int ns = lr.ReadInt32();
                        for (int s = 0; s < ns; s++) PropParca(lr, mats, Vector3.zero, V, N, U, tris);
                        Material[] mm; Mesh me = PropMesh(key, k == 0 ? "" : "_l" + k, V, N, U, tris, out mm);
                        if (k == 0) me.bounds = olcu.bounds;
                        long tk = 0, once = 0;
                        for (int i = 0; i < me.subMeshCount; i++) tk += me.GetIndexCount(i);
                        if (kad.Count > 0) for (int i = 0; i < kad[kad.Count - 1].subMeshCount; i++) once += kad[kad.Count - 1].GetIndexCount(i);
                        if (kad.Count == 0 || tk < once * 0.8f) { kad.Add(me); kadM.Add(mm); kadU.Add(k); }
                    }
                    kutu = new float[5]; for (int i = 0; i < 5; i++) kutu[i] = lr.ReadSingle();
                }
            }
            else
            {
                int np = br.ReadInt32();
                List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); List<Vector2> U = new List<Vector2>();
                Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();
                for (int p = 0; p < np; p++)
                {
                    ReadStr(br);
                    Vector3 pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    int ns = br.ReadInt32();
                    for (int s = 0; s < ns; s++) PropParca(br, mats, pivot, V, N, U, tris);
                }
                Material[] mm; kad.Add(PropMesh(key, "", V, N, U, tris, out mm)); kadM.Add(mm); kadU.Add(0);
            }
            GameObject root = new GameObject(key);
            List<LOD> lods = new List<LOD>();
            Vector3 bs = kad[0].bounds.size; float boy = Mathf.Max(bs.x, Mathf.Max(bs.y, bs.z)), yr = new Vector2(bs.x, bs.z).magnitude * 0.5f;
            bool agac = Yaprakli(key);
            for (int k = 0; k < kad.Count; k++)
            {
                GameObject o = root;
                if (k > 0) { o = new GameObject("l" + k); o.transform.SetParent(root.transform, false); }
                o.AddComponent<MeshFilter>().sharedMesh = kad[k];
                MeshRenderer mr = o.AddComponent<MeshRenderer>();
                mr.sharedMaterials = kadM[k];
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                // gecis uzakligi (m) -> ekran yuksekligi orani (60 derece gorus)
                float uz = k + 1 >= kad.Count ? 0f : (kadU[k + 1] == 1 ? (agac ? 28f : 38f + yr) : (agac ? 75f : 105f + yr));
                lods.Add(new LOD(uz > 0f ? Mathf.Clamp(boy / (uz * 1.1547f), 0.002f, 0.95f - k * 0.05f) : 0.0001f, new Renderer[] { mr }));
            }
            if (kad.Count > 1)
            {
                LODGroup lg = root.AddComponent<LODGroup>();
                lg.fadeMode = LODFadeMode.None; lg.SetLODs(lods.ToArray());
                lg.localReferencePoint = kad[0].bounds.center; lg.size = boy;
            }
            if (kutu != null && kutu[4] > 0f) { Kirvana.BinaKutu bk = root.AddComponent<Kirvana.BinaKutu>(); bk.k = new Vector4(kutu[0], kutu[1], kutu[2], kutu[3]); bk.h = kutu[4]; }
            PrefabUtility.SaveAsPrefabAsset(root, ResProps + "/" + key + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    // ---------------------------------------------------------------- insanlar (Quaternius, CC0)
    static readonly string[] Clips = { "Idle", "Walk", "Run", "Punch_Right", "Gun_Shoot", "Idle_Gun", "Run_Shoot", "Death", "HitRecieve", "Wave", "Idle_Neutral", "Kick_Right" };

    static void People()
    {
        string[][] men =
        {
            new[] { "Casual_Head", "Casual_Body", "Casual_Legs", "Casual_Feet" },
            new[] { "Casual2_Head", "Casual2_Body", "Casual2_Legs", "Casual2_Feet" },
            new[] { "Beach_Head", "Beach_Body", "Beach_Legs", "Beach_Feet" },
            new[] { "Worker_Head", "Worker_Body", "Worker_Legs", "Worker_Feet" },
            new[] { "Suit_Head", "Suit_Body", "Suit_Legs", "Suit_Feet" },
            new[] { "Farmer_Head", "Farmer_Body", "Farmer_Pants", "Farmer_Feet" },
            new[] { "Punk_Head", "Punk_Body", "Punk_Legs", "Punk_Feet" },
            new[] { "Adventurer_Head", "Adventurer_Body", "Adventurer_Legs", "Adventurer_Feet" },
            new[] { "Suit_Head", "Casual_Body", "Casual2_Legs", "Casual_Feet" },
            new[] { "Punk_Head", "Casual2_Body", "Worker_Legs", "Casual2_Feet" },
            new[] { "Beach_Head", "Worker_Body", "Casual_Legs", "Suit_Feet" },
            new[] { "Casual2_Head", "Suit_Body", "Suit_Legs", "Suit_Feet" },
        };
        string[][] women =
        {
            new[] { "Casual_Head", "Casual_Body", "Casual_Legs", "Casual_Feet" },
            new[] { "Worker_Head", "Worker_Body", "Worker_Legs", "Worker_Feet" },
            new[] { "Suit_Head", "Suit_Body", "Suit_Legs", "Suit_Feet" },
            new[] { "Adventurer_Head", "Adventurer_Body", "Adventurer_Legs", "Adventurer_Feet" },
            new[] { "Punk_Head", "Punk_Body", "Punk_Legs", "Punk_Feet" },
            new[] { "Formad_Head", "Formal_Body", "Formal_Legs", "Formal_Feet" },
            new[] { "Casual_Head", "Formal_Body", "Casual_Legs", "Casual_Feet" },
            new[] { "Suit_Head", "Casual_Body", "Formal_Legs", "Formal_Feet" },
            new[] { "Punk_Head", "Worker_Body", "Casual_Legs", "Punk_Feet" },
        };
        GameObject m = ImportPeople("Assets/People/erkek.fbx");
        GameObject w = ImportPeople("Assets/People/kadin.fbx");
        palColors.Clear(); palBolge.Clear(); insanParca.Clear();
        palTex = new Texture2D(16, 16, TextureFormat.RGBA32, false, PalLinear);
        palTex.filterMode = FilterMode.Point;
        palTex.wrapMode = TextureWrapMode.Clamp;
        string ptp = GenMat + "/insan_palet.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(ptp) != null) AssetDatabase.DeleteAsset(ptp);
        AssetDatabase.CreateAsset(palTex, ptp);
        palMat = NewStd("insan_palet");
        SetMode(palMat, 0);
        palMat.color = Color.white;
        palMat.mainTexture = palTex;
        palMat.SetFloat("_Glossiness", 0.22f);
        palMat.SetFloat("_Metallic", 0f);
        Save(palMat, GenMat + "/insan_palet.mat");
        int n = 0;
        if (m != null)
        {
            for (int i = 0; i < men.Length; i++) if (MakePerson(m, men[i], "erkek_" + i, false, 1.8f)) n++;
            MakePerson(m, new[] { "Casual2_Head", "Casual_Body", "Casual_Legs", "Casual_Feet" }, "oyuncu", true, 1.8f);
            MakePerson(m, new[] { "Swat_Head", "Swat_Body", "Swat_Legs", "Swat_Feet" }, "polis", true, 1.82f);
        }
        if (w != null)
            for (int i = 0; i < women.Length; i++) if (MakePerson(w, women[i], "kadin_" + i, false, 1.68f)) n++;
        MakeOzel();
        Color[] pc = new Color[256];
        for (int i = 0; i < 256; i++) pc[i] = i < palColors.Count ? palColors[i] : Color.gray;
        palTex.SetPixels(pc);
        palTex.Apply(false, false);
        EditorUtility.SetDirty(palTex);
        File.WriteAllText("Assets/Resources/insan_parca.txt", string.Join("\n", insanParca.ToArray()));
        AssetDatabase.ImportAsset("Assets/Resources/insan_parca.txt");
        Log(n + " yaya modeli olusturuldu, palet renk: " + palColors.Count);
    }

    static readonly List<Color> palColors = new List<Color>();
    static Texture2D palTex;
    static Material palMat;

    static readonly List<string> palBolge = new List<string>();
    static readonly List<string> insanParca = new List<string>();
    /// <summary>Karakter ozellestirme icin: bu malzeme hangi bolge? ten / sac / ust / alt / ayak ("" = degismez)</summary>
    static string InsanBolge(string parca, string mat)
    {
        string m = mat.ToLowerInvariant(), p = parca.ToLowerInvariant();
        if (m.Contains("skin")) return "ten";
        if (m.Contains("hair") || m.Contains("moustache")) return "sac";
        if (m.Contains("metal") || m.Contains("gold") || m.Contains("earring") || m.Contains("eye") || m.Contains("visor") || m.Contains("light_") || m.Contains("tie")) return "";
        if (p.Contains("_body")) return "ust";
        if (p.Contains("_legs")) return "alt";
        if (p.Contains("_feet")) return "ayak";
        return "";
    }

    static int PalIndex(Material m, string bolge = "")
    {
        Color c = m != null ? m.color : Color.gray;
        if (m != null && m.mainTexture != null)
        {
            string tp = AssetDatabase.GetAssetPath(m.mainTexture);
            if (!string.IsNullOrEmpty(tp) && File.Exists(tp))
            {
                Texture2D t = new Texture2D(2, 2);
                if (t.LoadImage(File.ReadAllBytes(tp)))
                {
                    Color32[] px = t.GetPixels32();
                    long r = 0, g = 0, b = 0, k = 0;
                    for (int i = 0; i < px.Length; i += 5) { r += px[i].r; g += px[i].g; b += px[i].b; k++; }
                    if (k > 0) c = new Color(c.r * r / (255f * k), c.g * g / (255f * k), c.b * b / (255f * k), 1f);
                }
                UnityEngine.Object.DestroyImmediate(t);
            }
        }
        c.a = 1f;
        for (int i = 0; i < palColors.Count; i++)
        {
            Color o = palColors[i];
            if (palBolge[i] != bolge) continue;
            if (Mathf.Abs(o.r - c.r) + Mathf.Abs(o.g - c.g) + Mathf.Abs(o.b - c.b) < 0.01f) return i;
        }
        if (palColors.Count >= 256) return 0;
        palColors.Add(c); palBolge.Add(bolge);
        return palColors.Count - 1;
    }

    /// <summary>
    /// Performans: karakterin 4-5 parcasi (bas, govde, bacak, ayak) ve 6-8 malzemesi tek SkinnedMeshRenderer +
    /// tek ortak palet malzemesinde birlestirilir. Yaya basina cizim cagrisi ~8 -> 1.
    /// </summary>
    static void MergeSkinned(GameObject inst, string name)
    {
        List<SkinnedMeshRenderer> rs = new List<SkinnedMeshRenderer>();
        foreach (SkinnedMeshRenderer r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.name != "Pistol" && r.sharedMesh != null) rs.Add(r);
        if (rs.Count == 0) return;
        Transform space = rs[0].transform;
        List<Transform> bones = new List<Transform>();
        List<Matrix4x4> binds = new List<Matrix4x4>();
        Dictionary<Transform, int> bix = new Dictionary<Transform, int>();
        List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        List<Vector2> U = new List<Vector2>();
        List<BoneWeight> W = new List<BoneWeight>();
        List<int> T = new List<int>();
        Dictionary<string, Dictionary<int, int>> bolgeler = new Dictionary<string, Dictionary<int, int>>();
        foreach (SkinnedMeshRenderer r in rs)
        {
            Mesh m = r.sharedMesh;
            Matrix4x4 toSpace = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
            Matrix4x4 fromSpace = toSpace.inverse;
            Transform[] rb = r.bones;
            Matrix4x4[] bp = m.bindposes;
            int[] remap = new int[rb.Length];
            for (int j = 0; j < rb.Length; j++)
            {
                Transform t = rb[j];
                int id;
                if (t == null) { remap[j] = 0; continue; }
                if (!bix.TryGetValue(t, out id))
                {
                    id = bones.Count;
                    bix[t] = id;
                    bones.Add(t);
                    binds.Add(j < bp.Length ? bp[j] * fromSpace : t.worldToLocalMatrix * space.localToWorldMatrix);
                }
                remap[j] = id;
            }
            Vector3[] mv = m.vertices, mn = m.normals;
            BoneWeight[] mw = m.boneWeights;
            Material[] mm = r.sharedMaterials;
            for (int sub = 0; sub < m.subMeshCount; sub++)
            {
                string bl = sub < mm.Length && mm[sub] != null ? InsanBolge(r.name, mm[sub].name) : "";
                int pi = PalIndex(sub < mm.Length ? mm[sub] : null, bl);
                if (bl != "")
                {
                    Dictionary<int, int> bd;
                    if (!bolgeler.TryGetValue(bl, out bd)) { bd = new Dictionary<int, int>(); bolgeler[bl] = bd; }
                    int eski; bd.TryGetValue(pi, out eski); bd[pi] = eski + m.GetTriangles(sub).Length;
                }
                Vector2 uv = new Vector2((pi % 16 + 0.5f) / 16f, (pi / 16 + 0.5f) / 16f);
                Dictionary<int, int> vmap = new Dictionary<int, int>();
                int[] tri = m.GetTriangles(sub);
                foreach (int oi in tri)
                {
                    int ni;
                    if (!vmap.TryGetValue(oi, out ni))
                    {
                        ni = V.Count;
                        vmap[oi] = ni;
                        V.Add(toSpace.MultiplyPoint3x4(mv[oi]));
                        N.Add(mn != null && mn.Length > oi ? toSpace.MultiplyVector(mn[oi]).normalized : Vector3.up);
                        U.Add(uv);
                        BoneWeight w = mw != null && mw.Length > oi ? mw[oi] : new BoneWeight { weight0 = 1f };
                        w.boneIndex0 = remap[Mathf.Clamp(w.boneIndex0, 0, remap.Length - 1)];
                        w.boneIndex1 = remap[Mathf.Clamp(w.boneIndex1, 0, remap.Length - 1)];
                        w.boneIndex2 = remap[Mathf.Clamp(w.boneIndex2, 0, remap.Length - 1)];
                        w.boneIndex3 = remap[Mathf.Clamp(w.boneIndex3, 0, remap.Length - 1)];
                        W.Add(w);
                    }
                    T.Add(ni);
                }
            }
        }
        // en buyuk parca once: renk ona gore secilir
        string satir = name;
        foreach (KeyValuePair<string, Dictionary<int, int>> kv in bolgeler)
        {
            List<KeyValuePair<int, int>> sirali = new List<KeyValuePair<int, int>>(kv.Value);
            sirali.Sort((p1, p2) => p2.Value.CompareTo(p1.Value));
            satir += " " + kv.Key + "=" + string.Join(",", sirali.ConvertAll(z => z.Key.ToString()).ToArray());
        }
        insanParca.Add(satir);
        Mesh merged = new Mesh();
        merged.name = name + "_govde";
        merged.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        merged.SetVertices(V);
        merged.SetNormals(N);
        merged.SetUVs(0, U);
        merged.boneWeights = W.ToArray();
        merged.bindposes = binds.ToArray();
        merged.SetTriangles(T, 0, false);
        merged.RecalculateBounds();
        string mp = GenMesh + "/insan_" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(merged, mp);
        GameObject go = new GameObject("govde_mesh");
        go.transform.SetParent(space.parent, false);
        go.transform.localPosition = space.localPosition;
        go.transform.localRotation = space.localRotation;
        go.transform.localScale = space.localScale;
        SkinnedMeshRenderer smr = go.AddComponent<SkinnedMeshRenderer>();
        smr.bones = bones.ToArray();
        smr.rootBone = rs[0].rootBone;
        smr.sharedMesh = merged;
        smr.sharedMaterial = palMat;
        foreach (SkinnedMeshRenderer r in rs) UnityEngine.Object.DestroyImmediate(r.gameObject);
    }

    static GameObject ImportPeople(string path)
    {
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null) { Log("Model bulunamadi: " + path); return null; }
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.importAnimation = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.isReadable = true;
        mi.animationCompression = ModelImporterAnimationCompression.KeyframeReductionAndCompression;
        mi.SaveAndReimport();
        List<ModelImporterClipAnimation> list = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation c in mi.defaultClipAnimations)
        {
            string take = c.takeName ?? c.name;
            string nm = take.Contains("|") ? take.Substring(take.LastIndexOf('|') + 1) : take;
            if (Array.IndexOf(Clips, nm) < 0) continue;
            bool loop = nm == "Idle" || nm == "Walk" || nm == "Run" || nm == "Idle_Gun" || nm == "Run_Shoot" || nm == "Wave" || nm == "Idle_Neutral";
            c.name = nm;
            c.loopTime = loop;
            c.wrapMode = loop ? WrapMode.Loop : (nm == "Death" ? WrapMode.ClampForever : WrapMode.Once);
            list.Add(c);
        }
        Log(path + ": " + list.Count + " animasyon");
        if (list.Count > 0)
        {
            mi.clipAnimations = list.ToArray();
            mi.SaveAndReimport();
        }
        CleanClips(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static readonly Dictionary<string, AnimationClip[]> cleanClips = new Dictionary<string, AnimationClip[]>();

    /// <summary>
    /// Quaternius FBX kliplerinde iskelet kokune (CharacterArmature) 100x olcek + -90 derece egriler var;
    /// Unity birim donusumuyle carpisip karakteri dev boyuta sisiriyordu (kamera icinde kalip gorunmuyordu).
    /// Kok egrilerini atip yalnizca kemik egrilerini iceren temiz kopyalar olusturur.
    /// </summary>
    static void CleanClips(string fbx)
    {
        string model = Path.GetFileNameWithoutExtension(fbx);
        string dir = "Assets/Generated/Anim_" + model;
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Generated", "Anim_" + model);
        List<AnimationClip> outl = new List<AnimationClip>();
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(fbx))
        {
            AnimationClip c = o as AnimationClip;
            if (c == null || c.name.StartsWith("__preview__")) continue;
            if (Array.IndexOf(Clips, c.name) < 0) continue;
            AnimationClip n = new AnimationClip();
            n.legacy = true;
            n.frameRate = c.frameRate;
            n.wrapMode = c.wrapMode;
            int kept = 0, dropped = 0;
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(c))
            {
                if (b.path == "CharacterArmature" || b.path == "") { dropped++; continue; }
                AnimationUtility.SetEditorCurve(n, b, AnimationUtility.GetEditorCurve(c, b));
                kept++;
            }
            n.EnsureQuaternionContinuity();
            string p = dir + "/" + c.name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(p) != null) AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(n, p);
            outl.Add(n);
            if (c.name == "Idle") Log(model + " Idle: " + kept + " egri tutuldu, " + dropped + " kok egrisi atildi");
        }
        cleanClips[fbx] = outl.ToArray();
    }

    static Transform Deep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            Transform r = Deep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    static Bounds RBounds(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        Bounds b = new Bounds(g.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in rs)
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static Bounds BindBounds(GameObject g)
    {
        bool first = true;
        Bounds b = new Bounds(g.transform.position, Vector3.zero);
        foreach (SkinnedMeshRenderer r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r.sharedMesh == null) continue;
            Bounds mb = r.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                Vector3 w = r.transform.TransformPoint(c);
                if (first) { b = new Bounds(w, Vector3.zero); first = false; } else b.Encapsulate(w);
            }
        }
        return b;
    }

    static bool MakePerson(GameObject model, string[] parts, string name, bool pistol, float height)
    {
        GameObject inst = (GameObject)UnityEngine.Object.Instantiate(model);
        inst.name = "model";
        HashSet<string> keep = new HashSet<string>(parts);
        keep.Add("CharacterArmature");
        if (pistol) keep.Add("Pistol");
        List<GameObject> kill = new List<GameObject>();
        int found = 0;
        foreach (Transform c in inst.transform)
        {
            if (!keep.Contains(c.name)) kill.Add(c.gameObject);
            else if (c.name != "CharacterArmature") found++;
        }
        foreach (GameObject k in kill) UnityEngine.Object.DestroyImmediate(k);
        if (found < 3) { Log("Eksik parca: " + name + " (" + found + ")"); UnityEngine.Object.DestroyImmediate(inst); return false; }
        GameObject root = new GameObject(name);
        inst.transform.SetParent(root.transform, false);
        // yon: omuz ekseninden (sag omuz - sol omuz) hesaplanir. (Eski diz-hedefi (PT) yontemi karakteri ~50 derece
        // yana ceviriyordu: karakter yan yan yuruyordu.)
        Transform sl = Deep(inst.transform, "Shoulder.L") ?? Deep(inst.transform, "UpperArm.L");
        Transform sr = Deep(inst.transform, "Shoulder.R") ?? Deep(inst.transform, "UpperArm.R");
        Vector3 fwd = Vector3.zero;
        if (sl != null && sr != null) fwd = Vector3.Cross(sr.position - sl.position, Vector3.up);
        fwd.y = 0f;
        if (fwd.sqrMagnitude > 1e-10f)
        {
            float ang = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            inst.transform.localRotation = Quaternion.Euler(0f, -ang, 0f) * inst.transform.localRotation;
            Log(name + " yon duzeltmesi: " + ang.ToString("0.0") + " derece");
        }
        else Log("UYARI: " + name + " omuz kemikleri bulunamadi, yon duzeltilmedi");
        // Olcu: SkinnedMeshRenderer.bounds kok kemigin 100x olcegini icerdigi icin yaniltici (karakter 100 kat kuculuyordu).
        // Dinlenme pozunda cizilen sekil = renderer.localToWorld * mesh koseleri; olcu buradan alinir.
        foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            if (t != null && (t.name == "Sword" || (t.name == "Pistol" && !pistol))) UnityEngine.Object.DestroyImmediate(t.gameObject);
        Bounds b = BindBounds(inst);
        Log(name + " dinlenme boyu: " + b.size.y.ToString("0.000"));
        if (b.size.y > 0.0001f) inst.transform.localScale = inst.transform.localScale * (height / b.size.y);
        b = BindBounds(inst);
        inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        Animation a = inst.GetComponent<Animation>();
        if (a == null) a = inst.GetComponentInChildren<Animation>();
        if (a != null)
        {
            a.playAutomatically = true;
            AnimationClip[] cc;
            if (cleanClips.TryGetValue(AssetDatabase.GetAssetPath(model), out cc) && cc.Length > 0)
                AnimationUtility.SetAnimationClips(a, cc);
            AnimationClip idle = a.GetClip("Idle");
            if (idle != null) a.clip = idle;
            a.cullingType = AnimationCullingType.BasedOnRenderers;
        }
        else Log("Animasyon bileseni yok: " + name);
        Bounds wb = BindBounds(inst);
        wb.Expand(new Vector3(0.6f, 0.3f, 0.6f));
        MergeSkinned(inst, name);
        foreach (SkinnedMeshRenderer r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            r.quality = SkinQuality.Bone2;
            r.updateWhenOffscreen = false;
            r.shadowCastingMode = ShadowCastingMode.On;
            Transform rb = r.rootBone != null ? r.rootBone : r.transform;
            bool f2 = true;
            Bounds lb = new Bounds();
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = new Vector3((i & 1) == 0 ? wb.min.x : wb.max.x, (i & 2) == 0 ? wb.min.y : wb.max.y, (i & 4) == 0 ? wb.min.z : wb.max.z);
                Vector3 l = rb.InverseTransformPoint(c);
                if (f2) { lb = new Bounds(l, Vector3.zero); f2 = false; } else lb.Encapsulate(l);
            }
            r.localBounds = lb;
        }
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/People/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return true;
    }

    // ---------------------------------------------------------------- kurucuya ozel karakter (sadece ceyo0134)
    static void MakeOzel()
    {
        const string fbx = "Assets/People/ozel_kiz.fbx";
        if (!File.Exists(fbx)) { Log("Ozel karakter yok"); return; }
        foreach (string tp in new[] { "Assets/People/Ozel/ozel_renk.png", "Assets/People/Ozel/ozel_yuz.png", "Assets/People/Ozel/ozel_normal.png" })
        {
            TextureImporter ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = tp.EndsWith("normal.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }
        GameObject model = ImportPeople(fbx);
        if (model == null) return;
        GameObject inst = (GameObject)UnityEngine.Object.Instantiate(model);
        inst.name = "model";
        GameObject root = new GameObject("ozel_kiz");
        inst.transform.SetParent(root.transform, false);
        Transform sl = Deep(inst.transform, "Shoulder.L"), sr = Deep(inst.transform, "Shoulder.R");
        if (sl != null && sr != null)
        {
            Vector3 fwd = Vector3.Cross(sr.position - sl.position, Vector3.up); fwd.y = 0f;
            float ang = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            inst.transform.localRotation = Quaternion.Euler(0f, -ang, 0f) * inst.transform.localRotation;
            Log("ozel_kiz yon duzeltmesi: " + ang.ToString("0.0"));
        }
        Bounds b = BindBounds(inst);
        Log("ozel_kiz dinlenme boyu: " + b.size.y.ToString("0.000"));
        if (b.size.y > 0.0001f) inst.transform.localScale = inst.transform.localScale * (1.70f / b.size.y);
        b = BindBounds(inst);
        inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        Animation a = inst.GetComponent<Animation>() ?? inst.GetComponentInChildren<Animation>();
        if (a != null)
        {
            a.playAutomatically = true;
            AnimationClip[] cc;
            if (cleanClips.TryGetValue(fbx, out cc) && cc.Length > 0) AnimationUtility.SetAnimationClips(a, cc);
            AnimationClip idle = a.GetClip("Idle");
            if (idle != null) a.clip = idle;
            a.cullingType = AnimationCullingType.BasedOnRenderers;
            Log("ozel_kiz animasyon: " + (cc != null ? cc.Length : 0));
        }
        Material body = NewStd("ozel_govde"); SetMode(body, 0);
        body.color = Color.white;
        body.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/People/Ozel/ozel_renk.png");
        Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/People/Ozel/ozel_normal.png");
        if (nrm != null) { body.SetTexture("_BumpMap", nrm); body.EnableKeyword("_NORMALMAP"); body.SetFloat("_BumpScale", 0.8f); }
        body.SetFloat("_Glossiness", 0.28f); body.SetFloat("_Metallic", 0f);
        Save(body, GenMat + "/ozel_govde.mat");
        Material face = NewStd("ozel_yuz"); SetMode(face, 0);
        face.color = Color.white;
        face.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/People/Ozel/ozel_yuz.png");
        face.SetFloat("_Glossiness", 0.3f); face.SetFloat("_Metallic", 0f);
        Save(face, GenMat + "/ozel_yuz.mat");
        Bounds wb = BindBounds(inst); wb.Expand(new Vector3(0.6f, 0.3f, 0.6f));
        foreach (SkinnedMeshRenderer r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) ms[i] = (ms[i] != null && ms[i].name.ToLower().Contains("face")) ? face : body;
            r.sharedMaterials = ms;
            r.quality = SkinQuality.Bone4;
            r.updateWhenOffscreen = false;
            r.shadowCastingMode = ShadowCastingMode.On;
            Transform rb = r.rootBone != null ? r.rootBone : r.transform;
            bool f2 = true; Bounds lb = new Bounds();
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = new Vector3((i & 1) == 0 ? wb.min.x : wb.max.x, (i & 2) == 0 ? wb.min.y : wb.max.y, (i & 4) == 0 ? wb.min.z : wb.max.z);
                Vector3 l = rb.InverseTransformPoint(c);
                if (f2) { lb = new Bounds(l, Vector3.zero); f2 = false; } else lb.Encapsulate(l);
            }
            r.localBounds = lb;
            Log("ozel_kiz govde: kose=" + (r.sharedMesh != null ? r.sharedMesh.vertexCount : 0) + " malzeme=" + ms.Length + " kemik=" + r.bones.Length);
        }
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/People/ozel_kiz.prefab");
        UnityEngine.Object.DestroyImmediate(root);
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
        GraphicsTiers();
        GameObject camGo = new GameObject("Kamera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.allowHDR = true;
        cam.allowMSAA = false;
        camGo.AddComponent<AudioListener>();
        PostProcessLayer ppl = camGo.AddComponent<PostProcessLayer>();
        PostProcessResources res = AssetDatabase.LoadAssetAtPath<PostProcessResources>("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
        if (res == null) Log("UYARI: PostProcessResources bulunamadi");
        ppl.Init(res);
        ppl.volumeTrigger = camGo.transform;
        ppl.volumeLayer = 1;
        ppl.antialiasingMode = PostProcessLayer.Antialiasing.FastApproximateAntialiasing;
        ppl.fastApproximateAntialiasing.fastMode = true;
        GameObject vol = new GameObject("Efekt");
        PostProcessVolume pv = vol.AddComponent<PostProcessVolume>();
        pv.isGlobal = true;
        pv.priority = 1f;
        pv.sharedProfile = MakeProfile();
        GameObject boot = new GameObject("Oyun");
        boot.AddComponent<Kirvana.Game>();
        Shader gsh = Shader.Find("Ceyo/Gokyuzu");
        if (gsh == null) { Debug.LogError("[KIRVANA] Ceyo/Gokyuzu bulunamadi"); gsh = Shader.Find("Skybox/Procedural"); }
        Material sky = new Material(gsh);
        sky.name = "Gokyuzu";
        Save(sky, "Assets/Generated/Gokyuzu.mat");
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Gokyuzu.mat");
        RenderSettings.sun = l;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.05f;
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
        PlayerSettings.companyName = "ceyo0134";
        PlayerSettings.productName = "Ceyo City";
#if UNITY_2021_2_OR_NEWER
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ceyo.ceyocity");
#else
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ceyo.ceyocity");
#endif
        // surum: derleme sistemi her APK'da artirir (-ceyoSurum 3.<derleme no>); yoksa sabit
        string surum = "2.9";
        string[] cla = System.Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < cla.Length; i++) if (cla[i] == "-ceyoSurum") surum = cla[i + 1];
        PlayerSettings.bundleVersion = surum;
        { int code; string[] sp = surum.Split('.'); if (sp.Length > 1 && int.TryParse(sp[sp.Length - 1], out code) && code > PlayerSettings.Android.bundleVersionCode) PlayerSettings.Android.bundleVersionCode = code; }
        // IMZA (v2, Aralik 2026): yeni anahtar. Eski surumun (ceyocity.keystore) ustune KURULMAZ, bir kez silip kurmak gerekir.
        // Bundan sonraki her derleme bu ayni anahtarla imzalanir: guncellemeler hep USTUNE kurulur, kayitlar silinmez.
        string ks = Path.GetFullPath("Keystore/ceyocity2.keystore");
        if (File.Exists(ks))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = "Ovf1uFWtpAL9Tt1gLv1HVcos";
            PlayerSettings.Android.keyaliasName = "ceyocity2";
            PlayerSettings.Android.keyaliasPass = "Ovf1uFWtpAL9Tt1gLv1HVcos";
            Log("Sabit imza anahtari (v2) kullaniliyor");
        }
        else Debug.LogWarning("[KIRVANA] Keystore bulunamadi, debug anahtari kullanilacak");
        // surum kodu her derlemede artar (guncelleme olarak kurulabilsin)
        PlayerSettings.Android.bundleVersionCode = 70000;   // SABIT: launcher eski surumu de yeninin ustune kurabilsin (Android ancak ayni ya da buyuk numarayi kurar). Play Store icin bu artmali.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
#if UNITY_2022_1_OR_NEWER
        // Unity 6: 64 bit IL2CPP (daha hizli kod, Play Store sarti)
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
#else
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.Mono2x);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel21;
#endif
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Linear;
#if UNITY_2021_2_OR_NEWER
        PlayerSettings.SetMobileMTRendering(UnityEditor.Build.NamedBuildTarget.Android, true);
#else
        PlayerSettings.SetMobileMTRendering(BuildTargetGroup.Android, true);
#endif
        PlayerSettings.gpuSkinning = true;
        PlayerSettings.Android.blitType = AndroidBlitType.Auto;   // goruntuyu dogrudan ekrana ciz, fazladan tam ekran kopya yapma
        // Optimized Frame Pacing (Swappy) varsa ac: titremeyen, kararli kare hizi
        System.Reflection.PropertyInfo ofp = typeof(PlayerSettings.Android).GetProperty("optimizedFramePacing", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        if (ofp != null) { ofp.SetValue(null, true, null); Log("Optimized Frame Pacing acik"); }
        PlayerSettings.Android.startInFullscreen = true;
        // Acilis: Unity logosu yerine Ceyo City logosu + yukleme ekrani gorseli (Unity 6'da Unity logosu zorunlu degil)
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.02f, 0.02f, 0.04f);
        Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Icon/splash_logo.png");
        Sprite bgs = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Icon/splash_bg.jpg");
        try
        {
            PlayerSettings.SplashScreen.show = logo != null;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
            PlayerSettings.SplashScreen.overlayOpacity = 0.55f;
            if (bgs != null) { PlayerSettings.SplashScreen.background = bgs; PlayerSettings.SplashScreen.backgroundPortrait = bgs; }
            if (logo != null) PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(1.6f, logo) };
            Log("Acilis ekrani: Ceyo City logosu (Unity logosu kapali)");
        }
        catch (Exception e) { Log("Acilis ekrani ayarlanamadi: " + e.Message); }
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
#if UNITY_2021_2_OR_NEWER
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#else
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
#endif
        QualitySettings.realtimeReflectionProbes = true;
        Log("Oyuncu ayarlari yapildi");
    }
}
