using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Hava durumu: acik, bulutlu, yagmurlu, sisli. Her 10 dakikada bir gercek saate (UTC) gore degisir,
    /// online'da herkes ayni havayi gorur. Yagmur kamerayi izleyen parcaciklar + yagmur sesi; sis gorus mesafesini kisaltir.
    /// Simsek yok (epilepsi icin guvenli).
    /// </summary>
    public class Hava : MonoBehaviour
    {
        public static Hava I;
        public static float Rain, Fog, Cloud;       // 0..1 yumusak gecisli
        public static int State;                    // 0 acik, 1 bulutlu, 2 yagmur, 3 sis
        public static int forceState = -1;          // test turu icin
        public static readonly string[] Names = { "Güneşli", "Bulutlu", "Yağmurlu", "Sisli" };
        ParticleSystem ps;
        AudioSource rainSnd;
        float baseStart = -1f, baseEnd = -1f, lastStart, lastEnd;

        void Awake() { I = this; }

        public static int StateAt(long unixSec)
        {
            long slot = unixSec / 600;
            uint h = (uint)(slot * 2654435761L) ^ 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            int v = (int)(h % 100);
            return v < 50 ? 0 : v < 75 ? 1 : v < 90 ? 2 : 3;
        }

        public static string Text
        {
            get
            {
                string t = Loc.T(Names[State]);
                if (Gece.IsNight && State == 0) t = Loc.T("Açık gece");
                return t;
            }
        }

        void Start()
        {
            GameObject go = new GameObject("yagmur");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule mm = ps.main;
            mm.duration = 1f; mm.loop = true; mm.startLifetime = 0.9f; mm.startSpeed = 0f;
            mm.startSize3D = true; mm.startSizeX = 0.03f; mm.startSizeY = 0.9f; mm.startSizeZ = 0.03f;
            mm.startColor = new Color(0.75f, 0.8f, 0.9f, 0.45f);
            mm.maxParticles = 1800; mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.gravityModifier = 0f;
            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f); vel.y = new ParticleSystem.MinMaxCurve(-22f); vel.z = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36f, 1f, 36f);
            ParticleSystem.EmissionModule em = ps.emission; em.rateOverTime = 0f;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.02f; r.lengthScale = 1f;
            r.sharedMaterial = Mats.Fade(new Color(0.8f, 0.85f, 0.95f, 0.35f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            // yagmur sesi: yumusatilmis gurultu
            int sr = 22050;
            float[] d = new float[sr * 2];
            System.Random rnd = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { float n = (float)rnd.NextDouble() * 2f - 1f; lp += (n - lp) * 0.25f; d[i] = lp * 0.6f; }
            AudioClip c = AudioClip.Create("yagmur", d.Length, 1, sr, false);
            c.SetData(d, 0);
            rainSnd = go.AddComponent<AudioSource>();
            rainSnd.clip = c; rainSnd.loop = true; rainSnd.volume = 0f; rainSnd.spatialBlend = 0f;
            rainSnd.Play();
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            State = forceState >= 0 ? forceState : StateAt(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            float dt = Time.unscaledDeltaTime * (forceState >= 0 ? 2f : 0.05f);   // ~20 sn'de gecis
            Rain = Mathf.MoveTowards(Rain, State == 2 ? 1f : 0f, dt);
            Fog = Mathf.MoveTowards(Fog, State == 3 ? 1f : 0f, dt);
            Cloud = Mathf.MoveTowards(Cloud, State == 1 ? 0.6f : State == 2 ? 1f : State == 3 ? 0.7f : 0f, dt);
            // sis mesafesi: kalite ayarinin degerini taban al
            if (baseEnd < 0f || Mathf.Abs(RenderSettings.fogEndDistance - lastEnd) > 0.5f) { baseStart = RenderSettings.fogStartDistance; baseEnd = RenderSettings.fogEndDistance; }
            float k = Mathf.Lerp(1f, 0.7f, Rain) * Mathf.Lerp(1f, 0.3f, Fog);
            lastStart = baseStart * Mathf.Lerp(1f, 0.15f, Fog) * Mathf.Lerp(1f, 0.6f, Rain);
            lastEnd = baseEnd * k;
            RenderSettings.fogStartDistance = lastStart;
            RenderSettings.fogEndDistance = lastEnd;
            if (g.cam != null && ps != null)
            {
                ps.transform.position = g.cam.transform.position + Vector3.up * 14f + g.cam.transform.forward * 8f;
                ParticleSystem.EmissionModule em = ps.emission;
                bool covered = g.cam.transform.position.y < 13f && Mathf.Abs(g.cam.transform.position.x - City.GarageC.x) < 28f && Mathf.Abs(g.cam.transform.position.z - City.GarageC.z) < 28f;
                em.rateOverTime = covered ? 0f : Rain * (Game.QualityLevel() == 0 ? 600f : 1400f);
            }
            if (rainSnd != null) rainSnd.volume = Rain * 0.35f * (g.state == GameState.Title ? 0.3f : 1f);
        }
    }
}
