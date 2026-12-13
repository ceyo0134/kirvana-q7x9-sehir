using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Oyunun kendi cizdigi araclar: motosiklet, scooter, bisiklet, tir (cekici + dorse), cekici kamyonu.
    /// Hepsi ayni Vehicle fizigini kullanir; iki tekerlilerde dik tutma ve virajda yatma (IkiTeker) eklenir.
    /// </summary>
    public static class OzelArac
    {
        public static readonly CarDef Motor = new CarDef("p_motor", "Zıp R6 Motosiklet", 18000, 260, 9.5f, 230, 1.4f, 30, 0);
        public static readonly CarDef Scooter = new CarDef("p_scooter", "Vızvız Scooter", 3500, 130, 4.6f, 78, 1.25f, 38, 0);
        public static readonly CarDef Bisiklet = new CarDef("p_bisiklet", "Pedal Bisiklet", 800, 90, 3.2f, 40, 1.2f, 40, 0);
        public static readonly CarDef Tir = new CarDef("p_tir", "Ağır Yük Tırı", 85000, 9000, 2.3f, 115, 1.05f, 27, 0);
        public static readonly CarDef CekiciKamyon = new CarDef("p_cekici", "Kurtarıcı Kamyon", 30000, 4500, 4.2f, 150, 1.15f, 32, 0);
        public static readonly CarDef[] All = { Motor, Scooter, Bisiklet, Tir, CekiciKamyon };

        public static bool Is(string model) { return model != null && model.StartsWith("p_"); }
        public static bool TwoWheel(string model) { return model == "p_motor" || model == "p_scooter" || model == "p_bisiklet"; }

        static Mesh Wheel(float r, float w)
        {
            MeshBuilder mb = new MeshBuilder(2);
            mb.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90), new Vector3(r * 2f, w * 0.5f, r * 2f)), 0);
            mb.AddMesh(Prims.LowCylinder(), Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90), new Vector3(r * 1.1f, w * 0.55f, r * 1.1f)), 1);
            return mb.Build("teker");
        }

        static void AddWheel(GameObject go, string name, Vector3 pos, float r, float w, float meshOffX, bool visible, Material tire, Material rim)
        {
            GameObject wgo = new GameObject(name);
            wgo.transform.SetParent(go.transform, false);
            wgo.transform.localPosition = pos;
            if (!visible) return;
            GameObject m = new GameObject("lastik");
            m.transform.SetParent(wgo.transform, false);
            m.transform.localPosition = new Vector3(meshOffX, 0f, 0f);
            m.AddComponent<MeshFilter>().sharedMesh = Wheel(r, w);
            m.AddComponent<MeshRenderer>().sharedMaterials = new[] { tire, rim };
        }

        static Material M(Color c, float met = 0f, float sm = 0.4f) { return Mats.Color(c, met, sm); }

        /// <summary>Modele gore arac nesnesi (body, lod1 yok, 4 teker transformu).</summary>
        public static GameObject Build(string model, Vector3 pos, float yaw)
        {
            GameObject go = new GameObject(model);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Material tire = M(new Color(0.06f, 0.06f, 0.07f), 0f, 0.15f), rim = M(new Color(0.75f, 0.76f, 0.8f), 0.8f, 0.7f);
            GameObject body = new GameObject("body");
            body.transform.SetParent(go.transform, false);
            MeshBuilder mb = new MeshBuilder(4);   // 0 boya, 1 koyu, 2 krom, 3 cam/isik
            Color paint = Color.white;
            float r = 0.33f, zf = 0.7f, zb = -0.7f, wx = 0.18f, tw = 0.16f;
            switch (model)
            {
                case "p_motor":
                    paint = new Color(0.85f, 0.08f, 0.1f);
                    r = 0.31f; zf = 0.72f; zb = -0.68f;
                    mb.Box(new Vector3(-0.2f, 0.45f, -0.35f), new Vector3(0.2f, 0.85f, 0.45f), 0, 0, 1, 1, 1);          // depo/govde
                    mb.Box(new Vector3(-0.14f, 0.8f, -0.75f), new Vector3(0.14f, 0.92f, -0.15f), 1, 1, 1, 1, 1);        // sele
                    mb.Box(new Vector3(-0.22f, 0.7f, 0.35f), new Vector3(0.22f, 1.05f, 0.7f), 0, 0, 1, 1, 1);           // on grenaj
                    mb.Box(new Vector3(-0.12f, 0.95f, 0.55f), new Vector3(0.12f, 1.15f, 0.62f), 3, 3, 1, 1, 1);         // cam
                    mb.Box(new Vector3(-0.3f, 0.98f, 0.45f), new Vector3(0.3f, 1.01f, 0.5f), 2, 2, 1, 1, 1);            // gidon
                    mb.Box(new Vector3(-0.04f, 0.3f, 0.5f), new Vector3(0.04f, 0.8f, 0.72f), 2, 2, 1, 1, 1);            // catal
                    mb.Box(new Vector3(-0.16f, 0.25f, -0.9f), new Vector3(-0.08f, 0.35f, -0.3f), 2, 2, 1, 1, 1);        // egzoz
                    mb.Box(new Vector3(-0.18f, 0.6f, -0.95f), new Vector3(0.18f, 0.75f, -0.6f), 0, 0, 1, 1, 1);         // kuyruk
                    break;
                case "p_scooter":
                    paint = new Color(0.3f, 0.75f, 0.85f);
                    r = 0.24f; zf = 0.62f; zb = -0.55f;
                    mb.Box(new Vector3(-0.18f, 0.2f, -0.25f), new Vector3(0.18f, 0.32f, 0.4f), 0, 0, 1, 1, 1);          // ayaklik
                    mb.Box(new Vector3(-0.2f, 0.3f, -0.75f), new Vector3(0.2f, 0.72f, -0.2f), 0, 0, 1, 1, 1);           // arka govde
                    mb.Box(new Vector3(-0.15f, 0.72f, -0.7f), new Vector3(0.15f, 0.82f, -0.25f), 1, 1, 1, 1, 1);        // sele
                    mb.Box(new Vector3(-0.2f, 0.3f, 0.38f), new Vector3(0.2f, 1.0f, 0.5f), 0, 0, 1, 1, 1);              // on kalkan
                    mb.Box(new Vector3(-0.28f, 1.0f, 0.42f), new Vector3(0.28f, 1.04f, 0.47f), 2, 2, 1, 1, 1);          // gidon
                    mb.Box(new Vector3(-0.07f, 0.85f, 0.5f), new Vector3(0.07f, 0.95f, 0.53f), 3, 3, 1, 1, 1);          // far
                    break;
                case "p_bisiklet":
                    paint = new Color(0.1f, 0.65f, 0.3f);
                    r = 0.34f; zf = 0.55f; zb = -0.5f; tw = 0.05f;
                    mb.Box(new Vector3(-0.025f, 0.4f, -0.45f), new Vector3(0.025f, 0.45f, 0.45f), 0, 0, 1, 1, 1);       // alt boru
                    mb.Box(new Vector3(-0.025f, 0.75f, -0.2f), new Vector3(0.025f, 0.8f, 0.42f), 0, 0, 1, 1, 1);        // ust boru
                    mb.Box(new Vector3(-0.025f, 0.4f, -0.22f), new Vector3(0.025f, 0.9f, -0.17f), 0, 0, 1, 1, 1);       // sele borusu
                    mb.Box(new Vector3(-0.1f, 0.9f, -0.28f), new Vector3(0.1f, 0.95f, -0.1f), 1, 1, 1, 1, 1);           // sele
                    mb.Box(new Vector3(-0.025f, 0.35f, 0.45f), new Vector3(0.025f, 1.0f, 0.5f), 2, 2, 1, 1, 1);         // catal
                    mb.Box(new Vector3(-0.3f, 1.0f, 0.42f), new Vector3(0.3f, 1.03f, 0.47f), 1, 1, 1, 1, 1);            // gidon
                    mb.Box(new Vector3(-0.12f, 0.35f, -0.05f), new Vector3(0.12f, 0.38f, 0.05f), 2, 2, 1, 1, 1);        // pedal
                    break;
                case "p_tir":
                    paint = new Color(0.12f, 0.32f, 0.75f);
                    r = 0.52f; zf = 4.6f; zb = -3.8f; wx = 1.05f; tw = 0.35f;
                    mb.Box(new Vector3(-1.25f, 0.55f, 3.1f), new Vector3(1.25f, 3.1f, 5.6f), 0, 0, 1, 1, 1);            // kabin
                    mb.Box(new Vector3(-1.2f, 2.0f, 5.6f), new Vector3(1.2f, 2.9f, 5.62f), 3, 3, 1, 1, 1);              // on cam
                    mb.Box(new Vector3(-1.1f, 0.4f, 5.6f), new Vector3(1.1f, 1.2f, 5.75f), 2, 2, 1, 1, 1);              // izgara
                    mb.Box(new Vector3(-0.6f, 0.5f, 1.6f), new Vector3(0.6f, 1.0f, 3.1f), 1, 1, 1, 1, 1);               // sasi
                    mb.Box(new Vector3(-1.3f, 1.0f, -6.4f), new Vector3(1.3f, 3.9f, 2.6f), 1, 1, 1, 1, 1);              // dorse
                    mb.Box(new Vector3(-1.32f, 1.1f, -6.3f), new Vector3(1.32f, 3.8f, 2.5f), 0, 0, 1, 1, 1);            // dorse renk
                    mb.Box(new Vector3(0.9f, 3.1f, 4.2f), new Vector3(1.05f, 4.2f, 4.35f), 2, 2, 1, 1, 1);              // egzoz bacasi
                    for (int a = 0; a < 2; a++)
                        for (int s = -1; s <= 1; s += 2)
                            mb.AddMesh(Wheel(r, tw), Matrix4x4.Translate(new Vector3(s * 1.05f, r, -5.0f + a * 1.15f)), 1);
                    break;
                case "p_cekici":
                    paint = new Color(0.95f, 0.6f, 0.08f);
                    r = 0.45f; zf = 2.5f; zb = -1.9f; wx = 0.95f; tw = 0.3f;
                    mb.Box(new Vector3(-1.1f, 0.5f, 1.2f), new Vector3(1.1f, 2.6f, 3.4f), 0, 0, 1, 1, 1);               // kabin
                    mb.Box(new Vector3(-1.05f, 1.6f, 3.4f), new Vector3(1.05f, 2.4f, 3.42f), 3, 3, 1, 1, 1);            // cam
                    mb.Box(new Vector3(-1.15f, 0.9f, -3.6f), new Vector3(1.15f, 1.15f, 1.15f), 1, 1, 1, 1, 1);          // kasa
                    mb.Box(new Vector3(-0.15f, 1.15f, -3.4f), new Vector3(0.15f, 2.8f, -3.1f), 2, 2, 1, 1, 1);          // vinc
                    mb.Box(new Vector3(-0.5f, 2.6f, 2.0f), new Vector3(0.5f, 2.8f, 2.4f), 3, 3, 1, 1, 1);               // tepe lambasi
                    break;
            }
            // binici (sadece surulurken gorunur)
            if (TwoWheel(model))
            {
                GameObject rider = new GameObject("binici");
                rider.transform.SetParent(body.transform, false);
                MeshBuilder rb = new MeshBuilder(2);
                float sy = model == "p_scooter" ? 0.8f : 0.9f, sz = model == "p_motor" ? -0.35f : -0.4f;
                rb.Box(new Vector3(-0.18f, sy, sz - 0.12f), new Vector3(0.18f, sy + 0.62f, sz + 0.14f), 0, 0, 1, 1, 1);
                rb.AddMesh(Prims.LowSphere(), Matrix4x4.TRS(new Vector3(0, sy + 0.82f, sz + 0.05f), Quaternion.identity, Vector3.one * 0.3f), 1);
                rb.Box(new Vector3(-0.32f, sy + 0.42f, sz + 0.1f), new Vector3(0.32f, sy + 0.52f, sz + 0.55f), 0, 0, 1, 1, 1);
                rb.Box(new Vector3(-0.17f, sy - 0.05f, sz - 0.05f), new Vector3(0.17f, sy + 0.08f, sz + 0.45f), 0, 0, 1, 1, 1);
                rider.AddComponent<MeshFilter>().sharedMesh = rb.Build("binici");
                rider.AddComponent<MeshRenderer>().sharedMaterials = new[] { M(new Color(0.15f, 0.17f, 0.22f)), M(new Color(0.9f, 0.2f, 0.15f), 0.2f, 0.8f) };
                rider.SetActive(false);
            }
            body.AddComponent<MeshFilter>().sharedMesh = mb.Build(model);
            body.AddComponent<MeshRenderer>().sharedMaterials = new[] { M(paint, 0.4f, 0.65f), M(new Color(0.08f, 0.08f, 0.09f), 0.1f, 0.3f), M(new Color(0.8f, 0.8f, 0.84f), 0.9f, 0.8f), M(new Color(0.15f, 0.2f, 0.25f), 0.2f, 0.9f) };
            bool two = TwoWheel(model);
            AddWheel(go, "wheel-front-left", new Vector3(-wx, r, zf), r, tw, two ? wx : 0f, true, tire, rim);
            AddWheel(go, "wheel-front-right", new Vector3(wx, r, zf), r, tw, 0f, !two, tire, rim);
            AddWheel(go, "wheel-back-left", new Vector3(-wx, r, zb), r, tw, two ? wx : 0f, true, tire, rim);
            AddWheel(go, "wheel-back-right", new Vector3(wx, r, zb), r, tw, 0f, !two, tire, rim);
            return go;
        }
    }

    /// <summary>Iki tekerli: dik durur, virajda yatar, surucu gorunur; bisiklette motor sesi yok.</summary>
    public class IkiTeker : MonoBehaviour
    {
        Vehicle v;
        Transform body, rider;
        float lean;
        Quaternion baseRot = Quaternion.identity;

        void Start()
        {
            v = GetComponent<Vehicle>();
            body = transform.Find("body");
            if (body != null) baseRot = body.localRotation;
            if (body != null) rider = body.Find("binici");
            if (v != null && v.def != null && v.def.model == "p_bisiklet") v.engineVolMul = 0f;
            if (v != null && v.def != null && v.def.model == "p_scooter") v.enginePitchMul = 1.5f;
        }

        void FixedUpdate()
        {
            if (v == null || v.rb == null || v.rb.isKinematic) return;
            // dik tutma: sadece yanal (ileri eksen etrafinda) donmeyi duzelt
            Vector3 f = transform.forward;
            Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
            Vector3 roll = Vector3.Project(axis, f);
            Vector3 rollVel = Vector3.Project(v.rb.angularVelocity, f);
            v.rb.AddTorque((roll * 40f - rollVel * 6f) * v.rb.mass, ForceMode.Force);
        }

        void LateUpdate()
        {
            if (v == null || body == null) return;
            if (rider != null) rider.gameObject.SetActive(v.isPlayer || v.remote);
            float want = -v.SteerAngle / Mathf.Max(1f, v.def.steer) * Mathf.Clamp01(v.Speed / 12f) * 28f;
            lean = Mathf.Lerp(lean, want, Time.deltaTime * 6f);
            body.localRotation = Quaternion.AngleAxis(lean, Vector3.forward) * baseRot;
        }
    }
}
