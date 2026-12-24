using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Gece-gunduz dongusu: oyun saati gercek saate (UTC) bagli, 1 gercek saniye = 1 oyun dakikasi (gun 24 dakika).
    /// Herkes ayni saati gorur, online'da ayrica esitlemeye gerek yok. Gunes doner, isik/ortam/sis rengi degisir,
    /// gece sokak lambalari ve oyuncunun far isigi yanar.
    /// </summary>
    public class Gece : MonoBehaviour
    {
        public static Gece I;
        public static float Day = 1f;        // 1 gunduz, 0 gece
        Light sun;
        Material glow;
        Light head;
        Vehicle headCar;
        bool lampsBuilt;

        public static int forceMin = -1;   // test turu icin
        public static int Minutes
        {
            get
            {
                if (forceMin >= 0) return forceMin;
                if (Ayarlar.alwaysDay) return 13 * 60;
                long s = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                return (int)((s + 9 * 60) % 1440);   // acilista sabah olmasin diye kucuk kayma
            }
        }

        public static bool IsNight { get { return Day < 0.35f; } }

        void Awake() { I = this; }

        void BuildLampGlows()
        {
            lampsBuilt = true;
            if (City.I == null) return;
            Transform lamps = City.I.transform.Find("lambalar");
            if (lamps == null) return;
            // hepsi tek mesh, tek cizim: ampul halesi + yere dusen isik halkasi (eskiden lamba basina ayri nesneydi)
            glow = Goruntu.IsikMalzemesi();
            if (glow == null) return;
            List<Vector3> V = new List<Vector3>();
            List<Vector2> U = new List<Vector2>(), E = new List<Vector2>();
            List<Color> C = new List<Color>();
            Color sari = new Color(1f, 0.78f, 0.46f), yer = new Color(1f, 0.62f, 0.3f);
            foreach (Transform l in lamps)
            {
                MeshFilter mf = l.GetComponent<MeshFilter>();
                bool model = mf != null && mf.sharedMesh != null && mf.sharedMesh.bounds.max.y > 7f;
                Vector3 h = l.TransformPoint(model ? new Vector3(0f, 6.62f, 2.5f) : new Vector3(0f, 6.1f, 2.2f));
                lambaIdx[l] = V.Count;
                Goruntu.Hale(V, U, E, C, h, 0.5f, 1.5f, new Color(1f, 0.93f, 0.8f));
                Goruntu.Hale(V, U, E, C, h, 2.1f, 0.42f, sari);
                float r = 9.5f;
                Vector3 y = new Vector3(h.x, l.position.y + 0.03f, h.z);
                int b = V.Count;
                Goruntu.Hale(V, U, E, C, y, 0f, 0.30f, yer);
                V[b] = y + new Vector3(-r, 0f, -r); V[b + 1] = y + new Vector3(r, 0f, -r); V[b + 2] = y + new Vector3(r, 0f, r); V[b + 3] = y + new Vector3(-r, 0f, r);
            }
            if (V.Count == 0) { glow = null; return; }
            lambaMesh = new Mesh();
            lambaMesh.name = "lamba_isiklari";
            lambaMesh.SetVertices(V); lambaMesh.SetUVs(0, U); lambaMesh.SetUVs(1, E); lambaMesh.SetColors(C);
            lambaMesh.SetTriangles(Goruntu.Ucgenler(V.Count / 4), 0);
            Bounds bb = lambaMesh.bounds; bb.Expand(6f); lambaMesh.bounds = bb;
            lambaV = V;
            GameObject g = new GameObject("lamba_isiklari");
            g.AddComponent<MeshFilter>().sharedMesh = lambaMesh;
            lambaR = g.AddComponent<MeshRenderer>();
            lambaR.sharedMaterial = glow;
            lambaR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lambaR.receiveShadows = false;
            lambaR.enabled = false;
        }

        Mesh lambaMesh;
        MeshRenderer lambaR;
        List<Vector3> lambaV;
        readonly Dictionary<Transform, int> lambaIdx = new Dictionary<Transform, int>();

        /// <summary>Araba carpip lambayi devirince isigi da soner.</summary>
        public void LambaSondur(Transform l)
        {
            int b;
            if (lambaMesh == null || l == null || !lambaIdx.TryGetValue(l, out b)) return;
            for (int k = 0; k < 12; k++) lambaV[b + k] = new Vector3(0f, -500f, 0f);
            Bounds bb = lambaMesh.bounds;
            lambaMesh.SetVertices(lambaV);
            lambaMesh.bounds = bb;
            lambaIdx.Remove(l);
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            if (!lampsBuilt) BuildLampGlows();
            if (sun == null) { sun = RenderSettings.sun; if (sun == null) return; }
            float m = Minutes;
            // gunes yuksekligi: 06:00 dogar, 12:00 tepe, 18:00 batar
            float elev = Mathf.Sin((m - 360f) / 720f * Mathf.PI);
            float day = Mathf.Clamp01(elev * 3f + 0.25f);
            Day = Mathf.Lerp(Day, day, Time.unscaledDeltaTime * 2f);
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(elev) * 4f);   // gun dogumu / batimi
            float wx = Hava.Cloud;                                    // 0 acik, 1 kapali
            float az = -38f + (m / 1440f) * 360f;
            float sunElev = elev > 0f ? Mathf.Lerp(8f, 65f, elev) : 35f;   // gece: ay isigi
            sun.transform.rotation = Quaternion.Euler(sunElev, az, 0f);
            Color dayC = new Color(1f, 0.93f, 0.82f), duskC = new Color(1f, 0.55f, 0.3f), nightC = new Color(0.45f, 0.55f, 0.85f);
            Color sc = elev > 0f ? Color.Lerp(dayC, duskC, dusk) : nightC;
            sun.color = sc;
            sun.intensity = Mathf.Lerp(0.24f, 1.85f, Day) * Mathf.Lerp(1f, 0.55f, wx);
            sun.shadowStrength = Mathf.Lerp(0.35f, 0.8f, Day) * Mathf.Lerp(1f, 0.4f, wx);
            float amb = Mathf.Lerp(0.28f, 1f, Day) * Mathf.Lerp(1f, 0.8f, wx);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.2f, 0.25f, 0.42f), Color.Lerp(new Color(0.56f, 0.68f, 0.9f), new Color(0.6f, 0.62f, 0.66f), wx), Day) * Mathf.Max(amb, 0.55f);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.16f, 0.18f, 0.28f), new Color(0.55f, 0.57f, 0.6f), Day) * Mathf.Max(amb, 0.55f);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.1f, 0.1f, 0.13f), new Color(0.36f, 0.34f, 0.31f), Day);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.3f, 1f, Day);
            Color fog = Color.Lerp(new Color(0.08f, 0.1f, 0.18f), Color.Lerp(new Color(0.68f, 0.77f, 0.89f), new Color(0.95f, 0.65f, 0.45f), dusk * 0.6f), Day);
            fog = Color.Lerp(fog, new Color(0.6f, 0.63f, 0.66f) * Mathf.Max(0.3f, Day), wx * 0.7f);
            RenderSettings.fogColor = fog;
            if (g.cam != null && g.cam.clearFlags == CameraClearFlags.SolidColor) g.cam.backgroundColor = fog;
            Goruntu.Gun(sun, Day, dusk, wx, elev > 0f);
            // sokak lambalari
            if (glow != null)
            {
                float on = Mathf.Clamp01((0.55f - Day) * 4f);
                glow.SetFloat("_Guc", on);
                if (lambaR != null && lambaR.enabled != on > 0.01f) lambaR.enabled = on > 0.01f;
            }
            g.SetNightExposure(Day);
            Headlights(g);
        }

        /// <summary>Gece oyuncunun arabasinda far (tek isik kaynagi, golgesiz).</summary>
        void Headlights(Game g)
        {
            bool want = Day < 0.5f && g.inCar && g.car != null;
            if (head == null)
            {
                GameObject h = new GameObject("far");
                head = h.AddComponent<Light>();
                head.type = LightType.Spot;
                head.range = 85f; head.spotAngle = 78f; head.intensity = 3.4f;
                head.color = new Color(1f, 0.95f, 0.85f);
                head.shadows = LightShadows.None;
                head.renderMode = LightRenderMode.ForcePixel;
            }
            head.enabled = want;
            if (!want) return;
            if (headCar != g.car)
            {
                headCar = g.car;
                head.transform.SetParent(g.car.transform, false);
                head.transform.localPosition = new Vector3(0f, 0.8f, g.car.length * 0.5f);
                head.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            }
        }
    }
}
