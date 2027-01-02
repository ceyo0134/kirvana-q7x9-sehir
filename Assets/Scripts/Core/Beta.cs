using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// BETA ozellikler (herkese acik; online odada da calisir, ayrica herkes kendi ekraninda gorur):
    /// su fizigi (denize girme), romork. Sert kazada firlama artik ana oyunda (Ayarlar > Erisim'den kapatilabilir).
    /// Ayarlar > BETA'dan acilir; "Hata bildir" kurucunun gelen kutusuna gider.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class Beta : MonoBehaviour
    {
        public static Beta I;
        public static bool Water { get { return PlayerPrefs.GetInt("beta_su", 0) == 1; } }
        public static bool Trailer { get { return PlayerPrefs.GetInt("beta_romork", 0) == 1; } }
        public static void Toggle(string key) { PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) == 1 ? 0 : 1); PlayerPrefs.Save(); }

        // ragdoll
        GameObject rag; Transform ragGovde; float ragT, ragCd; Vector3 lastVel; Vehicle velCar;
        // su
        Collider[] seaWalls; bool wallsOff; float floodT;
        // romork
        GameObject trailer; Vehicle trailerCar;
        public static Rect trailerBtn = new Rect(-1, -1, 0, 0);

        void Awake()
        {
            I = this;
            // eski beta kokpiti kalkti: acik birakmis olanlar yeni ic kameraya gecer
            if (PlayerPrefs.GetInt("beta_kokpit", 0) == 1) { PlayerPrefs.DeleteKey("beta_kokpit"); if (!CameraRig.inside) CameraRig.ToggleInside(); PlayerPrefs.Save(); }
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (g == null || g.city == null || g.cam == null) return;
            // ragdoll kamera takibi
            if (rag != null)
            {
                Vector3 c = RagPos;
                Vector3 geri = Quaternion.Euler(0f, g.rig.yaw, 0f) * new Vector3(0f, 2.2f, -5f);
                RaycastHit rh;
                if (Physics.Raycast(c + Vector3.up * 0.4f, geri.normalized, out rh, geri.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && rh.rigidbody == null) geri = geri.normalized * Mathf.Max(1f, rh.distance - 0.3f);
                g.cam.transform.position = Vector3.Lerp(g.cam.transform.position, c + geri, 1f - Mathf.Exp(-Time.deltaTime * 6f));
                g.cam.transform.rotation = Quaternion.Slerp(g.cam.transform.rotation, Quaternion.LookRotation(c + Vector3.up * 0.3f - g.cam.transform.position), 1f - Mathf.Exp(-Time.deltaTime * 10f));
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
        Vector3 RagPos { get { return ragGovde != null ? ragGovde.position : rag.transform.position; } }

        void RagdollTick(Game g)
        {
            ragCd -= Time.deltaTime;
            if (rag != null)
            {
                ragT -= Time.deltaTime;
                // oyun baska yere gecti (hastane, menu, araba): bekletmeden bitir
                if (ragT <= 0f || g.inCar || g.state == GameState.Title)
                {
                    Vector3 p = RagPos;
                    Destroy(rag); rag = null; ragGovde = null;
                    g.player.gameObject.SetActive(true);
                    if (!g.inCar && g.state == GameState.Playing && g.health > 0f)
                    {
                        g.player.Teleport(new Vector3(p.x, Roads.GroundAt(p) + 0.2f, p.z), g.player.transform.eulerAngles.y);
                        g.rig.SnapBehind();
                    }
                }
                return;
            }
            if (!Ayarlar.firlama || !g.inCar || g.car == null || g.state != GameState.Playing) { velCar = null; return; }
            Vehicle v = g.car;
            if (v.rb == null || v.rb.isKinematic) { velCar = null; return; }
            Vector3 vel = v.rb.velocity;
            if (velCar == v && ragCd <= 0f && !g.NoDamage && !(Story.I != null && Story.I.active) && !(Isler.I != null && Isler.I.job != Isler.Job.None))
            {
                // ~65 km/s ustunde, hizin buyuk kismi bir anda kaybolursa (duvar, direk, kafa kafaya)
                float dv = (Util.Flat(lastVel) - Util.Flat(vel)).magnitude;
                if (lastVel.magnitude > 18f && dv > 13f && Time.time - v.lastHitTime < 0.3f) Launch(g, v, lastVel);
            }
            velCar = v; lastVel = vel;
        }

        static Transform Kemik(Transform kok, string ad)
        {
            foreach (Transform t in kok.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
            return null;
        }

        /// <summary>Surucu on camdan firlar: oyuncunun kendi karakteri, eklemleri gevsek.</summary>
        void Launch(Game g, Vehicle v, Vector3 vel)
        {
            Vector3 yon = Util.Flat(vel).normalized;
            Vector3 start = v.transform.position + Vector3.up * (v.roofY + 0.15f);
            Quaternion donus = Quaternion.LookRotation(yon) * Quaternion.Euler(65f, 0f, 0f);      // kafa onde
            g.ExitCar(true);
            g.player.gameObject.SetActive(false);
            ragCd = 12f; ragT = 4.2f;
            rag = new GameObject("firlayan");
            rag.transform.SetPositionAndRotation(start, donus);
            Person p = Karakter.Yap(rag.transform, Karakter.Ben, Account.I != null && Account.I.IsFounder, 42);
            p.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            if (p.anim != null) { p.anim.Stop(); p.anim.enabled = false; }
            p.enabled = false;
            Collider[] araba = v.GetComponentsInChildren<Collider>();
            Transform kalca = Kemik(p.transform, "Hips"), govde = Kemik(p.transform, "Torso"), kafa = Kemik(p.transform, "Head");
            if (govde == null) govde = Kemik(p.transform, "Abdomen");
            if (kalca != null && govde != null && kafa != null)
            {
                Rigidbody rk = Parca(kalca, null, 20f, 0.15f, kalca.position + (govde.position - kalca.position) * 0.35f);
                Rigidbody rg = Parca(govde, rk, 28f, 0.17f, Vector3.Lerp(govde.position, kafa.position, 0.45f));
                Parca(kafa, rg, 5f, 0.12f, kafa.position + (kafa.position - govde.position).normalized * 0.1f);
                foreach (string y in new[] { ".L", ".R" })
                {
                    Uzuv(p.transform, "UpperArm" + y, "LowerArm" + y, null, rg, 2.5f, 0.055f);
                    Uzuv(p.transform, "UpperLeg" + y, "LowerLeg" + y, "Foot" + y, rk, 8f, 0.075f);
                }
                ragGovde = govde;
            }
            else
            {
                // kemik adlari farkli bir karakter: tek parca yuvarlanir
                Rigidbody rb = rag.AddComponent<Rigidbody>(); rb.mass = 75f; rb.drag = 0.1f; rb.angularDrag = 0.6f;
                CapsuleCollider cc = rag.AddComponent<CapsuleCollider>(); cc.height = 1.75f; cc.radius = 0.28f;
            }
            foreach (Collider c in rag.GetComponentsInChildren<Collider>()) foreach (Collider a in araba) Physics.IgnoreCollision(c, a);
            foreach (Rigidbody rb in rag.GetComponentsInChildren<Rigidbody>()) { rb.velocity = Vector3.ClampMagnitude(vel, 32f) * 0.62f + Vector3.up * 4.5f; rb.angularVelocity = v.transform.right * 4f; }
            Sfx.Play(Sfx.crash, start, 0.8f);
            g.HurtPlayer(Mathf.Clamp(vel.magnitude * 0.9f, 15f, 45f));
            g.Message(Loc.T("Camdan fırladın!"), 2f);
        }

        void Uzuv(Transform kok, string ust, string alt, string uc, Rigidbody bagli, float kg, float r)
        {
            Transform a = Kemik(kok, ust), b = Kemik(kok, alt), c = uc != null ? Kemik(kok, uc) : null;
            if (a == null || b == null) return;
            Rigidbody ra = Parca(a, bagli, kg, r, Vector3.Lerp(a.position, b.position, 0.5f), b.position);
            Vector3 son = c != null ? c.position : b.position + (b.position - a.position) * 0.95f;
            Parca(b, ra, kg * 0.6f, r * 0.85f, Vector3.Lerp(b.position, son, 0.5f), son);
        }

        /// <summary>Kemige fizik: govdede kure, kol ve bacakta kapsul.</summary>
        static Rigidbody Parca(Transform k, Rigidbody bagli, float kg, float r, Vector3 merkez, Vector3? uc = null)
        {
            float olcek = Mathf.Max(1e-4f, Mathf.Abs(k.lossyScale.y));      // fbx kemikleri farkli olcekte olabilir
            GameObject o = new GameObject("carpisma") { layer = City.LayerPeople };
            o.transform.SetParent(k, true);
            o.transform.position = merkez;
            if (uc.HasValue)
            {
                Vector3 d = uc.Value - k.position;
                o.transform.rotation = d.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, d) : k.rotation;
                CapsuleCollider c = o.AddComponent<CapsuleCollider>(); c.radius = r / olcek; c.height = Mathf.Max(r * 2f, d.magnitude) / olcek;
            }
            else { SphereCollider c = o.AddComponent<SphereCollider>(); c.radius = r / olcek; }
            Rigidbody rb = k.gameObject.AddComponent<Rigidbody>();
            rb.mass = kg; rb.drag = 0.08f; rb.angularDrag = 0.8f; rb.maxAngularVelocity = 12f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            if (bagli != null)
            {
                CharacterJoint j = k.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = bagli; j.enablePreprocessing = false; j.enableProjection = true;
                j.lowTwistLimit = new SoftJointLimit { limit = -35f }; j.highTwistLimit = new SoftJointLimit { limit = 35f };
                j.swing1Limit = new SoftJointLimit { limit = 55f }; j.swing2Limit = new SoftJointLimit { limit = 55f };
            }
            return rb;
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
            if (!Trailer || trailerCar == null) { Destroy(trailer); trailer = null; trailerCar = null; return; }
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
