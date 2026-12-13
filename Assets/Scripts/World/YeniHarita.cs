using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// 30 yeni harita ozelligi: benzinlik, hiz kamerasi, rampa, jeton, duraklar, simgeler, sprint rotalari...
    /// Hepsi oyun ilk acildiginda bos ve duz yerlere bir kez kurulur; sabit parcalar tek seferde birlestirilir (az cizim cagrisi).
    /// </summary>
    public class YeniHarita : MonoBehaviour
    {
        public static YeniHarita I;

        public static readonly string[] Names =
        {
            "Benzin istasyonları", "Hız kameraları", "Seyir terasları", "Atlama rampaları", "Ceyo jetonları",
            "Drift pisti", "Ceyo anıtı", "Rüzgar türbinleri", "Deniz feneri", "Helikopter pisti",
            "Kamp alanı", "Otobüs durakları", "Simit tezgâhları", "Dublör halkaları", "Sprint rotaları",
            "Ortalama hız bölgesi", "Günlük zula", "Plaj voleybolu", "Dönme dolap", "Radyo kulesi",
            "Reklam panoları", "Piknik alanları", "Dev CEYO harfleri", "Uçak enkazı", "Hazine avı",
            "Simge turu", "Mega rampa", "Off-road parkuru", "Gece pazarı (piyango)", "Keşif yüzdesi",
        };

        public enum K { Benzin, Kamera, Teras, Rampa, Jeton, Drift, Anit, Turbin, Fener, Heli, Kamp, Durak, Simit, Halka, Sprint, OrtHiz, Zula, Voleybol, Dolap, Kule, Pano, Piknik, Harf, Ucak, Hazine, Tur, MegaRampa, Offroad, Pazar, Kesif }

        public class Poi
        {
            public K kind;
            public string name;
            public Vector3 pos;
            public float yaw, radius = 8f;
            public int idx;
            public bool landmark;
            public GameObject go;
            public float cd;
        }

        public readonly List<Poi> pois = new List<Poi>();
        public bool built;
        Transform root, moving;
        readonly List<Transform> spin = new List<Transform>();
        readonly List<Vector3> spinAxis = new List<Vector3>();
        readonly List<float> spinSpeed = new List<float>();
        readonly List<Renderer> blink = new List<Renderer>();
        Material blinkOn, blinkOff;
        System.Random rnd = new System.Random(4242);

        void Awake() { I = this; }

        // ---------------------------------------------------------------- yerlesim
        static readonly Vector3[] Anchors =
        {
            new Vector3(-470f, 0f, 48f), new Vector3(-470f, 0f, -112f), new Vector3(150f, 0f, -470f), new Vector3(-95f, 0f, -470f), new Vector3(62f, 0f, 455f),
            new Vector3(1120f, 0f, -440f), new Vector3(1010f, 0f, 71f), new Vector3(468f, 0f, 70f), new Vector3(-905f, 0f, 120f),
            new Vector3(880f, 0f, 880f), new Vector3(-880f, 0f, 880f), new Vector3(880f, 0f, -880f), new Vector3(-880f, 0f, -880f),
            new Vector3(0f, 0f, 1000f), new Vector3(0f, 0f, -1000f), new Vector3(-1050f, 0f, 0f), new Vector3(700f, 0f, 0f),
            new Vector3(300f, 0f, 300f), new Vector3(-300f, 0f, 300f), new Vector3(300f, 0f, -300f), new Vector3(-300f, 0f, -300f),
        };
        int anchorRot;

        bool OnRoad(Vector3 p, float margin)
        {
            Vector3 rp, dir; float hw;
            if (!Roads.Nearest(p, 40f, out rp, out dir, out hw)) return false;
            return Util.FlatDist(p, rp) < hw + margin;
        }

        /// <summary>Duz, bos, yol disi bir yer arar. Bulamazsa false.</summary>
        bool FindSpot(Vector3 anchor, float r0, float r1, Vector3 size, bool nearRoad, out Vector3 spot)
        {
            spot = anchor;
            Vector3 half = size * 0.5f + new Vector3(0.6f, 0f, 0.6f);
            for (int t = 0; t < 260; t++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Lerp(r0, r1, (float)rnd.NextDouble());
                Vector3 q = anchor + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                if (Mathf.Abs(q.x) > 2250f || Mathf.Abs(q.z) > 1340f) continue;
                RaycastHit h;
                if (!Physics.Raycast(q + Vector3.up * 400f, Vector3.down, out h, 520f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (h.rigidbody != null || h.normal.y < 0.97f || h.point.y < -0.2f || h.point.y > 90f) continue;
                Vector3 p = h.point;
                // dort kosede de zemin ayni yukseklikte olmali (yamac / kenar degil)
                bool flat = true;
                for (int c = 0; c < 4 && flat; c++)
                {
                    Vector3 cq = p + new Vector3((c % 2 == 0 ? -1 : 1) * half.x, 0f, (c < 2 ? -1 : 1) * half.z);
                    RaycastHit h2;
                    if (!Physics.Raycast(cq + Vector3.up * 30f, Vector3.down, out h2, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(h2.point.y - p.y) > 0.35f) flat = false;
                }
                if (!flat) continue;
                bool road = OnRoad(p, Mathf.Max(half.x, half.z) + 1.5f);
                if (road) continue;
                if (nearRoad && !OnRoad(p, Mathf.Max(half.x, half.z) + 14f)) continue;
                if (Physics.CheckBox(p + Vector3.up * (half.y + 0.35f), new Vector3(half.x, Mathf.Max(0.2f, half.y), half.z), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                bool clash = false;
                foreach (Poi o in pois) if (Util.FlatDist(o.pos, p) < Mathf.Max(half.x, half.z) + o.radius + 4f) { clash = true; break; }
                if (clash) continue;
                spot = p;
                return true;
            }
            return false;
        }

        Vector3 NextAnchor() { Vector3 a = Anchors[anchorRot % Anchors.Length]; anchorRot += 7; return a; }

        Poi Add(K k, string name, Vector3 size, float radius, bool nearRoad = false, Vector3? anchor = null, float r0 = 20f, float r1 = 180f, bool landmark = false)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                Vector3 a = anchor.HasValue && tries < 3 ? anchor.Value : NextAnchor();
                Vector3 p;
                if (!FindSpot(a, r0, r1 + tries * 40f, size, nearRoad, out p)) continue;
                Poi o = new Poi { kind = k, name = name, pos = p, radius = radius, yaw = (float)rnd.NextDouble() * 360f, landmark = landmark };
                GameObject go = new GameObject("poi_" + name);
                go.transform.SetParent(root, false);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(0f, o.yaw, 0f);
                o.go = go;
                o.idx = pois.Count;
                pois.Add(o);
                return o;
            }
            return null;
        }

        GameObject P(Poi o, PrimitiveType t, Vector3 lp, Vector3 sc, Color c, bool col = false, float emit = 0f)
        {
            Material m = emit > 0f ? Mats.Emit(c, emit) : Mats.Color(c);
            GameObject g = Prims.Part(t, o.go.transform, lp, sc, m, col);
            return g;
        }

        // ---------------------------------------------------------------- kurulum
        public void Build()
        {
            if (built) return;
            built = true;
            root = new GameObject("yeni_harita").transform;
            moving = new GameObject("yeni_harita_hareketli").transform;
            blinkOn = Mats.Emit(new Color(1f, 0.15f, 0.1f), 3f); blinkOff = Mats.Color(new Color(0.3f, 0.05f, 0.05f));
            Color white = new Color(0.92f, 0.92f, 0.92f), dark = new Color(0.15f, 0.15f, 0.17f), red = new Color(0.85f, 0.15f, 0.12f), yel = new Color(1f, 0.8f, 0.15f), blue = new Color(0.15f, 0.4f, 0.9f), green = new Color(0.2f, 0.65f, 0.3f), wood = new Color(0.45f, 0.3f, 0.18f);

            // 1 benzinlik (4)
            for (int i = 0; i < 4; i++)
            {
                Poi o = Add(K.Benzin, Loc.T("Benzinlik") + " " + (i + 1), new Vector3(14f, 6f, 10f), 9f, true);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 5.2f, 0), new Vector3(14f, 0.5f, 9f), white, true);
                for (int c = 0; c < 4; c++) P(o, PrimitiveType.Cube, new Vector3((c % 2 == 0 ? -6f : 6f), 2.6f, (c < 2 ? -4f : 4f)), new Vector3(0.4f, 5.2f, 0.4f), white, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 5.6f, -4.5f), new Vector3(14f, 0.6f, 0.2f), red, false, 1.2f);
                for (int c = 0; c < 2; c++) P(o, PrimitiveType.Cube, new Vector3(c == 0 ? -2.5f : 2.5f, 0.8f, 0), new Vector3(0.8f, 1.6f, 0.6f), red, true);
            }
            // 2 hiz kameralari (6) — yol kenarinda
            for (int i = 0; i < 6; i++)
            {
                Poi o = Add(K.Kamera, Loc.T("Hız kamerası") + " " + (i + 1), new Vector3(1f, 4f, 1f), 14f, true, null, 10f, 300f);
                if (o == null) continue;
                P(o, PrimitiveType.Cylinder, new Vector3(0, 2f, 0), new Vector3(0.18f, 2f, 0.18f), dark);
                P(o, PrimitiveType.Cube, new Vector3(0, 4.2f, 0), new Vector3(0.6f, 0.5f, 0.9f), yel);
                P(o, PrimitiveType.Cube, new Vector3(0, 4.2f, 0.47f), new Vector3(0.3f, 0.3f, 0.05f), dark, false, 0f);
            }
            // 3 seyir terasi (3)
            for (int i = 0; i < 3; i++)
            {
                Poi o = Add(K.Teras, Loc.T("Seyir terası") + " " + (i + 1), new Vector3(8f, 4f, 8f), 6f, false, null, 30f, 260f, true);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 1.5f, 0), new Vector3(7f, 0.3f, 7f), wood, true);
                for (int c = 0; c < 4; c++) P(o, PrimitiveType.Cube, new Vector3((c % 2 == 0 ? -3.2f : 3.2f), 0.75f, (c < 2 ? -3.2f : 3.2f)), new Vector3(0.3f, 1.5f, 0.3f), wood, true);
                GameObject st = P(o, PrimitiveType.Cube, new Vector3(0, 0.75f, -4.6f), new Vector3(2f, 0.2f, 3.4f), wood, true);
                st.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
                P(o, PrimitiveType.Cube, new Vector3(0, 2.2f, 3.4f), new Vector3(7f, 1.2f, 0.15f), wood);
            }
            // 4 atlama rampalari (6)
            for (int i = 0; i < 6; i++)
            {
                Poi o = Add(K.Rampa, Loc.T("Rampa") + " " + (i + 1), new Vector3(6f, 2f, 12f), 8f, false, null, 30f, 260f);
                if (o == null) continue;
                GameObject r = P(o, PrimitiveType.Cube, new Vector3(0, 1f, 0), new Vector3(5f, 0.4f, 11f), new Color(0.55f, 0.55f, 0.6f), true);
                r.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
                P(o, PrimitiveType.Cube, new Vector3(-2.6f, 1.2f, 0), new Vector3(0.2f, 0.3f, 11f), yel);
                P(o, PrimitiveType.Cube, new Vector3(2.6f, 1.2f, 0), new Vector3(0.2f, 0.3f, 11f), yel);
            }
            // 5 ceyo jetonlari (20) — hareketli (doner)
            for (int i = 0; i < 20; i++)
            {
                Poi o = Add(K.Jeton, Loc.T("Ceyo jetonu") + " " + (i + 1), new Vector3(2f, 2f, 2f), 2.5f, false, null, 10f, 300f);
                if (o == null) continue;
                bool got = PlayerPrefs.GetInt("y_jeton_" + i, 0) == 1;
                GameObject c = Prims.Part(PrimitiveType.Cylinder, moving, o.pos + Vector3.up * 1.4f, new Vector3(1.1f, 0.08f, 1.1f), Mats.Emit(yel, 2f));
                c.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                c.SetActive(!got);
                o.go = c; o.idx = i;
                AddSpin(c.transform, Vector3.up, 120f);
            }
            // 6 drift pisti
            {
                Poi o = Add(K.Drift, Loc.T("Drift pisti"), new Vector3(60f, 1f, 60f), 32f, false, null, 60f, 400f, true);
                if (o != null)
                {
                    P(o, PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(58f, 0.02f, 58f), new Color(0.2f, 0.2f, 0.22f));
                    for (int c = 0; c < 16; c++) { float a = c * Mathf.PI / 8f; P(o, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 27f, 0.4f, Mathf.Sin(a) * 27f), new Vector3(0.5f, 0.4f, 0.5f), c % 2 == 0 ? red : white); }
                    for (int c = 0; c < 4; c++) { float a = c * Mathf.PI / 2f + 0.4f; P(o, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 9f, 0.4f, Mathf.Sin(a) * 9f), new Vector3(0.5f, 0.4f, 0.5f), yel); }
                }
            }
            // 7 ceyo aniti
            {
                Poi o = Add(K.Anit, Loc.T("Ceyo anıtı"), new Vector3(8f, 12f, 8f), 7f, false, new Vector3(300f, 0f, 300f), 0f, 250f, true);
                if (o != null)
                {
                    P(o, PrimitiveType.Cube, new Vector3(0, 0.6f, 0), new Vector3(6f, 1.2f, 6f), new Color(0.7f, 0.7f, 0.72f), true);
                    P(o, PrimitiveType.Cube, new Vector3(0, 4f, 0), new Vector3(2.2f, 5.6f, 2.2f), new Color(0.75f, 0.6f, 0.2f), true);
                    GameObject s = P(o, PrimitiveType.Cube, new Vector3(0, 8.4f, 0), new Vector3(2.4f, 2.4f, 2.4f), new Color(0.9f, 0.75f, 0.25f), false, 0.6f);
                    s.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                }
            }
            // 8 ruzgar turbinleri (3)
            for (int i = 0; i < 3; i++)
            {
                Poi o = Add(K.Turbin, Loc.T("Rüzgar türbini") + " " + (i + 1), new Vector3(6f, 30f, 6f), 6f, false, new Vector3(-880f, 0f, -880f), 0f, 300f, i == 0);
                if (o == null) continue;
                P(o, PrimitiveType.Cylinder, new Vector3(0, 13f, 0), new Vector3(1.1f, 13f, 1.1f), white, true);
                Transform hub = new GameObject("rotor").transform; hub.SetParent(moving, false);
                hub.position = o.pos + Vector3.up * 26f + o.go.transform.forward * 0.9f;
                hub.rotation = o.go.transform.rotation;
                for (int b = 0; b < 3; b++)
                {
                    GameObject bl = Prims.Part(PrimitiveType.Cube, hub, Vector3.zero, new Vector3(0.6f, 9f, 0.15f), Mats.Color(white));
                    bl.transform.localRotation = Quaternion.Euler(0, 0, b * 120f);
                    bl.transform.localPosition = bl.transform.localRotation * new Vector3(0, 4.5f, 0);
                }
                AddSpin(hub, Vector3.forward, 40f + i * 7f);
            }
            // 9 deniz feneri (sahilde)
            {
                Poi o = Add(K.Fener, Loc.T("Deniz feneri"), new Vector3(6f, 22f, 6f), 6f, false, new Vector3(1120f, 0f, -440f), 0f, 220f, true);
                if (o != null)
                {
                    for (int s = 0; s < 4; s++) P(o, PrimitiveType.Cylinder, new Vector3(0, 2.5f + s * 5f, 0), new Vector3(3.2f - s * 0.3f, 2.5f, 3.2f - s * 0.3f), s % 2 == 0 ? white : red, true);
                    Transform lamp = new GameObject("fener_isik").transform; lamp.SetParent(moving, false); lamp.position = o.pos + Vector3.up * 21.5f;
                    GameObject beam = Prims.Part(PrimitiveType.Cube, lamp, new Vector3(0, 0, 6f), new Vector3(0.8f, 0.8f, 12f), Mats.Emit(new Color(1f, 0.95f, 0.6f), 2.5f));
                    beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    AddSpin(lamp, Vector3.up, 45f);
                }
            }
            // 10 helikopter pisti
            {
                Poi o = Add(K.Heli, Loc.T("Helikopter pisti"), new Vector3(20f, 1f, 20f), 10f, false, null, 20f, 260f, true);
                if (o != null)
                {
                    P(o, PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0), new Vector3(18f, 0.03f, 18f), new Color(0.25f, 0.25f, 0.28f));
                    P(o, PrimitiveType.Cube, new Vector3(-2.5f, 0.08f, 0), new Vector3(0.8f, 0.02f, 7f), white);
                    P(o, PrimitiveType.Cube, new Vector3(2.5f, 0.08f, 0), new Vector3(0.8f, 0.02f, 7f), white);
                    P(o, PrimitiveType.Cube, new Vector3(0, 0.08f, 0), new Vector3(5f, 0.02f, 0.8f), white);
                    for (int c = 0; c < 8; c++) { float a = c * Mathf.PI / 4f; P(o, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 8.6f, 0.15f, Mathf.Sin(a) * 8.6f), new Vector3(0.3f, 0.2f, 0.3f), yel, false, 2f); }
                }
            }
            // 11 kamp alani
            {
                Poi o = Add(K.Kamp, Loc.T("Kamp alanı"), new Vector3(10f, 3f, 10f), 6f, false, new Vector3(-880f, 0f, 880f), 0f, 300f, true);
                if (o != null)
                {
                    P(o, PrimitiveType.Cylinder, new Vector3(0, 0.15f, 0), new Vector3(1.6f, 0.15f, 1.6f), dark);
                    P(o, PrimitiveType.Cube, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.6f, 0.6f), new Color(1f, 0.45f, 0.1f), false, 3f);
                    for (int c = 0; c < 3; c++) { float a = c * 2.1f; GameObject lg = P(o, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 2.6f, 0.25f, Mathf.Sin(a) * 2.6f), new Vector3(0.45f, 1f, 0.45f), wood); lg.transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 90f); }
                    GameObject tent = P(o, PrimitiveType.Cube, new Vector3(3.5f, 0.9f, 3f), new Vector3(2.4f, 2.4f, 3f), green, true);
                    tent.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                }
            }
            // 12 otobus duraklari (5)
            for (int i = 0; i < 5; i++)
            {
                Poi o = Add(K.Durak, Loc.T("Otobüs durağı") + " " + (char)('A' + i), new Vector3(5f, 3f, 2.5f), 4f, true, Anchors[(i * 4) % Anchors.Length], 0f, 200f);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 2.6f, 0), new Vector3(4.6f, 0.15f, 2.2f), blue, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 1.3f, 1f), new Vector3(4.6f, 2.6f, 0.1f), new Color(0.6f, 0.8f, 0.95f), true);
                P(o, PrimitiveType.Cube, new Vector3(0, 0.45f, 0.6f), new Vector3(3.4f, 0.12f, 0.6f), wood);
                P(o, PrimitiveType.Cylinder, new Vector3(2.8f, 1.5f, -0.6f), new Vector3(0.1f, 1.5f, 0.1f), dark);
                P(o, PrimitiveType.Cube, new Vector3(2.8f, 3f, -0.6f), new Vector3(0.7f, 0.7f, 0.06f), blue, false, 1f);
            }
            // 13 simit tezgahlari (3)
            for (int i = 0; i < 3; i++)
            {
                Poi o = Add(K.Simit, Loc.T("Simit tezgâhı") + " " + (i + 1), new Vector3(3f, 3f, 2f), 3.5f, true, null, 0f, 220f);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 0.6f, 0), new Vector3(2.2f, 1.2f, 1.2f), red, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 1.35f, 0), new Vector3(2f, 0.3f, 1f), new Color(0.8f, 0.6f, 0.3f));
                P(o, PrimitiveType.Cube, new Vector3(0, 2.4f, 0), new Vector3(2.6f, 0.1f, 1.6f), white);
                for (int c = 0; c < 2; c++) P(o, PrimitiveType.Cylinder, new Vector3(c == 0 ? -1.2f : 1.2f, 1.9f, 0.6f), new Vector3(0.06f, 0.5f, 0.06f), dark);
            }
            // 14 dubluor halkalari (4)
            for (int i = 0; i < 4; i++)
            {
                Poi o = Add(K.Halka, Loc.T("Dublör halkası") + " " + (i + 1), new Vector3(10f, 12f, 4f), 5f, false, null, 30f, 300f);
                if (o == null) continue;
                for (int s = 0; s < 16; s++)
                {
                    float a = s * Mathf.PI / 8f;
                    GameObject seg = P(o, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 4.5f, 6.5f + Mathf.Sin(a) * 4.5f, 0), new Vector3(1.9f, 0.45f, 0.45f), new Color(1f, 0.4f, 0.1f), false, 1.4f);
                    seg.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
                }
                GameObject r = P(o, PrimitiveType.Cube, new Vector3(0, 1.1f, -10f), new Vector3(5f, 0.4f, 12f), new Color(0.55f, 0.55f, 0.6f), true);
                r.transform.localRotation = Quaternion.Euler(-14f, 0, 0);
            }
            // 15 sprint rotalari (3 baslangic)
            for (int i = 0; i < 3; i++)
            {
                Poi o = Add(K.Sprint, Loc.T("Sprint") + " " + (i + 1), new Vector3(4f, 4f, 4f), 6f, true, Anchors[i * 5], 0f, 160f);
                if (o == null) continue;
                P(o, PrimitiveType.Cylinder, new Vector3(-1.5f, 2f, 0), new Vector3(0.12f, 2f, 0.12f), dark);
                P(o, PrimitiveType.Cube, new Vector3(-0.8f, 3.5f, 0), new Vector3(1.4f, 0.9f, 0.05f), green, false, 1f);
            }
            // 16 ortalama hiz bolgesi (giris + cikis kamerasi)
            for (int i = 0; i < 2; i++)
            {
                Poi o = Add(K.OrtHiz, i == 0 ? Loc.T("Ortalama hız bölgesi (giriş)") : Loc.T("Ortalama hız bölgesi (çıkış)"), new Vector3(1f, 5f, 1f), 14f, true, i == 0 ? new Vector3(700f, 0f, 0f) : new Vector3(880f, 0f, 880f), 0f, 260f);
                if (o == null) continue;
                P(o, PrimitiveType.Cylinder, new Vector3(0, 2.5f, 0), new Vector3(0.2f, 2.5f, 0.2f), dark);
                P(o, PrimitiveType.Cube, new Vector3(0, 5.1f, 0), new Vector3(1.6f, 0.5f, 0.6f), blue, false, 1f);
            }
            // 17 gunluk zula (6 aday)
            for (int i = 0; i < 6; i++)
            {
                Poi o = Add(K.Zula, Loc.T("Zula") + " " + (i + 1), new Vector3(1.5f, 1.2f, 1.2f), 2.5f, false, null, 20f, 300f);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 0.8f), wood, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 0.95f, 0), new Vector3(1.25f, 0.12f, 0.85f), yel);
            }
            // 18 plaj voleybolu
            {
                Poi o = Add(K.Voleybol, Loc.T("Plaj voleybolu"), new Vector3(16f, 3f, 9f), 8f, false, new Vector3(1120f, 0f, -440f), 0f, 260f, true);
                if (o != null)
                {
                    P(o, PrimitiveType.Cylinder, new Vector3(0, 1.3f, -4f), new Vector3(0.12f, 1.3f, 0.12f), white);
                    P(o, PrimitiveType.Cylinder, new Vector3(0, 1.3f, 4f), new Vector3(0.12f, 1.3f, 0.12f), white);
                    P(o, PrimitiveType.Cube, new Vector3(0, 2.2f, 0), new Vector3(0.05f, 0.8f, 8f), white);
                    P(o, PrimitiveType.Sphere, new Vector3(3f, 0.2f, 1f), new Vector3(0.4f, 0.4f, 0.4f), yel);
                    for (int c = 0; c < 4; c++) P(o, PrimitiveType.Cube, new Vector3(c < 2 ? -7.5f : 7.5f, 0.05f, c % 2 == 0 ? -4.2f : 4.2f), new Vector3(0.3f, 0.05f, 0.3f), blue);
                }
            }
            // 19 donme dolap (hareketli)
            {
                Poi o = Add(K.Dolap, Loc.T("Dönme dolap"), new Vector3(8f, 28f, 26f), 10f, false, new Vector3(1120f, 0f, -440f), 0f, 300f, true);
                if (o != null)
                {
                    GameObject l1 = P(o, PrimitiveType.Cube, new Vector3(-1.5f, 7f, -3f), new Vector3(0.6f, 15f, 0.6f), white, true); l1.transform.localRotation = Quaternion.Euler(-20f, 0, 0);
                    GameObject l2 = P(o, PrimitiveType.Cube, new Vector3(-1.5f, 7f, 3f), new Vector3(0.6f, 15f, 0.6f), white, true); l2.transform.localRotation = Quaternion.Euler(20f, 0, 0);
                    Transform wheel = new GameObject("dolap").transform; wheel.SetParent(moving, false);
                    wheel.position = o.pos + Vector3.up * 14f; wheel.rotation = o.go.transform.rotation;
                    for (int s = 0; s < 12; s++)
                    {
                        float a = s * Mathf.PI / 6f;
                        GameObject sp = Prims.Part(PrimitiveType.Cube, wheel, new Vector3(0, Mathf.Sin(a) * 6f, Mathf.Cos(a) * 6f), new Vector3(0.25f, 0.25f, 12f), Mats.Color(white));
                        sp.transform.localRotation = Quaternion.Euler(-a * Mathf.Rad2Deg, 0, 0);
                        Prims.Part(PrimitiveType.Cube, wheel, new Vector3(0.9f, Mathf.Sin(a) * 12f, Mathf.Cos(a) * 12f), new Vector3(1.4f, 1.4f, 1.4f), Mats.Color(s % 3 == 0 ? red : (s % 3 == 1 ? yel : blue)));
                    }
                    AddSpin(wheel, Vector3.right, 8f);
                }
            }
            // 20 radyo kulesi (yanip sonen isik)
            {
                Poi o = Add(K.Kule, Loc.T("Radyo kulesi"), new Vector3(6f, 60f, 6f), 5f, false, new Vector3(880f, 0f, -880f), 0f, 300f, true);
                if (o != null)
                {
                    for (int s = 0; s < 6; s++) P(o, PrimitiveType.Cube, new Vector3(0, 5f + s * 10f, 0), new Vector3(1.6f - s * 0.2f, 10f, 1.6f - s * 0.2f), s % 2 == 0 ? red : white, s == 0);
                    GameObject b = Prims.Part(PrimitiveType.Sphere, moving, o.pos + Vector3.up * 61f, new Vector3(1.2f, 1.2f, 1.2f), blinkOn);
                    blink.Add(b.GetComponent<Renderer>());
                }
            }
            // 21 reklam panolari (6)
            Color[] adc = { new Color(0.9f, 0.3f, 0.55f), new Color(0.2f, 0.7f, 0.35f), new Color(0.95f, 0.45f, 0.2f), new Color(0.6f, 0.3f, 0.85f), blue, yel };
            for (int i = 0; i < 6; i++)
            {
                Poi o = Add(K.Pano, Loc.T("Reklam panosu") + " " + (i + 1), new Vector3(10f, 9f, 1.5f), 4f, true, null, 0f, 300f);
                if (o == null) continue;
                P(o, PrimitiveType.Cylinder, new Vector3(0, 3f, 0), new Vector3(0.4f, 3f, 0.4f), dark, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 7.5f, 0), new Vector3(9f, 3.6f, 0.3f), adc[i], false, 0.5f);
                P(o, PrimitiveType.Cube, new Vector3(0, 7.5f, -0.18f), new Vector3(6.5f, 0.9f, 0.05f), white);
                P(o, PrimitiveType.Cube, new Vector3(-3.2f, 6.4f, -0.18f), new Vector3(1.6f, 0.4f, 0.05f), dark);
            }
            // 22 piknik alanlari (3)
            for (int i = 0; i < 3; i++)
            {
                Poi o = Add(K.Piknik, Loc.T("Piknik alanı") + " " + (i + 1), new Vector3(6f, 1.5f, 5f), 4f, false, null, 10f, 300f);
                if (o == null) continue;
                P(o, PrimitiveType.Cube, new Vector3(0, 0.75f, 0), new Vector3(2.4f, 0.12f, 1f), wood, true);
                P(o, PrimitiveType.Cube, new Vector3(0, 0.4f, -1f), new Vector3(2.4f, 0.1f, 0.4f), wood);
                P(o, PrimitiveType.Cube, new Vector3(0, 0.4f, 1f), new Vector3(2.4f, 0.1f, 0.4f), wood);
                P(o, PrimitiveType.Cylinder, new Vector3(2.2f, 1.6f, 0), new Vector3(0.1f, 1.6f, 0.1f), wood);
                P(o, PrimitiveType.Sphere, new Vector3(2.2f, 3.4f, 0), new Vector3(3.4f, 0.4f, 3.4f), red);
            }
            // 23 dev CEYO harfleri (5x7 piksel)
            {
                Poi o = Add(K.Harf, Loc.T("Dev CEYO harfleri"), new Vector3(50f, 16f, 4f), 16f, false, new Vector3(0f, 0f, 1000f), 0f, 300f, true);
                if (o != null)
                {
                    string[] C = { ".###", "#...", "#...", "#...", "#...", "#...", ".###" };
                    string[] E = { "####", "#...", "#...", "###.", "#...", "#...", "####" };
                    string[] Y = { "#..#", "#..#", ".##.", ".##.", ".##.", ".##.", ".##." };
                    string[] O = { ".##.", "#..#", "#..#", "#..#", "#..#", "#..#", ".##." };
                    string[][] L = { C, E, Y, O };
                    for (int li = 0; li < 4; li++)
                        for (int row = 0; row < 7; row++)
                            for (int col = 0; col < 4; col++)
                                if (L[li][row][col] == '#') P(o, PrimitiveType.Cube, new Vector3(-21f + li * 12f + col * 2f, 14f - row * 2f, 0), new Vector3(2f, 2f, 1f), white, true);
                }
            }
            // 24 ucak enkazi
            {
                Poi o = Add(K.Ucak, Loc.T("Uçak enkazı"), new Vector3(24f, 6f, 26f), 12f, false, new Vector3(-1050f, 0f, 0f), 0f, 300f, true);
                if (o != null)
                {
                    GameObject f = P(o, PrimitiveType.Cylinder, new Vector3(0, 1.6f, 0), new Vector3(3f, 9f, 3f), new Color(0.75f, 0.75f, 0.78f), true); f.transform.localRotation = Quaternion.Euler(84f, 0, 8f);
                    GameObject w1 = P(o, PrimitiveType.Cube, new Vector3(-6f, 1f, 1f), new Vector3(10f, 0.3f, 3f), new Color(0.7f, 0.7f, 0.72f), true); w1.transform.localRotation = Quaternion.Euler(0, 10f, -6f);
                    GameObject w2 = P(o, PrimitiveType.Cube, new Vector3(9f, 0.4f, 6f), new Vector3(7f, 0.3f, 2.6f), new Color(0.6f, 0.6f, 0.62f), true); w2.transform.localRotation = Quaternion.Euler(0, 40f, 25f);
                    GameObject t = P(o, PrimitiveType.Cube, new Vector3(0, 3.5f, -9f), new Vector3(0.3f, 4f, 3f), red); t.transform.localRotation = Quaternion.Euler(-10f, 0, 12f);
                }
            }
            // 25 hazine avi (tek nokta, her gun degisir) — ayri kurulum yok; jetonlari/zulayi kullanmaz: rastgele nokta
            // 26 simge turu — landmark=true olanlar
            // 27 mega rampa
            {
                Poi o = Add(K.MegaRampa, Loc.T("Mega rampa"), new Vector3(10f, 14f, 50f), 10f, false, new Vector3(0f, 0f, -1000f), 0f, 320f, true);
                if (o != null)
                {
                    GameObject r = P(o, PrimitiveType.Cube, new Vector3(0, 6f, 0), new Vector3(8f, 0.6f, 48f), new Color(0.55f, 0.55f, 0.6f), true);
                    r.transform.localRotation = Quaternion.Euler(-15f, 0, 0);
                    for (int s = 0; s < 6; s++) P(o, PrimitiveType.Cube, new Vector3(0, (s + 1) * 1.05f, -18f + s * 8f), new Vector3(7f, 0.4f, 0.4f), yel);
                    P(o, PrimitiveType.Cube, new Vector3(0, 6.2f, 14f), new Vector3(8f, 12.4f, 8f), new Color(0.4f, 0.4f, 0.45f), true);
                }
            }
            // 28 off-road parkuru
            {
                Poi o = Add(K.Offroad, Loc.T("Off-road parkuru"), new Vector3(40f, 2f, 40f), 20f, false, new Vector3(-880f, 0f, 880f), 0f, 320f, true);
                if (o != null)
                    for (int s = 0; s < 22; s++)
                    {
                        Vector3 lp = new Vector3(((s * 37) % 36) - 18f, 0.25f, ((s * 53) % 36) - 18f);
                        GameObject b = P(o, PrimitiveType.Sphere, lp, new Vector3(4f, 1.2f, 4f), new Color(0.45f, 0.35f, 0.22f), true);
                        b.transform.localRotation = Quaternion.Euler(0, s * 31f, 0);
                    }
            }
            // 29 gece pazari
            {
                Poi o = Add(K.Pazar, Loc.T("Gece pazarı"), new Vector3(20f, 4f, 10f), 9f, true, new Vector3(468f, 0f, 70f), 0f, 300f, true);
                if (o != null)
                    for (int s = 0; s < 4; s++)
                    {
                        float x = -7.5f + s * 5f;
                        P(o, PrimitiveType.Cube, new Vector3(x, 0.55f, 0), new Vector3(3.6f, 1.1f, 1.6f), wood, true);
                        P(o, PrimitiveType.Cube, new Vector3(x, 2.6f, 0), new Vector3(4f, 0.12f, 2.2f), adc[s]);
                        for (int l = 0; l < 3; l++) P(o, PrimitiveType.Sphere, new Vector3(x - 1.4f + l * 1.4f, 2.4f, -1.1f), new Vector3(0.25f, 0.25f, 0.25f), yel, false, 2.5f);
                    }
            }

            // sabit parcalari birlestir (cizim cagrisi azalsin)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = r.bounds.size.y > 3f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.gameObject.isStatic = true;
            }
            StaticBatchingUtility.Combine(root.gameObject);
            Debug.Log("YeniHarita: " + pois.Count + " nokta kuruldu");
        }

        void AddSpin(Transform t, Vector3 axis, float speed) { spin.Add(t); spinAxis.Add(axis); spinSpeed.Add(speed); }

        // ---------------------------------------------------------------- sorgular
        public bool InDriftZone(Vector3 p)
        {
            foreach (Poi o in pois) if (o.kind == K.Drift && Util.FlatDist(o.pos, p) < 29f) return true;
            return false;
        }

        public List<Poi> Of(K k) { List<Poi> l = new List<Poi>(); foreach (Poi o in pois) if (o.kind == k) l.Add(o); return l; }
        public static bool Visited(Poi o) { return PlayerPrefs.GetInt("y_gez_" + o.kind + "_" + o.idx, 0) == 1; }
        public int VisitedCount { get { int n = 0; foreach (Poi o in pois) if (o.kind != K.Jeton && Visited(o)) n++; return n; } }
        public int VisitableCount { get { int n = 0; foreach (Poi o in pois) if (o.kind != K.Jeton) n++; return n; } }
        public int Coins { get { int n = 0; for (int i = 0; i < 20; i++) if (PlayerPrefs.GetInt("y_jeton_" + i, 0) == 1) n++; return n; } }

        public void Gps(Poi o)
        {
            Game g = Game.I;
            if (g == null || o == null) return;
            g.waypoint = o.pos; g.hasWaypoint = true;
            Yeni.Toast(Loc.T("GPS:") + " " + o.name);
        }

        // ---------------------------------------------------------------- etkilesim
        Poi near;
        string nearAction = "";
        float tick;
        // sprint
        public int sprintRoute = -1, sprintIdx;
        public float sprintT;
        readonly List<Vector3> sprintPts = new List<Vector3>();
        Hedef sprintMark;
        // ortalama hiz
        float avgStartT = -1f; Vector3 avgStartPos;
        // hazine
        public Vector3 treasure; public bool treasureOn;

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null || g.player == null) return;
            if (!built && g.state == GameState.Playing) Build();
            if (!built) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < spin.Count; i++) if (spin[i] != null) spin[i].Rotate(spinAxis[i], spinSpeed[i] * dt, Space.Self);
            bool on = Mathf.Repeat(Time.time, 1.4f) < 0.25f;
            for (int i = 0; i < blink.Count; i++) if (blink[i] != null) blink[i].sharedMaterial = on ? blinkOn : blinkOff;
            if (g.state != GameState.Playing) return;
            tick -= dt;
            if (sprintRoute >= 0) SprintTick(g);
            if (treasureOn) TreasureTick(g);
            if (tick > 0f) return;
            tick = 0.15f;
            Vector3 pp = g.PlayerPos;
            Vehicle v = Yeni.Car;
            near = null; nearAction = "";
            float kmh = v != null ? v.Speed * 3.6f : 0f;
            foreach (Poi o in pois)
            {
                if (o.cd > 0f) o.cd -= 0.15f;
                float d = Util.FlatDist(o.pos, pp);
                if (d > o.radius + 4f) continue;
                if (d < o.radius && o.kind != K.Jeton && !Visited(o) && Yeni.Flag("kesif", true))
                {
                    PlayerPrefs.SetInt("y_gez_" + o.kind + "_" + o.idx, 1);
                    Yeni.Reward(o.landmark ? 300 : 50, o.landmark ? 40 : 10, Loc.T("KEŞFEDİLDİ:") + " " + o.name);
                    if (VisitedCount == VisitableCount) Yeni.Reward(25000, 500, Loc.T("HARİTANIN TAMAMINI KEŞFETTİN!"));
                    CheckTour();
                }
                switch (o.kind)
                {
                    case K.Jeton:
                        if (d < 3f && o.go != null && o.go.activeSelf)
                        {
                            o.go.SetActive(false);
                            PlayerPrefs.SetInt("y_jeton_" + o.idx, 1);
                            int n = Coins;
                            Yeni.Reward(n == 20 ? 50000 : 500, 30, Loc.T("CEYO JETONU") + " " + n + "/20");
                            YeniMekanik.DailyAdd(5, 1f);
                        }
                        break;
                    case K.Kamera:
                        if (v != null && d < 12f && o.cd <= 0f && kmh > 30f)
                        {
                            o.cd = 5f;
                            string k = "y_kam_" + o.idx;
                            float best = PlayerPrefs.GetFloat(k, 0f);
                            if (kmh > best) PlayerPrefs.SetFloat(k, kmh);
                            int r = kmh > 100f ? Mathf.RoundToInt((kmh - 100f) * 3f / 10f) * 10 : 0;
                            if (Yeni.Flag("kamera", true)) Yeni.Reward(r, kmh > 100f ? 10 : 0, Loc.T("HIZ KAMERASI:") + " " + Mathf.RoundToInt(kmh) + " km/s" + (kmh > best ? " · " + Loc.T("REKOR") : ""));
                            flashT = 0.15f;
                            YeniMekanik.DailyAdd(4, 1f);
                        }
                        break;
                    case K.OrtHiz:
                        if (v != null && d < 12f && o.cd <= 0f)
                        {
                            o.cd = 8f;
                            if (o.name.Contains("giriş") || o.name.Contains("entry")) { avgStartT = Time.time; avgStartPos = o.pos; Yeni.Toast(Loc.T("Ortalama hız ölçümü başladı")); }
                            else if (avgStartT > 0f)
                            {
                                float dist = Util.FlatDist(avgStartPos, o.pos), tt = Time.time - avgStartT;
                                float avg = dist / Mathf.Max(1f, tt) * 3.6f;
                                avgStartT = -1f;
                                float bst = PlayerPrefs.GetFloat("y_ortbest", 0f);
                                if (avg > bst) PlayerPrefs.SetFloat("y_ortbest", avg);
                                Yeni.Reward(Mathf.Clamp(Mathf.RoundToInt(avg * 10f / 10f) * 10, 0, 3000), 30, Loc.T("ORTALAMA HIZ:") + " " + Mathf.RoundToInt(avg) + " km/s");
                            }
                        }
                        break;
                    case K.Halka:
                        if (v != null && d < 5f && o.cd <= 0f && (pp.y - o.pos.y) > 2.5f && (pp.y - o.pos.y) < 11f)
                        {
                            o.cd = 4f; StatAddRing();
                            Yeni.Reward(800, 40, Loc.T("HALKADAN GEÇTİN!"));
                        }
                        break;
                    case K.Benzin: if (d < o.radius) { near = o; nearAction = v != null ? Loc.T("YAKIT AL + NİTRO (150)") : ""; } break;
                    case K.Durak: if (d < o.radius) { near = o; nearAction = Loc.T("OTOBÜSE BİN (50)"); } break;
                    case K.Simit: if (d < o.radius && v == null) { near = o; nearAction = Loc.T("SİMİT AL (20) · CAN +40"); } break;
                    case K.Kamp: case K.Piknik: if (d < o.radius && v == null) { near = o; nearAction = Loc.T("DİNLEN · CAN DOLAR"); } break;
                    case K.Sprint: if (d < o.radius && v != null && sprintRoute < 0) { near = o; nearAction = Loc.T("SPRİNT BAŞLAT"); } break;
                    case K.Zula: if (d < o.radius && v == null && TodayZula() == o.idx) { near = o; nearAction = Loc.T("ZULAYI AÇ"); } break;
                    case K.Pazar: if (d < o.radius) { near = o; nearAction = Loc.T("PİYANGO BİLETİ (100)"); } break;
                    case K.Teras: if (d < o.radius && v == null) { near = o; nearAction = Loc.T("MANZARAYI İZLE"); } break;
                }
            }
        }

        float flashT;
        void StatAddRing() { YeniMekanik.StatAdd("halka", 1); }

        public int TodayZula() { List<Poi> z = Of(K.Zula); if (z.Count == 0) return -1; return z[YeniMekanik.DayKey % z.Count].idx; }

        void CheckTour()
        {
            if (PlayerPrefs.GetInt("y_tur_bitti", 0) == 1) return;
            foreach (Poi o in pois) if (o.landmark && !Visited(o)) return;
            PlayerPrefs.SetInt("y_tur_bitti", 1);
            Yeni.Reward(15000, 300, Loc.T("SİMGE TURU TAMAMLANDI!"));
        }

        public void Act(Poi o)
        {
            Game g = Game.I;
            if (o == null || g == null) return;
            Vehicle v = Yeni.Car;
            switch (o.kind)
            {
                case K.Benzin:
                    if (v == null || !Yeni.Pay(150)) return;
                    if (YeniMekanik.I != null) YeniMekanik.I.Refuel(false);
                    v.nitro = 1f; Yeni.Toast(Loc.T("Depo ve nitro doldu."));
                    break;
                case K.Durak:
                    {
                        List<Poi> st = Of(K.Durak);
                        if (st.Count < 2 || !Yeni.Pay(50)) return;
                        Poi to = st[(st.IndexOf(o) + 1 + rnd.Next(st.Count - 1)) % st.Count];
                        if (to == o) to = st[(st.IndexOf(o) + 1) % st.Count];
                        if (g.inCar) g.ExitCar(true);
                        Yeni.Teleport(to.pos + to.go.transform.forward * -3f, to.yaw);
                        Yeni.Toast(Loc.T("Otobüsle geldin:") + " " + to.name);
                        break;
                    }
                case K.Simit:
                    if (!Yeni.Pay(20)) return;
                    g.health = Mathf.Min(100f, g.health + 40f); Yeni.Toast(Loc.T("Afiyet olsun!"));
                    break;
                case K.Kamp: case K.Piknik:
                    if (o.cd > 0f) return;
                    o.cd = 30f; g.health = 100f; Yeni.Reward(0, 10, Loc.T("Dinlendin, canın doldu."));
                    break;
                case K.Sprint: StartSprint(o); break;
                case K.Zula:
                    if (PlayerPrefs.GetInt("y_zula_gun", 0) == YeniMekanik.DayKey) { Yeni.Toast(Loc.T("Bugünkü zula zaten açıldı.")); return; }
                    PlayerPrefs.SetInt("y_zula_gun", YeniMekanik.DayKey);
                    Yeni.Reward(2500 + rnd.Next(0, 6) * 500, 60, Loc.T("ZULA AÇILDI!"));
                    break;
                case K.Pazar:
                    if (!Yeni.Pay(100)) return;
                    int roll = rnd.Next(1000);
                    if (roll < 3) Yeni.Reward(50000, 100, Loc.T("BÜYÜK İKRAMİYE!"));
                    else if (roll < 60) Yeni.Reward(1000, 10, Loc.T("Amorti çıktı"));
                    else if (roll < 200) Yeni.Reward(200, 5, Loc.T("Küçük ikramiye"));
                    else Yeni.Toast(Loc.T("Boş çıktı, bir dahaki sefere!"));
                    break;
                case K.Teras:
                    if (o.cd > 0f) return;
                    o.cd = 60f; Yeni.Reward(100, 20, Loc.T("Manzaranın tadını çıkardın"));
                    if (YeniMekanik.I != null) YeniMekanik.I.Cinematic();
                    break;
            }
        }

        // ---------------------------------------------------------------- sprint
        void StartSprint(Poi start)
        {
            Vehicle v = Yeni.Car;
            if (v == null) return;
            List<Poi> st = Of(K.Sprint);
            sprintRoute = st.IndexOf(start);
            sprintPts.Clear();
            Vector3 c = start.pos;
            System.Random r = new System.Random(500 + sprintRoute);
            Vector3 dir = Util.Flat(v.transform.forward).normalized;
            for (int i = 0; i < 6; i++)
            {
                float a = (float)(r.NextDouble() - 0.5) * 100f;
                dir = Quaternion.Euler(0, a, 0) * dir;
                Vector3 q = c + dir * 150f;
                Vector3 rp, rd; float hw;
                if (Roads.Nearest(q, 120f, out rp, out rd, out hw)) q = rp;
                q.y = Roads.GroundAt(q);
                sprintPts.Add(q);
                c = q;
            }
            sprintIdx = 0; sprintT = 0f;
            if (sprintMark == null) sprintMark = Hedef.Build(transform);
            sprintMark.gameObject.SetActive(true);
            sprintMark.Set(sprintPts[0], 7f, new Color(0.2f, 0.9f, 0.4f));
            Game.I.waypoint = sprintPts[0]; Game.I.hasWaypoint = true;
            Yeni.Toast(Loc.T("SPRİNT BAŞLADI: 6 kontrol noktası"));
        }

        public void StopSprint() { sprintRoute = -1; if (sprintMark != null) sprintMark.gameObject.SetActive(false); }

        void SprintTick(Game g)
        {
            Vehicle v = Yeni.Car;
            if (v == null) { StopSprint(); Yeni.Toast(Loc.T("Sprint iptal (arabadan indin)")); return; }
            sprintT += Time.deltaTime;
            if (sprintT > 300f) { StopSprint(); return; }
            if (Util.FlatDist(v.transform.position, sprintPts[sprintIdx]) < 9f)
            {
                sprintIdx++;
                if (sprintIdx >= sprintPts.Count)
                {
                    string k = "y_sprint_" + sprintRoute;
                    float best = PlayerPrefs.GetFloat(k, 9999f);
                    bool rec = sprintT < best;
                    if (rec) PlayerPrefs.SetFloat(k, sprintT);
                    Yeni.Reward(Mathf.Clamp(3000 - Mathf.RoundToInt(sprintT) * 10, 500, 3000), 60, Loc.T("SPRİNT BİTTİ:") + " " + sprintT.ToString("0.0") + " sn" + (rec ? " · " + Loc.T("REKOR") : ""));
                    StopSprint(); g.hasWaypoint = false;
                    return;
                }
                sprintMark.Set(sprintPts[sprintIdx], 7f, new Color(0.2f, 0.9f, 0.4f));
                g.waypoint = sprintPts[sprintIdx]; g.hasWaypoint = true;
                if (Sfx.pickup != null) Sfx.UI(Sfx.pickup, 0.5f);
            }
        }

        // ---------------------------------------------------------------- hazine avi
        public void StartTreasure()
        {
            Game g = Game.I;
            System.Random r = new System.Random(YeniMekanik.DayKey * 13);
            for (int t = 0; t < 40; t++)
            {
                Vector3 q = g.PlayerPos + new Vector3((float)(r.NextDouble() - 0.5) * 800f, 0f, (float)(r.NextDouble() - 0.5) * 800f);
                Vector3 rp, rd; float hw;
                if (!Roads.Nearest(q, 80f, out rp, out rd, out hw)) continue;
                if (Mathf.Abs(rp.x) > 1300f || Mathf.Abs(rp.z) > 1300f) continue;
                treasure = rp; treasureOn = true;
                Yeni.Toast(Loc.T("Hazine avı başladı! Telefondaki sıcak/soğuk göstergesine bak."));
                return;
            }
        }

        public string TreasureHint()
        {
            if (!treasureOn || Game.I == null) return "";
            float d = Util.FlatDist(Game.I.PlayerPos, treasure);
            return d < 30f ? Loc.T("ÇOK SICAK!") : d < 100f ? Loc.T("Sıcak") : d < 250f ? Loc.T("Ilık") : d < 500f ? Loc.T("Soğuk") : Loc.T("Buz gibi");
        }

        void TreasureTick(Game g)
        {
            if (Util.FlatDist(g.PlayerPos, treasure) < 8f)
            {
                treasureOn = false;
                if (PlayerPrefs.GetInt("y_hazine_gun", 0) == YeniMekanik.DayKey) { Yeni.Toast(Loc.T("Bugünün hazinesini zaten buldun.")); return; }
                PlayerPrefs.SetInt("y_hazine_gun", YeniMekanik.DayKey);
                Yeni.Reward(6000, 120, Loc.T("HAZİNEYİ BULDUN!"));
            }
        }

        // ---------------------------------------------------------------- ekran
        GUIStyle bs, hs;
        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || !built || Hud.hideAll || g.state != GameState.Playing) return;
            float S = Screen.height / 720f;
            if (bs == null || bs.fontSize != (int)(19 * S))
            {
                bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(19 * S), fontStyle = FontStyle.Bold };
                hs = new GUIStyle(GUI.skin.label) { fontSize = (int)(20 * S), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            if (flashT > 0f) { flashT -= Time.deltaTime; GUI.color = new Color(1, 1, 1, flashT * 4f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white; }
            if (near != null && nearAction != "")
            {
                Rect r = new Rect(Screen.width * 0.5f - 190 * S, Screen.height * 0.22f, 380 * S, 58 * S);
                if (GUI.Button(r, near.name + "\n" + nearAction, bs)) Act(near);
            }
            if (sprintRoute >= 0) GUI.Label(new Rect(Screen.width * 0.5f - 200 * S, Screen.height * 0.16f, 400 * S, 30 * S), Loc.T("SPRİNT") + " " + (sprintIdx + 1) + "/6 · " + sprintT.ToString("0.0") + " sn", hs);
            if (treasureOn) GUI.Label(new Rect(Screen.width * 0.5f - 200 * S, Screen.height * 0.16f + 30 * S, 400 * S, 30 * S), Loc.T("HAZİNE:") + " " + TreasureHint(), hs);
        }
    }
}
