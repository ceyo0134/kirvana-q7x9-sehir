using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kirvana
{
    /// <summary>Calisma zamaninda malzeme ureten yardimci. Sablonlar Resources/Mat altinda (build sirasinda editor uretir),
    /// boylece Standard shader varyantlari APK'ya girer.</summary>
    public static class Mats
    {
        static Material opaque, emissive, fade, cutout;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static void Init()
        {
            if (opaque != null) return;
            opaque = Resources.Load<Material>("Mat/Opaque");
            emissive = Resources.Load<Material>("Mat/Emissive");
            fade = Resources.Load<Material>("Mat/Fade");
            cutout = Resources.Load<Material>("Mat/Cutout");
            Shader std = Shader.Find("Ceyo/Standart");
            if (std == null) std = Shader.Find("Standard");
            if (opaque == null) opaque = new Material(std);
            if (emissive == null) { emissive = new Material(opaque); emissive.EnableKeyword("_EMISSION"); }
            if (fade == null) fade = new Material(opaque);
            if (cutout == null) cutout = new Material(opaque);
        }

        public static Material Color(Color c, float metal = 0f, float smooth = 0.25f)
        {
            Init();
            string k = "c" + c.ToString("F3") + metal.ToString("F2") + smooth.ToString("F2");
            Material m;
            if (cache.TryGetValue(k, out m)) return m;
            m = new Material(opaque);
            m.color = c;
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", smooth);
            cache[k] = m;
            return m;
        }

        public static Material Tex(string tex, Color tint, float smooth = 0.12f)
        {
            Init();
            string k = "t" + tex + tint.ToString("F3") + smooth.ToString("F2");
            Material m;
            if (cache.TryGetValue(k, out m)) return m;
            m = new Material(opaque);
            Texture2D t = Resources.Load<Texture2D>("Tex/" + tex);
            if (t != null) m.mainTexture = t;
            // yuzey turu: cim tekrar etmez, yolda su birikir, cephede gece pencere yanar
            if (tex == "grass" || tex == "kaya") m.EnableKeyword("_ZEMIN");
            else if (tex == "road" || tex == "asphalt" || tex == "sidewalk") m.EnableKeyword("_YOL");
            else if (tex.StartsWith("facade_")) m.EnableKeyword("_PENCERE");
            m.color = tint;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", smooth);
            cache[k] = m;
            return m;
        }

        /// <summary>Uzak/dis agaclar: gercek agac modelinin resmi, capraz kartlarda (top agaclarin yerine; ucgen sayisi da azalir).</summary>
        public static Material Agac()
        {
            Init();
            Material m;
            if (cache.TryGetValue("agac", out m)) return m;
            m = new Material(cutout);
            Texture2D t = Resources.Load<Texture2D>("Tex/agac");
            if (t != null) m.mainTexture = t;
            m.color = new UnityEngine.Color(0.74f, 0.80f, 0.70f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_YAPRAK");
            m.SetFloat("_Cutoff", 0.45f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Glossiness", 0.08f);
            cache["agac"] = m;
            return m;
        }

        public static Material Emit(Color c, float intensity = 1.5f)
        {
            Init();
            string k = "e" + c.ToString("F3") + intensity.ToString("F2");
            Material m;
            if (cache.TryGetValue(k, out m)) return m;
            m = new Material(emissive);
            m.color = c;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            cache[k] = m;
            return m;
        }

        /// <summary>Ortak olmayan (her nesneye ozel) yanip sonen malzeme.</summary>
        public static Material EmitUnique(Color c, float intensity = 1.5f)
        {
            Init();
            Material m = new Material(emissive);
            m.color = c;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return m;
        }

        public static Material Fade(Color c)
        {
            Init();
            string k = "f" + c.ToString("F3");
            Material m;
            if (cache.TryGetValue(k, out m)) return m;
            m = new Material(fade);
            m.color = c;
            cache[k] = m;
            return m;
        }
    }

    /// <summary>Basit mesh kurucu: dortgen ve kutu ekler, alt-mesh (malzeme) destekli.</summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<List<int>> subs = new List<List<int>>();

        public MeshBuilder(int subCount = 1)
        {
            for (int i = 0; i < subCount; i++) subs.Add(new List<int>());
        }

        /// <summary>bl, tl, tr, br: onden bakildiginda sol-alt, sol-ust, sag-ust, sag-alt.</summary>
        public void Quad(int sub, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, Vector2 ubl, Vector2 utl, Vector2 utr, Vector2 ubr)
        {
            int s = v.Count;
            Vector3 nn = Vector3.Cross(tl - bl, tr - bl).normalized;
            v.Add(bl); v.Add(tl); v.Add(tr); v.Add(br);
            n.Add(nn); n.Add(nn); n.Add(nn); n.Add(nn);
            uv.Add(ubl); uv.Add(utl); uv.Add(utr); uv.Add(ubr);
            List<int> t = subs[sub];
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
            t.Add(s); t.Add(s + 2); t.Add(s + 3);
        }

        /// <summary>Yatay dortgen (normal yukari). x0..x1, z0..z1, y yuksekliginde. UV metre/olcek.</summary>
        public void Flat(int sub, float x0, float z0, float x1, float z1, float y, float uvScale, bool uAlongZ = false, float uOff = 0f, float vOff = 0f)
        {
            Vector3 bl = new Vector3(x0, y, z0), tl = new Vector3(x0, y, z1), tr = new Vector3(x1, y, z1), br = new Vector3(x1, y, z0);
            if (!uAlongZ)
                Quad(sub, bl, tl, tr, br,
                    new Vector2(x0 * uvScale + uOff, z0 * uvScale + vOff), new Vector2(x0 * uvScale + uOff, z1 * uvScale + vOff),
                    new Vector2(x1 * uvScale + uOff, z1 * uvScale + vOff), new Vector2(x1 * uvScale + uOff, z0 * uvScale + vOff));
            else
                Quad(sub, bl, tl, tr, br,
                    new Vector2(z0 * uvScale + uOff, x0 * uvScale + vOff), new Vector2(z1 * uvScale + uOff, x0 * uvScale + vOff),
                    new Vector2(z1 * uvScale + uOff, x1 * uvScale + vOff), new Vector2(z0 * uvScale + uOff, x1 * uvScale + vOff));
        }

        /// <summary>Yatay dortgen, UV'ler dogrudan verilir (u0..u1 x yonunde / v0..v1 z yonunde) ya da donuk.</summary>
        public void FlatUV(int sub, float x0, float z0, float x1, float z1, float y, Vector2 uBL, Vector2 uTL, Vector2 uTR, Vector2 uBR)
        {
            Quad(sub, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), uBL, uTL, uTR, uBR);
        }

        /// <summary>Kutu: yan yuzler sideSub, ust yuz topSub (-1 ise yok). UV: u = yatay metre * su, v = dikey metre * sv.</summary>
        public void Box(Vector3 min, Vector3 max, int sideSub, int topSub, float su, float sv, float topScale, float uOff = 0f)
        {
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            float w = x1 - x0, d = z1 - z0, h = y1 - y0;
            float vb = y0 * sv, vt = y1 * sv;
            // +Z yuzu (izleyicinin sagi -X)
            Quad(sideSub, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1),
                new Vector2(uOff, vb), new Vector2(uOff, vt), new Vector2(uOff + w * su, vt), new Vector2(uOff + w * su, vb));
            // -Z yuzu (sag +X)
            Quad(sideSub, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0),
                new Vector2(uOff, vb), new Vector2(uOff, vt), new Vector2(uOff + w * su, vt), new Vector2(uOff + w * su, vb));
            // +X yuzu (sag +Z)
            Quad(sideSub, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1),
                new Vector2(uOff, vb), new Vector2(uOff, vt), new Vector2(uOff + d * su, vt), new Vector2(uOff + d * su, vb));
            // -X yuzu (sag -Z)
            Quad(sideSub, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0),
                new Vector2(uOff, vb), new Vector2(uOff, vt), new Vector2(uOff + d * su, vt), new Vector2(uOff + d * su, vb));
            if (topSub >= 0)
                Flat(topSub, x0, z0, x1, z1, y1, topScale);
        }

        /// <summary>Agac: 3 capraz kart (6 ucgen). Doku sol yari yaprakli, sag yari cam.</summary>
        public void AgacKart(int sub, Vector3 p, float boy, bool cam, float yaw)
        {
            float u0 = cam ? 0.5f : 0f, h = boy * 0.5f;
            for (int k = 0; k < 3; k++)
            {
                float a = (yaw + k * 60f) * Mathf.Deg2Rad;
                Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), b = p - Vector3.up * 0.1f, t = b + Vector3.up * boy;
                int s = v.Count;
                v.Add(b - r * h); v.Add(t - r * h); v.Add(t + r * h); v.Add(b + r * h);
                n.Add((-r + Vector3.up * 0.5f).normalized); n.Add((-r * 0.5f + Vector3.up).normalized);
                n.Add((r * 0.5f + Vector3.up).normalized); n.Add((r + Vector3.up * 0.5f).normalized);
                uv.Add(new Vector2(u0 + 0.002f, 0f)); uv.Add(new Vector2(u0 + 0.002f, 0.995f)); uv.Add(new Vector2(u0 + 0.498f, 0.995f)); uv.Add(new Vector2(u0 + 0.498f, 0f));
                List<int> l = subs[sub];
                l.Add(s); l.Add(s + 1); l.Add(s + 2); l.Add(s); l.Add(s + 2); l.Add(s + 3);
            }
        }

        /// <summary>Var olan bir mesh'i donusturerek ekler (tek alt-mesh'e).</summary>
        public void AddMesh(Mesh src, Matrix4x4 m, int sub, float uvScale = 1f)
        {
            int s = v.Count;
            Vector3[] sv = src.vertices;
            Vector3[] sn = src.normals;
            Vector2[] su = src.uv;
            for (int i = 0; i < sv.Length; i++)
            {
                v.Add(m.MultiplyPoint3x4(sv[i]));
                n.Add(sn.Length == sv.Length ? m.MultiplyVector(sn[i]).normalized : Vector3.up);
                uv.Add(su.Length == sv.Length ? su[i] * uvScale : Vector2.zero);
            }
            int[] tr = src.triangles;
            List<int> t = subs[sub];
            for (int i = 0; i < tr.Length; i++) t.Add(s + tr[i]);
        }

        public Mesh Build(string name = "mesh")
        {
            Mesh m = new Mesh();
            m.name = name;
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Bos alt-mesh'leri atarak nesneye MeshFilter/MeshRenderer ekler.</summary>
        public void Attach(GameObject go, Material[] mats, bool shadows = true)
        {
            List<int> keep = new List<int>();
            for (int i = 0; i < subs.Count; i++) if (subs[i].Count > 0) keep.Add(i);
            Mesh m = new Mesh();
            m.name = go.name;
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.subMeshCount = Mathf.Max(1, keep.Count);
            Material[] used = new Material[Mathf.Max(1, keep.Count)];
            for (int k = 0; k < keep.Count; k++)
            {
                m.SetTriangles(subs[keep[k]], k);
                used[k] = mats[Mathf.Min(keep[k], mats.Length - 1)];
            }
            if (keep.Count == 0) used[0] = mats[0];
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = used;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        public GameObject Make(string name, Transform parent, Material[] mats, bool shadows = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Attach(go, mats, shadows);
            return go;
        }
    }

    public static class Prims
    {
        static Mesh lowSphere;

        /// <summary>Dusuk poligonlu kure (dinamik batching'e uygun, ~60 tepe).</summary>
        public static Mesh LowSphere()
        {
            if (lowSphere != null) return lowSphere;
            int seg = 8, ring = 6;
            List<Vector3> vs = new List<Vector3>();
            List<Vector3> ns = new List<Vector3>();
            List<int> tr = new List<int>();
            for (int r = 0; r <= ring; r++)
            {
                float a = Mathf.PI * r / ring;
                for (int s = 0; s <= seg; s++)
                {
                    float b = 2 * Mathf.PI * s / seg;
                    Vector3 p = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    vs.Add(p * 0.5f);
                    ns.Add(p);
                }
            }
            for (int r = 0; r < ring; r++)
                for (int s = 0; s < seg; s++)
                {
                    int i0 = r * (seg + 1) + s, i1 = i0 + seg + 1;
                    tr.Add(i0); tr.Add(i0 + 1); tr.Add(i1);
                    tr.Add(i0 + 1); tr.Add(i1 + 1); tr.Add(i1);
                }
            lowSphere = new Mesh();
            lowSphere.name = "lowsphere";
            lowSphere.SetVertices(vs);
            lowSphere.SetNormals(ns);
            lowSphere.SetUVs(0, new List<Vector2>(new Vector2[vs.Count]));
            lowSphere.SetTriangles(tr, 0);
            lowSphere.RecalculateBounds();
            return lowSphere;
        }

        static Mesh lowCyl;

        /// <summary>Dusuk poligonlu silindir (yaricap 0.5, yukseklik 1, taban y=0).</summary>
        public static Mesh LowCylinder()
        {
            if (lowCyl != null) return lowCyl;
            int seg = 8;
            List<Vector3> vs = new List<Vector3>();
            List<Vector3> ns = new List<Vector3>();
            List<int> tr = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float a = 2 * Mathf.PI * s / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vs.Add(d * 0.5f); ns.Add(d);
                vs.Add(d * 0.5f + Vector3.up); ns.Add(d);
            }
            for (int s = 0; s < seg; s++)
            {
                int i0 = s * 2;
                tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 3);
                tr.Add(i0); tr.Add(i0 + 3); tr.Add(i0 + 2);
            }
            int c = vs.Count;
            vs.Add(Vector3.up); ns.Add(Vector3.up);
            for (int s = 0; s <= seg; s++)
            {
                float a = 2 * Mathf.PI * s / seg;
                vs.Add(new Vector3(Mathf.Cos(a) * 0.5f, 1, Mathf.Sin(a) * 0.5f)); ns.Add(Vector3.up);
            }
            for (int s = 0; s < seg; s++) { tr.Add(c); tr.Add(c + 2 + s); tr.Add(c + 1 + s); }
            lowCyl = new Mesh();
            lowCyl.name = "lowcyl";
            lowCyl.SetVertices(vs);
            lowCyl.SetNormals(ns);
            lowCyl.SetUVs(0, new List<Vector2>(new Vector2[vs.Count]));
            lowCyl.SetTriangles(tr, 0);
            lowCyl.RecalculateBounds();
            return lowCyl;
        }

        /// <summary>Collider'siz basit kutu/kure nesnesi.</summary>
        public static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            if (type == PrimitiveType.Sphere) go.GetComponent<MeshFilter>().sharedMesh = LowSphere();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }
    }

    public static class Util
    {
        /// <summary>
        /// Dogma noktasi bos mu? (Eski CheckSphere zemine/kaldirima degip HER ZAMAN dolu diyordu: trafik, polis ve park araclari hic dogmuyordu.)
        /// Zeminin ustunde kalan bir kutuyla bakar.
        /// </summary>
        public static bool Free(Vector3 p, float r)
        {
            return !Physics.CheckBox(new Vector3(p.x, p.y + 1.35f, p.z), new Vector3(r, 0.9f, r), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static float FlatDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static bool InView(Camera cam, Vector3 p, float margin = 0.1f)
        {
            if (cam == null) return false;
            Vector3 vp = cam.WorldToViewportPoint(p);
            return vp.z > 0f && vp.x > -margin && vp.x < 1f + margin && vp.y > -margin && vp.y < 1f + margin;
        }

        public static string Money(int m)
        {
            return m.ToString("N0").Replace(",", ".") + " Cenox";   // oyunun para birimi: Cenox
        }
    }
}
