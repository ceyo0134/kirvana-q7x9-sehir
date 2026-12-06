using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Lastik izleri (zamanla silinir) ve drift dumani.
    /// Izler: tek bir halka tampon mesh (tek cizim cagrisi). Duman: tek bir dunya-uzayi parcacik sistemi.
    /// </summary>
    public class Skids : MonoBehaviour
    {
        public static Skids I;
        const int MAX = 900;          // ayni anda en fazla iz parcasi
        const float LIFE = 28f;       // iz kac saniyede tamamen silinir
        const float HALF_W = 0.12f;   // iz genisliginin yarisi (m)
        Mesh mesh;
        Vector3[] v;
        Color32[] col;
        float[] born, inten;
        int head;
        bool dirty;
        float fadeT;
        ParticleSystem smoke;
        int smokeBudget;

        public static void Ensure()
        {
            if (I == null) new GameObject("LastikIzleri").AddComponent<Skids>();
        }

        void Awake()
        {
            I = this;
            v = new Vector3[MAX * 4];
            col = new Color32[MAX * 4];
            born = new float[MAX];
            inten = new float[MAX];
            Vector2[] uv = new Vector2[MAX * 4];
            int[] tri = new int[MAX * 6];
            for (int i = 0; i < MAX; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(1, 0); uv[i * 4 + 2] = new Vector2(0, 1); uv[i * 4 + 3] = new Vector2(1, 1);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1;
                tri[i * 6 + 3] = i * 4 + 1; tri[i * 6 + 4] = i * 4 + 2; tri[i * 6 + 5] = i * 4 + 3;
                born[i] = -999f;
            }
            mesh = new Mesh();
            mesh.name = "lastik_izleri";
            mesh.MarkDynamic();
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.colors32 = col;
            mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6000f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = gameObject.AddComponent<MeshRenderer>();
            Shader sh = Shader.Find("Sprites/Default");
            Material m = new Material(sh);
            m.mainTexture = StripeTex();
            m.renderQueue = 2460;   // yoldan sonra, saydam esyalardan once
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            MakeSmoke(sh);
        }

        /// <summary>Lastik dokusu: kenarlari yumusak, ortasinda tirtil cizgileri.</summary>
        static Texture2D StripeTex()
        {
            const int n = 32;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n;
                    float edge = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 7f);
                    float tread = 0.78f + 0.22f * Mathf.Sin(u * Mathf.PI * 9f);
                    px[y * n + x] = new Color(0.04f, 0.04f, 0.045f, edge * tread);
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Texture2D SoftTex()
        {
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            System.Random r = new System.Random(5);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    a *= 0.75f + 0.25f * (float)r.NextDouble();
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        void MakeSmoke(Shader sh)
        {
            GameObject sg = new GameObject("DriftDumani");
            sg.transform.SetParent(transform, false);
            smoke = sg.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = smoke.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 420;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.025f;
            ParticleSystem.EmissionModule em = smoke.emission;
            em.enabled = false;
            ParticleSystem.ShapeModule shp = smoke.shape;
            shp.enabled = false;
            ParticleSystem.SizeOverLifetimeModule sol = smoke.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.35f, 1.9f), new Keyframe(1f, 3.6f)));
            ParticleSystem.ColorOverLifetimeModule colm = smoke.colorOverLifetime;
            colm.enabled = true;
            Gradient gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.9f, 0.92f), 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colm.color = new ParticleSystem.MinMaxGradient(gr);
            ParticleSystem.RotationOverLifetimeModule rot = smoke.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            ParticleSystem.VelocityOverLifetimeModule vel = smoke.velocityOverLifetime;
            vel.enabled = false;
            ParticleSystemRenderer pr = sg.GetComponent<ParticleSystemRenderer>();
            Material m = new Material(sh);
            m.mainTexture = SoftTex();
            pr.sharedMaterial = m;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sortMode = ParticleSystemSortMode.Distance;
            pr.maxParticleSize = 0.6f;
            smoke.Play();
        }

        /// <summary>Bir iz parcasi ekler (a->b). Cok kisa parcayi atlar; false donerse 'a' korunmali.</summary>
        public bool Segment(Vector3 a, Vector3 b, Vector3 n, float k)
        {
            Vector3 d = b - a;
            float len2 = d.sqrMagnitude;
            if (len2 < 0.04f) return false;           // 20 cm'den kisa: biriktir
            if (len2 > 9f) return true;               // isinlanma / kopukluk: cizme
            Vector3 side = Vector3.Cross(d / Mathf.Sqrt(len2), n).normalized * HALF_W;
            Vector3 lift = n * 0.022f;
            int i = head * 4;
            v[i] = a - side + lift; v[i + 1] = a + side + lift; v[i + 2] = b - side + lift; v[i + 3] = b + side + lift;
            born[head] = Time.time;
            inten[head] = Mathf.Clamp01(k);
            byte al = (byte)(Mathf.Clamp01(k) * 215f);
            Color32 c = new Color32(255, 255, 255, al);
            col[i] = c; col[i + 1] = c; col[i + 2] = c; col[i + 3] = c;
            head = (head + 1) % MAX;
            dirty = true;
            return true;
        }

        public void Puff(Vector3 p, Vector3 carVel, float k) { Puff(p, carVel, k, Color.clear); }

        /// <summary>tint.a &gt; 0 ise renkli duman (modifiye: lastik dumani rengi).</summary>
        public void Puff(Vector3 p, Vector3 carVel, float k, Color tint)
        {
            if (!Ayarlar.smoke || smoke == null) return;
            if (smokeBudget <= 0) return;
            smokeBudget--;
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            ep.position = p + Vector3.up * 0.25f + Random.insideUnitSphere * 0.15f;
            ep.velocity = carVel * 0.18f + Vector3.up * Random.Range(0.4f, 1f) + Random.insideUnitSphere * 0.5f;
            float g = Random.Range(0.82f, 0.95f);
            Color sc = new Color(g, g, g + 0.02f, Mathf.Lerp(0.28f, 0.7f, k));
            if (tint.a > 0f) sc = new Color(Mathf.Lerp(tint.r, 1f, 0.15f) * g, Mathf.Lerp(tint.g, 1f, 0.15f) * g, Mathf.Lerp(tint.b, 1f, 0.15f) * g, sc.a);
            ep.startColor = sc;
            ep.startSize = Random.Range(0.8f, 1.35f);
            ep.startLifetime = Random.Range(1.8f, 2.8f);
            smoke.Emit(ep, 1);
        }

        void LateUpdate()
        {
            // kalite: dusukte daha az duman
            int q = Game.QualityLevel();
            smokeBudget = q == 0 ? 2 : (q == 1 ? 4 : 7);
            fadeT -= Time.deltaTime;
            if (fadeT <= 0f)
            {
                fadeT = 0.25f;
                float now = Time.time;
                for (int s = 0; s < MAX; s++)
                {
                    float age = now - born[s];
                    if (age < 0f || born[s] < -900f) continue;
                    int i = s * 4;
                    if (age >= LIFE)
                    {
                        born[s] = -999f;
                        Color32 z = new Color32(255, 255, 255, 0);
                        col[i] = z; col[i + 1] = z; col[i + 2] = z; col[i + 3] = z;
                        v[i] = v[i + 1] = v[i + 2] = v[i + 3] = Vector3.zero;
                    }
                    else
                    {
                        // ilk %40'ta tam koyu, sonra yavasca silinir
                        float f = Mathf.Clamp01(1f - (age / LIFE - 0.4f) / 0.6f);
                        byte al = (byte)(inten[s] * 215f * f);
                        Color32 c = new Color32(255, 255, 255, al);
                        col[i] = c; col[i + 1] = c; col[i + 2] = c; col[i + 3] = c;
                    }
                }
                dirty = true;
            }
            if (dirty)
            {
                mesh.vertices = v;
                mesh.colors32 = col;
                dirty = false;
            }
        }

        public void Clear()
        {
            for (int s = 0; s < MAX; s++) born[s] = -999f;
            for (int i = 0; i < v.Length; i++) { v[i] = Vector3.zero; col[i] = new Color32(255, 255, 255, 0); }
            dirty = true;
            if (smoke != null) smoke.Clear();
        }
    }
}
