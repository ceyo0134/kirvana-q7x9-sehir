using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Logosuz, kodla uretilen direksiyon (halka + 3 kol + govde). Aracin direksiyon acisiyla doner. Ic kamerada gorunur.</summary>
    public class Direksiyon : MonoBehaviour
    {
        static Mesh ringMesh;
        Vehicle v;
        Transform wheel;
        float cur;
        Renderer[] rs;

        static Mesh Ring(float R, float r, int seg, int sides)
        {
            Mesh m = new Mesh { name = "dir_halka" };
            List<Vector3> V = new List<Vector3>(); List<Vector3> N = new List<Vector3>(); List<int> T = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R;
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    Vector3 n = (new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Mathf.Cos(b)) + new Vector3(0, 0, Mathf.Sin(b));
                    V.Add(c + n * r); N.Add(n);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = i * (sides + 1) + j, a1 = a0 + sides + 1;
                    T.Add(a0); T.Add(a1); T.Add(a0 + 1); T.Add(a0 + 1); T.Add(a1); T.Add(a1 + 1);
                }
            m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        public static void Ensure(Vehicle car)
        {
            if (car == null || car.GetComponent<Direksiyon>() != null) return;
            car.gameObject.AddComponent<Direksiyon>().Build(car);
        }

        // modelin kendi direksiyonu (varsa)
        Transform own; Eller eller; Kokpit kokpit; public Kokpit Kokpiti { get { return kokpit; } } IcGoz.Kayit kay; string kayModel; float ownCur;

        /// <summary>Modelin kendi direksiyonu varsa onu dondur; yoksa kodla uretilen yedegi yalniz ic kamerada goster.</summary>
        void Baglan()
        {
            kayModel = v.VisualModel;
            kay = IcGoz.Bul(kayModel);
            own = kay != null ? v.transform.Find("direksiyon") : null;
            if (kokpit != null) { Destroy(kokpit.gameObject); kokpit = null; }
            if (own == null && rs == null) Yedek();
        }

        void Build(Vehicle car)
        {
            v = car;
            Baglan();
        }

        void Yedek()
        {
            if (ringMesh == null) ringMesh = Ring(0.17f, 0.016f, 32, 8);
            GameObject root = new GameObject("direksiyon_yedek");
            root.layer = City.LayerCar;
            Transform rt = root.transform;
            rt.SetParent(transform, false);
            float x = -v.width * 0.21f;
            float y = Mathf.Clamp(v.roofY * 0.66f, 0.7f, 1.35f);
            float z = v.body.center.z + v.length * 0.10f;
            rt.localPosition = new Vector3(x, y, z);
            rt.localRotation = Quaternion.Euler(-22f, 0f, 0f);     // kullaniciya dogru egik
            float k = Mathf.Clamp(v.width / 1.9f, 0.85f, 1.3f) * 0.8f;
            rt.localScale = Vector3.one * k;
            Material dark = Mats.Color(new Color(0.06f, 0.06f, 0.07f), 0f, 0.35f);
            Material trim = Mats.Color(new Color(0.18f, 0.18f, 0.2f), 0.3f, 0.5f);
            // sabit sutun
            GameObject col = Prims.Part(PrimitiveType.Cylinder, rt, new Vector3(0, -0.12f, 0.2f), new Vector3(0.07f, 0.2f, 0.07f), trim);
            col.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // donen kisim
            wheel = new GameObject("direksiyon_don").transform;
            wheel.SetParent(rt, false);
            wheel.gameObject.layer = City.LayerCar;
            GameObject ring = new GameObject("halka");
            ring.transform.SetParent(wheel, false);
            ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            ring.AddComponent<MeshRenderer>().sharedMaterial = dark;
            GameObject hub = Prims.Part(PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(0.1f, 0.025f, 0.1f), trim);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float ang = (i == 0 ? 90f : (i == 1 ? 210f : 330f));
                GameObject sp = Prims.Part(PrimitiveType.Cube, wheel, Vector3.zero, new Vector3(0.028f, 0.16f, 0.018f), dark);
                sp.transform.localRotation = Quaternion.Euler(0, 0, ang - 90f);
                sp.transform.localPosition = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f) * 0.085f;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = City.LayerCar; Collider c = t.GetComponent<Collider>(); if (c != null) Destroy(c); }
            rs = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (v == null) return;
            if (kayModel != v.VisualModel) Baglan();        // kit takildi / cikarildi
            bool ic = CameraRig.Icerde;
            if (rs != null)
            {
                bool g = own == null && ic;
                for (int i = 0; i < rs.Length; i++) if (rs[i] != null && rs[i].enabled != g) rs[i].enabled = g;
            }
            float want = Mathf.Clamp(-v.SteerAngle * 7f, -540f, 540f);   // araba tekeri ~35 derece -> direksiyon ~245
            if (own != null)
            {
                // kendi direksiyonu govdeyle birlikte sallanir, kendi ekseninde doner
                want = Mathf.Clamp(v.SteerAngle * 4f, -200f, 200f);
                ownCur = Mathf.Lerp(ownCur, want, 1f - Mathf.Exp(-Time.deltaTime * 14f));
                Transform b = v.Govde;
                Quaternion q = b != null ? b.localRotation : Quaternion.identity;
                own.localRotation = q * Quaternion.AngleAxis(ownCur, kay.eksen);
                own.localPosition = b != null ? b.localPosition + q * kay.direksiyon : kay.direksiyon;
                // direksiyonu tutan eller (motosiklet yok; yalniz kendi surdugumuz arabada, ic kamerada)
                bool tut = ic && Game.I != null && Game.I.inCar && Game.I.car == v;
                if (tut && eller == null) eller = Eller.Kur(transform);
                if (tut && kokpit == null && kay != null) kokpit = Kokpit.Kur(v, kay, own);
                if (kokpit != null)
                {
                    if (tut && !kokpit.gameObject.activeSelf) kokpit.gameObject.SetActive(true);
                    if (tut) kokpit.Tik(Time.deltaTime, b);
                    else if (kokpit.gameObject.activeSelf) { kokpit.Birak(b); kokpit.gameObject.SetActive(false); }
                }
                if (eller != null)
                {
                    if (eller.gameObject.activeSelf != tut) eller.gameObject.SetActive(tut);
                    if (tut)
                    {
                        Vector3 gb = b != null ? b.localPosition : Vector3.zero;
                        eller.Yerles(own.localPosition, q * kay.eksen, kay.r, ownCur, gb + q * kay.goz, kokpit);
                        eller.Bacaklar(gb + q * kay.goz, kokpit, gb, q, Time.deltaTime);
                    }
                }
                return;
            }
            if (wheel == null) return;
            cur = Mathf.Lerp(cur, want, 1f - Mathf.Exp(-Time.deltaTime * 14f));
            wheel.localRotation = Quaternion.Euler(0f, 0f, cur);
        }
    }

    /// <summary>Her modelin surucu goz noktasi ve direksiyon ekseni (Resources/ic_goz.txt; arac modelinden olculur).</summary>
    public static class IcGoz
    {
        public class Kayit { public Vector3 goz, direksiyon, eksen; public float r; }
        static Dictionary<string, Kayit> t;
        public static Kayit Bul(string model)
        {
            if (t == null)
            {
                t = new Dictionary<string, Kayit>();
                TextAsset a = Resources.Load<TextAsset>("ic_goz");
                if (a != null)
                    foreach (string satir in a.text.Split('\n'))
                    {
                        string[] p = satir.Trim().Split(' ');
                        if (p.Length < 11) continue;
                        float[] f = new float[10]; bool ok = true;
                        for (int i = 0; i < 10; i++) ok &= float.TryParse(p[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f[i]);
                        if (!ok) continue;
                        t[p[0]] = new Kayit { goz = new Vector3(f[0], f[1], f[2]), direksiyon = new Vector3(f[3], f[4], f[5]), eksen = new Vector3(f[6], f[7], f[8]).normalized, r = f[9] };
                    }
            }
            Kayit k;
            return model != null && t.TryGetValue(model, out k) ? k : null;
        }
    }
}
