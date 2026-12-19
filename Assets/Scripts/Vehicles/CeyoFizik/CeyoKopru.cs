using UnityEngine;
using CeyoCityCarGame;

namespace Kirvana
{
    /// <summary>
    /// "Ceyo Fizigi (deneysel)": oyuncu arabasini CeyoVehicleController ile surer.
    /// Ayarlar > BETA'dan acilir (varsayilan KAPALI, sadece offline). Araba degerleri CarDef'ten cevrilir.
    /// </summary>
    public static class CeyoKopru
    {
        public static bool forceOn;   // test icin
        public static float ivmeAyar = 1f;   // enginePower kalibrasyon carpani
        public static bool On { get { return forceOn || (PlayerPrefs.GetInt("beta_ceyofizik", 0) == 1 && !Online.InRoom); } }

        /// <summary>CarDef -> CeyoHandlingProfile (calisma zamaninda olusturulur).</summary>
        public static CeyoHandlingProfile MakeProfile(CarDef d, int gears, float ivmeCarpan)
        {
            CeyoHandlingProfile p = ScriptableObject.CreateInstance<CeyoHandlingProfile>();
            p.vehicleMass = Mathf.Max(100f, d.mass);
            p.frontDriveShare = d.drive == 2 ? 1f : (d.drive == 1 ? 0.5f : 0f);
            p.gearCount = Mathf.Clamp(gears, 1, 7);
            p.topSpeedKph = Mathf.Max(30f, d.maxSpeed * 3.6f * 1.07f);   // CI: limitleyici %94 civarinda kesiyor, telafi
            // oyunun accel degeri (m/s^2) -> motor gucu; ortalama vites orani ~2 varsayimiyla, CI'da kalibre edilir
            p.enginePower = Mathf.Clamp(d.accel / 17.3f * ivmeCarpan, 0.05f, 1.5f);
            p.brakeStrength = Mathf.Clamp(d.brake / 30f, 0.15f, 1.2f);
            p.maximumSteeringAngle = Mathf.Clamp(d.steer, 15f, 45f);
            p.peakGrip = Mathf.Clamp(d.grip * 1.9f, 0.8f, 3.2f);
            p.slidingGrip = p.peakGrip * 0.84f;
            return p;
        }

        public static CeyoVehicleController Attach(Vehicle v, Vector3[] wheelPos, float[] radius, bool[] front, float rest, int gears, float ivmeCarpan)
        {
            Rigidbody rb = v.rb;
            if (rb == null) return null;
            CeyoVehicleController c = v.gameObject.AddComponent<CeyoVehicleController>();
            c.handling = MakeProfile(v.def, gears, ivmeCarpan);
            c.groundMask = Physics.DefaultRaycastLayers;
            CeyoWheel[] ws = new CeyoWheel[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject h = new GameObject("CeyoHp" + i);
                h.transform.SetParent(v.transform, false);
                h.transform.localPosition = wheelPos[i] + Vector3.up * rest;
                CeyoWheel w = new CeyoWheel();
                w.wheelName = "w" + i;
                w.hardpoint = h.transform;
                w.visual = null;   // tekerlek gorselini oyunun kendi kodu surer
                w.isFrontAxle = front[i];
                w.isLeftSide = wheelPos[i].x < 0f;
                w.receivesHandbrake = !front[i];
                w.radius = radius[i];
                ws[i] = w;
            }
            c.wheels = ws;
            c.Init();
            return c;
        }

        public static void Detach(Vehicle v)
        {
            if (v.ceyo == null) return;
            for (int i = v.transform.childCount - 1; i >= 0; i--)
            {
                Transform t = v.transform.GetChild(i);
                if (t.name.StartsWith("CeyoHp")) Object.Destroy(t.gameObject);
            }
            Object.Destroy(v.ceyo);
            v.ceyo = null;
        }
    }
}
