using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// BETA ozellikler (sadece OFFLINE; online odaya girince kendiliginden kapanir):
    /// kokpit kamerasi, ragdoll (sert carpismada firlama), su fizigi (denize girme), romork.
    /// Ayarlar > BETA'dan acilir; "Hata bildir" kurucunun gelen kutusuna gider.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class Beta : MonoBehaviour
    {
        public static Beta I;
        public static bool Cockpit { get { return PlayerPrefs.GetInt("beta_kokpit", 0) == 1 && !Online.InRoom; } }
        public static bool Ragdoll { get { return PlayerPrefs.GetInt("beta_ragdoll", 0) == 1 && !Online.InRoom; } }
        public static bool Water { get { return PlayerPrefs.GetInt("beta_su", 0) == 1 && !Online.InRoom; } }
        public static bool Trailer { get { return PlayerPrefs.GetInt("beta_romork", 0) == 1 && !Online.InRoom; } }
        public static void Toggle(string key) { PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) == 1 ? 0 : 1); PlayerPrefs.Save(); }

        // ragdoll
        GameObject rag; float ragT; Vector3 lastVel; Vehicle velCar;
        // su
        Collider[] seaWalls; bool wallsOff; float floodT;
        // romork
        GameObject trailer; Vehicle trailerCar;
        public static Rect trailerBtn = new Rect(-1, -1, 0, 0);

        void Awake() { I = this; }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.city == null || g.cam == null) return;
            // kokpit kamerasi
            if (Cockpit && g.inCar && g.car != null && g.state == GameState.Playing && rag == null)
            {
                Vehicle v = g.car;
                Vector3 eye = v.transform.TransformPoint(new Vector3(-v.width * 0.18f, v.roofY * 0.78f, v.length * 0.04f));
                g.cam.transform.position = eye;
                g.cam.transform.rotation = Quaternion.LookRotation(v.transform.forward, v.transform.up);
                g.cam.nearClipPlane = 0.05f;
                g.cam.fieldOfView = 72f;
            }
            else if (g.cam.nearClipPlane < 0.1f) g.cam.nearClipPlane = 0.3f;
            // ragdoll kamera takibi
            if (rag != null)
            {
                Vector3 c = rag.transform.position;
                g.cam.transform.position = Vector3.Lerp(g.cam.transform.position, c + new Vector3(0f, 3f, -6f), Time.deltaTime * 4f);
                g.cam.transform.rotation = Quaternion.LookRotation(c - g.cam.transform.position);
            }
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            RagdollTick(g);
            WaterTick(g);
            TrailerTick(g);
        }

        // ---------------------------------------------------------------- ragdoll
        void RagdollTick(Game g)
        {
            if (rag != null)
            {
                ragT -= Time.deltaTime;
                if (ragT <= 0f)
                {
                    Vector3 p = rag.transform.position;
                    Destroy(rag); rag = null;
                    g.player.gameObject.SetActive(true);
                    g.player.Teleport(new Vector3(p.x, Roads.GroundAt(p) + 0.2f, p.z), g.player.transform.eulerAngles.y);
                    g.rig.SnapBehind();
                }
                return;
            }
            if (!Ragdoll || !g.inCar || g.car == null || g.state != GameState.Playing) { velCar = null; return; }
            Vehicle v = g.car;
            if (v.rb == null) return;
            Vector3 vel = v.rb.velocity;
            if (velCar == v)
            {
                float dv = (lastVel - vel).magnitude;
                if (dv > 16f && lastVel.magnitude > 18f) Launch(g, v, lastVel);
            }
            velCar = v; lastVel = vel;
        }

        void Launch(Game g, Vehicle v, Vector3 vel)
        {
            Vector3 start = v.transform.position + Vector3.up * (v.roofY + 0.6f);
            g.ExitCar(true);
            g.player.gameObject.SetActive(false);
            rag = new GameObject("ragdoll");
            rag.transform.position = start;
            Material skin = Mats.Color(new Color(0.85f, 0.65f, 0.5f)), cloth = Mats.Color(new Color(0.2f, 0.3f, 0.6f));
            Rigidbody torso = Part(rag.transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.45f, 0.4f, 0.3f), cloth, 30f);
            Rigidbody head = Part(rag.transform, PrimitiveType.Sphere, new Vector3(0, 0.62f, 0), Vector3.one * 0.28f, skin, 5f);
            Joint(head, torso);
            for (int s = -1; s <= 1; s += 2)
            {
                Rigidbody arm = Part(rag.transform, PrimitiveType.Capsule, new Vector3(s * 0.38f, 0.15f, 0), new Vector3(0.14f, 0.3f, 0.14f), cloth, 4f);
                Joint(arm, torso);
                Rigidbody leg = Part(rag.transform, PrimitiveType.Capsule, new Vector3(s * 0.14f, -0.7f, 0), new Vector3(0.17f, 0.4f, 0.17f), cloth, 8f);
                Joint(leg, torso);
            }
            foreach (Rigidbody rb in rag.GetComponentsInChildren<Rigidbody>()) rb.velocity = vel * 0.8f + Vector3.up * 4f;
            torso.AddTorque(Random.onUnitSphere * 40f, ForceMode.VelocityChange);
            ragT = 4f;
            g.Message(Loc.T("Uçtun! (BETA ragdoll)"), 2f);
        }

        static Rigidbody Part(Transform root, PrimitiveType t, Vector3 lp, Vector3 s, Material m, float mass)
        {
            GameObject o = GameObject.CreatePrimitive(t);
            o.transform.SetParent(root, false);
            o.transform.localPosition = lp;
            o.transform.localScale = s;
            o.GetComponent<Renderer>().sharedMaterial = m;
            Rigidbody rb = o.AddComponent<Rigidbody>();
            rb.mass = mass; rb.drag = 0.1f; rb.angularDrag = 0.5f;
            return rb;
        }

        static void Joint(Rigidbody a, Rigidbody b)
        {
            CharacterJoint j = a.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = b;
            j.enablePreprocessing = false;
        }

        // ---------------------------------------------------------------- su
        static bool InSea(Vector3 p)
        {
            float sea = City.TownR(3) + City.TOWN_ROAD + 18f;
            if (p.x < sea) return false;
            if (p.x < City.BEACH_X1 && p.z > City.BEACH_Z0 && p.z < City.BEACH_Z1) return false;
            if (City.OnIsland(p)) return false;
            if (Mathf.Abs(p.x - (City.IslandC.x - City.ISL_HX - 16f)) < 20f && Mathf.Abs(p.z - City.IslandC.z) < 10f) return false;   // ada iskelesi
            return p.y < 1.2f;
        }

        void WaterTick(Game g)
        {
            bool want = Water;
            if (want != wallsOff)
            {
                wallsOff = want;
                if (seaWalls == null && City.I != null)
                {
                    Transform w = City.I.transform.Find("deniz_duvari");
                    if (w != null) seaWalls = w.GetComponents<Collider>();
                }
                if (seaWalls != null) foreach (Collider c in seaWalls) if (c != null) c.enabled = !want;
            }
            if (!want) return;
            Vehicle v = g.inCar ? g.car : null;
            if (v != null && v.rb != null && InSea(v.transform.position))
            {
                // yuzer gibi sallanir, yavaslar, bir sure sonra motor su alir
                v.rb.velocity *= 1f - Time.deltaTime * 1.4f;
                v.rb.AddForce(Vector3.up * v.rb.mass * (4f + Mathf.Sin(Time.time * 2.2f) * 2f), ForceMode.Force);
                v.rb.AddTorque(v.transform.forward * Mathf.Sin(Time.time * 1.7f) * v.rb.mass * 0.6f);
                floodT += Time.deltaTime;
                if (Random.value < 0.3f) FX.Smoke(v.transform.position + Random.insideUnitSphere * 1.5f);
                if (floodT > 7f && v.engineOn) { v.engineOn = false; g.Message(Loc.T("Motor su aldı! (BETA su fiziği)"), 2.5f); }
            }
            else floodT = Mathf.Max(0f, floodT - Time.deltaTime);
        }

        // ---------------------------------------------------------------- romork
        public void ToggleTrailer()
        {
            Game g = Game.I;
            if (trailer != null) { Destroy(trailer); trailer = null; trailerCar = null; return; }
            if (g == null || !g.inCar || g.car == null || g.car.rb == null) return;
            Vehicle v = g.car;
            trailerCar = v;
            Vector3 back = v.transform.TransformPoint(new Vector3(0f, 0.6f, v.body.min.z - 2.4f));
            trailer = new GameObject("romork");
            trailer.transform.SetPositionAndRotation(back, v.transform.rotation);
            GameObject box = Prims.Part(PrimitiveType.Cube, trailer.transform, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.9f, 3.2f), Mats.Color(new Color(0.75f, 0.75f, 0.78f), 0.4f, 0.5f), true);
            box.GetComponent<Collider>().sharedMaterial = new PhysicsMaterial { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject w = Prims.Part(PrimitiveType.Cylinder, trailer.transform, new Vector3(s * 0.95f, 0.32f, 0), new Vector3(0.62f, 0.12f, 0.62f), Mats.Color(Color.black), false);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Prims.Part(PrimitiveType.Cube, trailer.transform, new Vector3(0, 0.45f, 2.1f), new Vector3(0.12f, 0.12f, 1.2f), Mats.Color(Color.gray), false);
            Rigidbody rb = trailer.AddComponent<Rigidbody>();
            rb.mass = 350f; rb.drag = 0.05f; rb.angularDrag = 1f;
            rb.centerOfMass = new Vector3(0, 0.2f, -0.2f);
            ConfigurableJoint j = trailer.AddComponent<ConfigurableJoint>();
            j.connectedBody = v.rb;
            j.anchor = new Vector3(0, 0.45f, 2.7f);
            j.autoConfigureConnectedAnchor = true;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            j.angularXMotion = ConfigurableJointMotion.Limited; j.angularYMotion = ConfigurableJointMotion.Limited; j.angularZMotion = ConfigurableJointMotion.Limited;
            SoftJointLimit lim = new SoftJointLimit { limit = 15f };
            j.lowAngularXLimit = new SoftJointLimit { limit = -15f }; j.highAngularXLimit = lim;
            j.angularYLimit = new SoftJointLimit { limit = 75f }; j.angularZLimit = new SoftJointLimit { limit = 12f };
        }

        void TrailerTick(Game g)
        {
            if (trailer == null) return;
            if (!Trailer || trailerCar == null || Online.InRoom) { Destroy(trailer); trailer = null; trailerCar = null; return; }
            // tekerlek gibi: yana kaymayi azalt
            Rigidbody rb = trailer.GetComponent<Rigidbody>();
            Vector3 side = Vector3.Project(rb.velocity, trailer.transform.right);
            rb.AddForce(-side * rb.mass * 6f, ForceMode.Force);
        }

        GUIStyle bs;

        void OnGUI()
        {
            trailerBtn = new Rect(-1, -1, 0, 0);
            Game g = Game.I;
            if (g == null || g.state != GameState.Playing || !g.inCar || !Trailer || Hud.hideAll) return;
            float S = Screen.height / 720f;
            if (bs == null || bs.fontSize != (int)(15 * S)) bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(15 * S), fontStyle = FontStyle.Bold };
            trailerBtn = new Rect(18 * S, 306 * S, 230 * S, 40 * S);
            if (GUI.Button(trailerBtn, trailer != null ? Loc.T("RÖMORKU ÇIKAR") : Loc.T("RÖMORK TAK (BETA)"), bs)) ToggleTrailer();
        }
    }
}
