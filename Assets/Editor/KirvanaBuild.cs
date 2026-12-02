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
        Textures();
        Templates();
        Cars();
        Props();
        People();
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
            if (string.IsNullOrEmpty(path)) path = "build/Android/CeyoCity.apk";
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

    /// <summary>Test icin Linux oyuncusu (sanal makinede xvfb ile calistirilip ekran goruntusu alinir).</summary>
    public static void Linux()
    {
        try
        {
            Prepare();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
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
            int max = icon ? 512 : (city ? 1024 : (prop ? 256 : 512));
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
            float[] area = new float[Mathf.Max(1, nm)];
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
                    int am = mi >= 0 && mi < mats.Length ? mi : 0;
                    for (int k = 0; k + 2 < ni; k += 3)
                        area[am] += Vector3.Cross(V[idx[k + 1]] - V[idx[k]], V[idx[k + 2]] - V[idx[k]]).magnitude * 0.5f;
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
            TuneCarMats(mats, area);
            string pp = ResCars + "/" + key + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, pp);
            UnityEngine.Object.DestroyImmediate(root);
        }
    }


    /// <summary>
    /// Arac malzemeleri: en genis opak yuzey = boya (cila gibi parlak), cam/krom parlak, lastik mat.
    /// GTA/Sketchfab modellerinde puruzluluk dokulari kayboldugu icin hepsi 0.4 duz gorunuyordu.
    /// </summary>
    static void TuneCarMats(Material[] mats, float[] area)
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
            else if (i == paint) { sm = Mathf.Max(sm, m.mainTexture != null ? 0.78f : 0.88f); met = Mathf.Clamp(met, 0.15f, 0.4f); }
            else if (n.Contains("tire") || n.Contains("tyre") || n.Contains("rubber")) { sm = 0.25f; met = 0f; }
            else if (lum < 0.04f) { sm = Mathf.Min(Mathf.Max(sm, 0.3f), 0.45f); }
            else if (Mathf.Abs(sm - 0.4f) < 0.02f) { sm = 0.62f; }
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Glossiness", sm);
            EditorUtility.SetDirty(m);
        }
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
                ts.standardShaderQuality = ShaderQuality.High;
                ts.reflectionProbeBoxProjection = true;
                ts.reflectionProbeBlending = true;
                ts.cascadedShadowMaps = true;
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
                br.ReadSingle(); br.ReadSingle();
                br.ReadSingle(); br.ReadSingle(); br.ReadSingle();
                br.ReadInt32();
                string tex = ReadStr(br);
                string tp = PropDir + "/" + tex + ".png";
                string ck;
                if (!string.IsNullOrEmpty(tex) && File.Exists(tp)) ck = Md5(tp);
                else ck = "c" + ColorUtility.ToHtmlStringRGB(col);
                Material m;
                if (!cache.TryGetValue(ck, out m))
                {
                    m = NewStd("pm_" + ck);
                    SetMode(m, 0);
                    Color g = ck.StartsWith("c") ? col.gamma : Color.white;
                    g.a = 1f;
                    m.color = g;
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Glossiness", 0.24f);
                    if (!ck.StartsWith("c")) m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                    Save(m, ResPropMat + "/" + m.name + ".mat");
                    cache[ck] = m;
                }
                mats[i] = m;
            }
            int np = br.ReadInt32();
            List<Vector3> V = new List<Vector3>();
            List<Vector3> N = new List<Vector3>();
            List<Vector2> U = new List<Vector2>();
            Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();
            for (int p = 0; p < np; p++)
            {
                ReadStr(br);
                Vector3 pivot = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                int ns = br.ReadInt32();
                for (int s = 0; s < ns; s++)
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
            }
            Mesh mesh = new Mesh();
            mesh.name = "prop_" + key;
            mesh.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, U);
            List<Material> ml = new List<Material>(tris.Keys);
            mesh.subMeshCount = ml.Count;
            for (int s = 0; s < ml.Count; s++) mesh.SetTriangles(tris[ml[s]], s, false);
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            string mp = GenMesh + "/prop_" + key + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(mp) != null) AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(mesh, mp);
            GameObject root = new GameObject(key);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterials = ml.ToArray();
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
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
        int n = 0;
        if (m != null)
        {
            for (int i = 0; i < men.Length; i++) if (MakePerson(m, men[i], "erkek_" + i, false, 1.8f)) n++;
            MakePerson(m, new[] { "Casual2_Head", "Casual_Body", "Casual_Legs", "Casual_Feet" }, "oyuncu", true, 1.8f);
            MakePerson(m, new[] { "Swat_Head", "Swat_Body", "Swat_Legs", "Swat_Feet" }, "polis", true, 1.82f);
        }
        if (w != null)
            for (int i = 0; i < women.Length; i++) if (MakePerson(w, women[i], "kadin_" + i, false, 1.68f)) n++;
        Log(n + " yaya modeli olusturuldu");
    }

    static GameObject ImportPeople(string path)
    {
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null) { Log("Model bulunamadi: " + path); return null; }
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.importAnimation = true;
        mi.importMaterials = true;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.isReadable = false;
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
        // yon: diz hedefi (PT) dizin onundedir
        Transform pt = Deep(inst.transform, "PT.L"), knee = Deep(inst.transform, "LowerLeg.L");
        Transform foot = Deep(inst.transform, "Foot.L"), toe = Deep(inst.transform, "Foot.L_end");
        Vector3 d = Vector3.zero;
        if (pt != null && knee != null) d = pt.position - knee.position;
        d.y = 0f;
        if (d.sqrMagnitude < 1e-8f && foot != null && toe != null) { d = toe.position - foot.position; d.y = 0f; }
        if (d.sqrMagnitude > 1e-8f)
        {
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            inst.transform.localRotation = Quaternion.Euler(0f, -ang, 0f) * inst.transform.localRotation;
        }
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
        Material sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.name = "Gokyuzu";
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_SunSizeConvergence", 6f);
        sky.SetFloat("_AtmosphereThickness", 0.85f);
        sky.SetColor("_SkyTint", new Color(0.46f, 0.6f, 0.82f));
        sky.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.74f));
        sky.SetFloat("_Exposure", 1.2f);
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
        PlayerSettings.companyName = "Ceyo";
        PlayerSettings.productName = "Ceyo City";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ceyo.ceyocity");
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
        PlayerSettings.gpuSkinning = true;
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.07f, 0.07f, 0.1f);
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        QualitySettings.realtimeReflectionProbes = true;
        Log("Oyuncu ayarlari yapildi");
    }
}
