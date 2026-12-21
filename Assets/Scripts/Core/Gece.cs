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
        float baseExposure = -1f;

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
            glow = Mats.EmitUnique(new Color(1f, 0.85f, 0.55f), 0f);
            Mesh m = Prims.LowSphere();
            foreach (Transform l in lamps)
            {
                GameObject g = new GameObject("lamba_isik");
                g.transform.SetParent(l, false);
                g.transform.localPosition = new Vector3(0f, 6.05f, 2.2f);
                g.transform.localScale = new Vector3(0.55f, 0.25f, 0.7f);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = glow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.layer = City.LayerFurn;
            }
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
            sun.intensity = Mathf.Lerp(0.22f, 1.45f, Day) * Mathf.Lerp(1f, 0.55f, wx);
            sun.shadowStrength = Mathf.Lerp(0.35f, 0.8f, Day) * Mathf.Lerp(1f, 0.4f, wx);
            float amb = Mathf.Lerp(0.28f, 1f, Day) * Mathf.Lerp(1f, 0.8f, wx);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.2f, 0.25f, 0.42f), Color.Lerp(new Color(0.66f, 0.75f, 0.9f), new Color(0.6f, 0.62f, 0.66f), wx), Day) * Mathf.Max(amb, 0.55f);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.16f, 0.18f, 0.28f), new Color(0.62f, 0.64f, 0.66f), Day) * Mathf.Max(amb, 0.55f);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.1f, 0.1f, 0.13f), new Color(0.36f, 0.34f, 0.31f), Day);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.3f, 1f, Day);
            Color fog = Color.Lerp(new Color(0.08f, 0.1f, 0.18f), Color.Lerp(new Color(0.68f, 0.77f, 0.89f), new Color(0.95f, 0.65f, 0.45f), dusk * 0.6f), Day);
            fog = Color.Lerp(fog, new Color(0.6f, 0.63f, 0.66f) * Mathf.Max(0.3f, Day), wx * 0.7f);
            RenderSettings.fogColor = fog;
            if (g.cam != null && g.cam.clearFlags == CameraClearFlags.SolidColor) g.cam.backgroundColor = fog;
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_Exposure"))
            {
                if (baseExposure < 0f) baseExposure = sky.GetFloat("_Exposure");
                sky.SetFloat("_Exposure", baseExposure * Mathf.Lerp(0.12f, 1f, Day) * Mathf.Lerp(1f, 0.7f, wx));
            }
            // sokak lambalari
            if (glow != null)
            {
                float on = Mathf.Clamp01((0.55f - Day) * 4f);
                glow.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.5f) * (on * 2.2f));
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
