using UnityEngine;
using CeyoCityCarGame;

namespace Kirvana
{
    /// <summary>
    /// Ceyo Fizigi: oyuncu arabasini CeyoVehicleController ile surer. Herkeste acik; Ayarlar > Oyun'dan klasige donulebilir.
    /// Trafik ve polis eski hafif fizikle gider.
    /// </summary>
    public static class CeyoKopru
    {
        public static bool forceOn;   // test icin
        public static bool forceOff;  // test icin
        public static bool On { get { return forceOn || (!forceOff && Ayarlar.ceyoFizik); } }

        /// <summary>Arabanin kendi degerleri (hizlanma, son hiz, tutus, cekis) -> surus ayari.</summary>
        public static CeyoHandlingProfile MakeProfile(CarDef d, int gears)
        {
            CeyoHandlingProfile p = new CeyoHandlingProfile();
            Doldur(p, d, gears);
            return p;
        }

        public static void Doldur(CeyoHandlingProfile p, CarDef d, int gears)
        {
            p.acceleration = Mathf.Max(1f, d.accel);
            p.topSpeed = Mathf.Max(8f, d.maxSpeed);
            p.gearCount = Mathf.Clamp(gears, 1, 9);
            p.frontDriveShare = d.drive == 2 ? 1f : (d.drive == 1 ? 0.42f : 0f);
            p.maximumSteeringAngle = Mathf.Clamp(d.steer, 15f, 45f);
            p.peakGrip = Mathf.Clamp(d.grip * 1.15f, 0.7f, 2.6f);
            p.brakeDeceleration = Mathf.Clamp(d.brake, 5f, 20f);
        }

        public static CeyoVehicleController Attach(Vehicle v, Vector3[] wheelPos, float[] radius, bool[] front, int gears)
        {
            Rigidbody rb = v.rb;
            if (rb == null) return null;
            CeyoVehicleController c = v.gameObject.AddComponent<CeyoVehicleController>();
            c.handling = MakeProfile(v.def, gears);
            c.groundMask = Physics.DefaultRaycastLayers;
            CeyoWheel[] ws = new CeyoWheel[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject h = new GameObject("CeyoHp" + i);
                h.transform.SetParent(v.transform, false);
                h.transform.localPosition = wheelPos[i] + Vector3.up * (c.handling.suspensionTravel * (1f - c.handling.staticCompression));   // durgunken teker kendi yerinde
                CeyoWheel w = new CeyoWheel();
                w.wheelName = "w" + i;
                w.hardpoint = h.transform;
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
            v.ceyo.Restore();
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
