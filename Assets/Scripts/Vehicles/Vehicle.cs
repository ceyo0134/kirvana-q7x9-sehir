#if UNITY_6000_0_OR_NEWER
using PhysMat = UnityEngine.PhysicsMaterial;
using PhysMatCombine = UnityEngine.PhysicsMaterialCombine;
#else
using PhysMat = UnityEngine.PhysicsMaterial;
using PhysMatCombine = UnityEngine.PhysicsMaterialCombine;
#endif
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Isin (raycast) suspansiyonlu arac fizigi. Oyuncu, trafik ve polis ayni sinifi kullanir.</summary>
    public class Vehicle : MonoBehaviour
    {
        public static readonly List<Vehicle> All = new List<Vehicle>();
        public CarDef def;
        public Rigidbody rb;
        [System.NonSerialized] public LODGroup lodGroup;
        [System.NonSerialized] public int lodForced = -1;
        [System.NonSerialized] public bool lodPinned;   // test galerisi: LOD butcesi dokunmaz
        public bool isPlayer, isPolice, isParked;
        public bool engineOn = true;
        public float health = 1000f;
        // girdiler
        public float throttle, brake, steer, handbrake;
        public float sirenOn;
        public float dirt, dirtShown = -1f;   // kirlenme 0..1 (oto yikamada temizlenir)
        public float nitro = 1f;
        public bool nitroIn, exploded;
        [System.NonSerialized] public bool remote;   // online: baska oyuncunun arabasi / ortak trafik (binilmez, hasar almaz)
        [System.NonSerialized] public float netSpeed, netSteer, netSlip;   // online: uzaktaki arabanin teker hizi, direksiyon, kayma
        [System.NonSerialized] public Vector3 netVel;
        public float SlipAmount { get { float m = 0f; for (int i = 0; i < 4; i++) if (grounded[i] && !front[i]) m = Mathf.Max(m, skidK[i]); return m; } }
        public float airT, driftScore, driftIdle;
        float rearK = 1f;   // arka tutus carpani (drift: el freni / gaz ile kayma)
        // NFS Heat tarzi arcade drift: araba hizini koruyarak yana kayar (kayma acisi direksiyonla), kendi etrafinda donmez
        bool drifting;
        int dDir, lastG;
        float dExit, dSwitch, dHold, driftAng, dIn, steerIn;
        public bool Drifting { get { return drifting || (ceyo != null && ceyo.SlipAngle > 12f && Speed > 8f); } }
        public float DriftAngle { get { return drifting ? driftAng : (Drifting ? ceyo.SlipAngle : 0f); } }
        // modifiye: lastik dumani rengi (clear = gri), egzoz sesi, nitro verimi, oyuncunun kendi arabasi mi
        [System.NonSerialized] public Color smokeTint = Color.clear;
        [System.NonSerialized] public float camber;   // derece: tekerin ustu ice yatar (modifiye)
        [System.NonSerialized] public float enginePitchMul = 1f, engineVolMul = 1f, nitroEff = 1f;
        [System.NonSerialized] public bool owned;
        [System.NonSerialized] public int hornMode, tireType, gearCount = 5;   // modifiye: korna tipi, vites sayisi (ses)
        /// <summary>Lastik tipinin yagmura gore tutus carpani (yaris slick yagmurda kayar, yagmur lastigi tutar).</summary>
        float TireMul()
        {
            if (tireType == 0) return 1f;
            float rain = Mathf.Clamp01(Hava.Rain);
            if (tireType == 1) return Mathf.Lerp(1f, 0.8f, rain);
            if (tireType == 3) return Mathf.Lerp(1f, 1.13f, rain);
            return 1f;
        }
        public float SteerAngle { get { return steerAngle; } }
        MotorKimlik kimlik;
        /// <summary>Bu motorun vites sayisi (modifiye sanziman dahil); ses, fizik ve vites kolu ayni sayiyi kullanir.</summary>
        public int VitesSayisi { get { if (kimlik == null) kimlik = MotorKimlik.Al(def); return Mathf.Clamp((kimlik != null ? kimlik.vites : 5) + Mathf.Max(0, gearCount - 5), 3, 9); } }
        /// <summary>Gostergeler icin: devir 0..1, devir/dk, kirmizi cizgi, vites (-1 = geri, 0 = bos).</summary>
        public float Devir01 { get { return motorSes != null ? motorSes.Rpm01 : 0f; } }
        public float DevirDk { get { return motorSes != null ? motorSes.Rpm : 0f; } }
        public float DevirMax { get { return motorSes != null ? motorSes.Red : 6500f; } }
        public int Vites { get { if (ForwardSpeed < -0.5f || (throttle < -0.1f && ForwardSpeed < 1f)) return -1; if (Speed < 0.4f && throttle < 0.05f) return 0; return motorSes != null ? motorSes.Vites : 1; } }

        float smokeT;
        Transform flameL, flameR;

        public Transform[] wheels = new Transform[4];
        public Vector3[] wheelPos = new Vector3[4];
        public float[] radius = new float[4];
        readonly float[] springLen = new float[4];
        readonly float[] spin = new float[4];
        readonly bool[] grounded = new bool[4];
        // lastik izi / duman
        readonly float[] skidK = new float[4];
        readonly Vector3[] skidP = new Vector3[4], skidN = new Vector3[4], skidLast = new Vector3[4];
        readonly bool[] skidOn = new bool[4];
        float puffAcc;
        bool[] front = new bool[4], driven = new bool[4];
        int drivenCount;
        public Bounds body;
        public float width, length, roofY;
        float steerAngle;
        const float REST = 0.22f;
        [System.NonSerialized] public CeyoCityCarGame.CeyoVehicleController ceyo;   // Ceyo Fizigi (sadece oyuncunun surdugu araba)
        float k, c, preload;
        AudioSource sirenSrc;
        MotorSes motorSes;
        Material lightA, lightB;
        float flipTimer;
        public float lastHitTime = -10f;
        public bool Grounded { get { return grounded[0] || grounded[1] || grounded[2] || grounded[3]; } }

        public float Speed { get { return rb != null ? rb.velocity.magnitude : 0f; } }
        public float ForwardSpeed { get { return rb != null ? Vector3.Dot(rb.velocity, transform.forward) : 0f; } }

        /// <summary>Tekrar oynatma (replay) hayaleti: fizik yok; tekerleri verilen hiz ve direksiyonla dondurur.</summary>
        public void GhostWheels(float dt, float fwd, float steerDeg)
        {
            steerAngle = steerDeg;
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null) continue;
                spin[i] += fwd / Mathf.Max(0.1f, radius[i]) * Mathf.Rad2Deg * dt;
                spin[i] = Mathf.Repeat(spin[i], 360f);
                wheels[i].localPosition = wheelPos[i];
                float cb = camber == 0f ? 0f : (wheelPos[i].x > 0f ? camber : -camber);
                wheels[i].localRotation = Quaternion.Euler(0f, front[i] ? steerAngle : 0f, 0f) * Quaternion.Euler(0f, 0f, cb) * Quaternion.Euler(spin[i], 0f, 0f);
            }
        }

        void Start()
        {
            // yansima probunda arac kendini gormesin
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = City.LayerCar;
        }


        // ---- ic kamera: camlari seffaf yap (ic karanlik gorunmesin) ----
        System.Collections.Generic.Dictionary<MeshRenderer, Material[]> glassOrig;
        Material glassClear;
        public void InteriorView(bool on)
        {
            if (on)
            {
                CarMeta cm = GetComponent<CarMeta>();
                if (cm == null || cm.glass == null || cm.glass.Length == 0) return;
                glassOrig = new System.Collections.Generic.Dictionary<MeshRenderer, Material[]>();
                foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] ms = r.sharedMaterials;
                    bool ch = false;
                    Material[] n = new Material[ms.Length];
                    for (int i = 0; i < ms.Length; i++)
                    {
                        n[i] = ms[i];
                        if (ms[i] == null) continue;
                        string nm = ms[i].name.Replace(" (Instance)", "");
                        if (System.Array.IndexOf(cm.glass, nm) < 0) continue;
                        if (glassClear == null || glassClear.shader != ms[i].shader)
                        {
                            glassClear = new Material(ms[i]);
                            Color c = glassClear.color; c.a = 0f; glassClear.color = c;
                            if (glassClear.HasProperty("_Glossiness")) glassClear.SetFloat("_Glossiness", 0f);
                            if (glassClear.HasProperty("_Metallic")) glassClear.SetFloat("_Metallic", 0f);
                            glassClear.DisableKeyword("_EMISSION");
                        }
                        n[i] = glassClear; ch = true;
                    }
                    if (ch) { glassOrig[r] = ms; r.sharedMaterials = n; }
                }
            }
            else if (glassOrig != null)
            {
                foreach (var kv in glassOrig) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
                glassOrig = null;
            }
        }

        public void Init(CarDef d)
        {
            bornT = Time.time;
            def = d;
            isPolice = d.role == CarRole.Police;
            string[] names = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };
            for (int i = 0; i < 4; i++)
            {
                Transform w = transform.Find(names[i]);
                wheels[i] = w;
                wheelPos[i] = w != null ? w.localPosition : new Vector3(i % 2 == 0 ? -0.8f : 0.8f, 0.33f, i < 2 ? 1.3f : -1.3f);
                float r = 0.33f;
                if (w != null)
                {
                    MeshFilter mf = w.GetComponentInChildren<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) r = Mathf.Max(mf.sharedMesh.bounds.extents.y, mf.sharedMesh.bounds.extents.z);
                }
                radius[i] = Mathf.Clamp(r, 0.2f, 0.7f);
                front[i] = i < 2;
                driven[i] = d.drive == 1 || (d.drive == 0 && i >= 2) || (d.drive == 2 && i < 2);
                if (driven[i]) drivenCount++;
                springLen[i] = REST;
            }
            Transform b = transform.Find("body");
            MeshFilter bmf = b != null ? b.GetComponent<MeshFilter>() : null;
            body = bmf != null && bmf.sharedMesh != null ? bmf.sharedMesh.bounds : new Bounds(new Vector3(0, 0.8f, 0), new Vector3(1.9f, 1.4f, 4.3f));
            width = body.size.x;
            length = body.size.z;
            roofY = body.max.y;

            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = d.mass;
            rb.drag = 0.02f;
            rb.angularDrag = 0.5f;
            rb.maxAngularVelocity = 8f;
            float bottom = Mathf.Max(0.32f, radius[0] * 0.95f);
            BoxCollider bc = gameObject.AddComponent<BoxCollider>();
            bc.sharedMaterial = SlideMat;
            float top = Mathf.Max(bottom + 0.4f, body.max.y * 0.94f);
            bc.center = new Vector3(body.center.x, (bottom + top) * 0.5f, body.center.z);
            bc.size = new Vector3(width * 0.93f, top - bottom, length * 0.97f);
            rb.centerOfMass = new Vector3(0f, Mathf.Min(0.45f, bottom * 0.9f), body.center.z * 0.3f);

            k = d.mass * 32f;
            c = 2f * Mathf.Sqrt(k * d.mass * 0.25f) * 0.38f;
            preload = d.mass * 9.81f * 0.25f;

            List<Transform> bp = new List<Transform>();
            if (b != null) bp.Add(b);
            Transform lod = transform.Find("lod1");
            if (lod != null) bp.Add(lod);
            Transform lodU = transform.Find("lod2"); if (lodU != null) bp.Add(lodU);
            bodyParts = bp.ToArray();
            bodyBasePos = new Vector3[bodyParts.Length];
            bodyBaseRot = new Quaternion[bodyParts.Length];
            for (int i = 0; i < bodyParts.Length; i++) { bodyBasePos[i] = bodyParts[i].localPosition; bodyBaseRot[i] = bodyParts[i].localRotation; }
            bodyPivot = new Vector3(body.center.x, Mathf.Max(0.3f, wheelPos[0].y), body.center.z);

            if (d.role == CarRole.Police) DressPolice(d.livery);
            else if (d.role == CarRole.Taxi && !d.livery) DressTaxi();
            lodGroup = GetComponent<LODGroup>();
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        /// <summary>Gorunen model (ozel body kit takiliyken kitli model, yoksa kendi modeli). Olcum onbellekleri bununla tutulur.</summary>
        [System.NonSerialized] public string visualModel;
        /// <summary>Yaylanan govde parcasi (ic kamera ve direksiyon buna uyar).</summary>
        public Transform Govde { get { return bodyParts != null && bodyParts.Length > 0 ? bodyParts[0] : null; } }
        public string VisualModel { get { return string.IsNullOrEmpty(visualModel) ? def.model : visualModel; } }

        /// <summary>
        /// Arabanin gorunusunu baska bir prefab'in (ayni arabanin kitli hali) gorunusuyle degistirir:
        /// govde, uzak model, tekerler, teker konumlari, carpisma kutusu, LOD ve CarMeta. Fizik ayarlari ayni kalir.
        /// </summary>
        public bool SwapVisual(GameObject src, string model)
        {
            if (src == null) return false;
            CarDents cdn = GetComponent<CarDents>(); if (cdn != null) cdn.ResetVisual();
            // govde salinimini sifirla
            if (bodyParts != null)
                for (int i = 0; i < bodyParts.Length; i++)
                    if (bodyParts[i] != null) { bodyParts[i].localPosition = bodyBasePos[i]; bodyParts[i].localRotation = bodyBaseRot[i]; }
            List<Renderer> lod0 = new List<Renderer>(), lod1 = new List<Renderer>(); lod2Tmp.Clear();
            foreach (Transform sc in src.transform) CopyNode(sc, transform, lod0, lod1);
            // kaynakta olmayan gorunur parcalari gizle (mod parcalari once temizlenmis olmali)
            foreach (Transform c in transform)
                if (src.transform.Find(c.name) == null)
                {
                    MeshRenderer r = c.GetComponent<MeshRenderer>();
                    if (r != null && (c.name == "body" || c.name == "lod1" || c.name == "lod2" || c.name == "direksiyon" || c.name == "vites" || c.name == "elfren")) r.enabled = false;
                }
            string[] names = { "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right" };
            for (int i = 0; i < 4; i++)
            {
                Transform w = transform.Find(names[i]);
                if (w == null) continue;
                wheels[i] = w;
                wheelPos[i] = w.localPosition;
                MeshFilter mf = w.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) radius[i] = Mathf.Clamp(Mathf.Max(mf.sharedMesh.bounds.extents.y, mf.sharedMesh.bounds.extents.z), 0.2f, 0.7f);
            }
            Transform b = transform.Find("body");
            MeshFilter bmf = b != null ? b.GetComponent<MeshFilter>() : null;
            if (bmf != null && bmf.sharedMesh != null) body = bmf.sharedMesh.bounds;
            width = body.size.x; length = body.size.z; roofY = body.max.y;
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                float bottom = Mathf.Max(0.32f, radius[0] * 0.95f), top = Mathf.Max(bottom + 0.4f, body.max.y * 0.94f);
                bc.center = new Vector3(body.center.x, (bottom + top) * 0.5f, body.center.z);
                bc.size = new Vector3(width * 0.93f, top - bottom, length * 0.97f);
            }
            List<Transform> bp = new List<Transform>();
            if (b != null) bp.Add(b);
            Transform lt = transform.Find("lod1");
            if (lt != null) bp.Add(lt);
            Transform lu = transform.Find("lod2"); if (lu != null) bp.Add(lu);
            bodyParts = bp.ToArray();
            bodyBasePos = new Vector3[bodyParts.Length];
            bodyBaseRot = new Quaternion[bodyParts.Length];
            for (int i = 0; i < bodyParts.Length; i++) { bodyBasePos[i] = bodyParts[i].localPosition; bodyBaseRot[i] = bodyParts[i].localRotation; }
            bodyPivot = new Vector3(body.center.x, Mathf.Max(0.3f, wheelPos[0].y), body.center.z);
            // CarMeta (boya/jant/cam/far malzeme adlari) kaynaktan
            CarMeta sm = src.GetComponent<CarMeta>(), dm = GetComponent<CarMeta>();
            if (sm != null)
            {
                if (dm == null) dm = gameObject.AddComponent<CarMeta>();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(sm), dm);
            }
            // LOD grubu
            LODGroup sg = src.GetComponent<LODGroup>(), lg = GetComponent<LODGroup>();
            if (lg != null)
            {
                float h0 = 0.15f, h1 = 0.012f, h2 = 0.012f;
                if (sg != null) { LOD[] sl = sg.GetLODs(); if (sl.Length > 0) h0 = sl[0].screenRelativeTransitionHeight; if (sl.Length > 1) h1 = sl[1].screenRelativeTransitionHeight; if (sl.Length > 2) h2 = sl[2].screenRelativeTransitionHeight; }
                if (lod1.Count > 0 && lod2Tmp.Count > 0) lg.SetLODs(new[] { new LOD(h0, lod0.ToArray()), new LOD(h1, lod1.ToArray()), new LOD(h2, lod2Tmp.ToArray()) });
                else if (lod1.Count > 0) lg.SetLODs(new[] { new LOD(h0, lod0.ToArray()), new LOD(h1, lod1.ToArray()) });
                else lg.SetLODs(new[] { new LOD(h1, lod0.ToArray()) });
                lg.RecalculateBounds();
            }
            visualModel = model;
            return true;
        }

        static readonly List<Renderer> lod2Tmp = new List<Renderer>();
        static void CopyNode(Transform s, Transform parent, List<Renderer> lod0, List<Renderer> lod1)
        {
            Transform d = parent.Find(s.name);
            if (d == null)
            {
                d = new GameObject(s.name).transform;
                d.SetParent(parent, false);
            }
            d.localPosition = s.localPosition; d.localRotation = s.localRotation; d.localScale = s.localScale;
            MeshFilter smf = s.GetComponent<MeshFilter>();
            MeshRenderer smr = s.GetComponent<MeshRenderer>();
            if (smf != null && smr != null)
            {
                MeshFilter dmf = d.GetComponent<MeshFilter>(); if (dmf == null) dmf = d.gameObject.AddComponent<MeshFilter>();
                MeshRenderer dmr = d.GetComponent<MeshRenderer>(); if (dmr == null) dmr = d.gameObject.AddComponent<MeshRenderer>();
                dmf.sharedMesh = smf.sharedMesh;
                dmr.sharedMaterials = smr.sharedMaterials;
                dmr.enabled = true;
                dmr.shadowCastingMode = smr.shadowCastingMode;
                dmr.reflectionProbeUsage = smr.reflectionProbeUsage;
                if (s.name == "lod2") lod2Tmp.Add(dmr); else if (s.name == "lod1" || s.name == "lod1w") lod1.Add(dmr); else lod0.Add(dmr);
            }
            foreach (Transform sc in s) CopyNode(sc, d, lod0, lod1);
        }

        void Repaint(Color col)
        {
            Transform b = transform.Find("body");
            if (b == null) return;
            MeshRenderer mr = b.GetComponent<MeshRenderer>();
            if (mr == null) return;
            Material[] ms = mr.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].name.ToLower().Contains("body")) ms[i] = Mats.Color(col, 0.35f, 0.72f);
            mr.sharedMaterials = ms;
        }

        void DressPolice(bool livery)
        {
            lightA = Mats.EmitUnique(new Color(1f, 0.1f, 0.1f), 2f);
            lightB = Mats.EmitUnique(new Color(0.1f, 0.3f, 1f), 2f);
            float z = body.center.z - 0.1f;
            if (livery)
            {
                Prims.Part(PrimitiveType.Cube, transform, new Vector3(-0.22f, roofY + 0.04f, z), new Vector3(0.3f, 0.08f, 0.16f), lightA);
                Prims.Part(PrimitiveType.Cube, transform, new Vector3(0.22f, roofY + 0.04f, z), new Vector3(0.3f, 0.08f, 0.16f), lightB);
                return;
            }
            Repaint(new Color(0.93f, 0.94f, 0.96f));
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(0f, roofY + 0.06f, z), new Vector3(1.0f, 0.06f, 0.26f), Mats.Color(new Color(0.1f, 0.1f, 0.12f)));
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(-0.27f, roofY + 0.14f, z), new Vector3(0.42f, 0.12f, 0.22f), lightA);
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(0.27f, roofY + 0.14f, z), new Vector3(0.42f, 0.12f, 0.22f), lightB);
            // yan serit
            Material blue = Mats.Color(new Color(0.08f, 0.2f, 0.65f), 0.2f, 0.6f);
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(-width * 0.47f, body.center.y * 0.9f, body.center.z), new Vector3(0.03f, 0.16f, length * 0.62f), blue);
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(width * 0.47f, body.center.y * 0.9f, body.center.z), new Vector3(0.03f, 0.16f, length * 0.62f), blue);
        }

        void DressTaxi()
        {
            Repaint(new Color(0.98f, 0.78f, 0.08f));
            Prims.Part(PrimitiveType.Cube, transform, new Vector3(0f, roofY + 0.12f, body.center.z - 0.2f), new Vector3(0.7f, 0.22f, 0.3f), Mats.Emit(new Color(1f, 0.9f, 0.5f), 0.9f));
        }

        public void SetPlayer(bool p)
        {
            isPlayer = p;
            isParked = false;
            LODGroup lg = GetComponent<LODGroup>();
            if (lg != null) lg.ForceLOD(p ? 0 : -1);
            lodForced = p ? 0 : -1;
            rb.interpolation = p ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            rb.collisionDetectionMode = p ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            if (p && motorSes == null) motorSes = MotorSes.Kur(this);
            if (motorSes != null) motorSes.gameObject.SetActive(p);
            if (!p) { throttle = 0; steer = 0; brake = 0; handbrake = 1f; }
        }

        public void SetSiren(bool on)
        {
            if (!isPolice) return;
            if (on && sirenSrc == null)
            {
                sirenSrc = gameObject.AddComponent<AudioSource>();
                sirenSrc.clip = Sfx.siren;
                sirenSrc.loop = true;
                sirenSrc.spatialBlend = 1f;
                sirenSrc.minDistance = 8f;
                sirenSrc.maxDistance = 120f;
                sirenSrc.rolloffMode = AudioRolloffMode.Linear;
                sirenSrc.volume = 0.5f;
                sirenSrc.Play();
            }
            if (sirenSrc != null) { if (on && !sirenSrc.isPlaying) sirenSrc.Play(); if (!on) sirenSrc.Stop(); }
            sirenOn = on ? 1f : 0f;
        }

        void FixedUpdate()
        {
            if (rb == null || rb.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            Vector3 up = transform.up;
            float fwd = ForwardSpeed;
            float speedAbs = Mathf.Abs(fwd);
            // hizlandikca direksiyon acisi azalir: 50 km/s ~%50, 100 km/s ~%13 (yuksek hizda serit degistirirken savrulmasin)
            float maxSteer = def.steer * Mathf.Max(0.08f, 1f / (1f + (speedAbs / 11f) * (speedAbs / 11f)));
            if (!isPlayer) maxSteer = Mathf.Lerp(def.steer, def.steer * 0.28f, Mathf.Clamp01(speedAbs / 45f));
            // oyuncu: dokunmatik oklar direksiyonu birden 0->1 yapar; hizlandikca daha yavas kirilsin (serit degistirirken savrulmasin)
            if (isPlayer && !isParked)
            {
                float rate = Mathf.Lerp(5f, 2.2f, Mathf.Clamp01(speedAbs / 30f));
                float want = Mathf.Clamp(steer, -1f, 1f);
                steerIn = Mathf.MoveTowards(steerIn, want, dt * (Mathf.Abs(want) < Mathf.Abs(steerIn) || want * steerIn < 0f ? 7f : rate));
            }
            else steerIn = Mathf.Clamp(steer, -1f, 1f);
            // --- Ceyo Fizigi: oyuncu surerken CeyoVehicleController calisir ---
            bool wantCeyo = isPlayer && !isParked && !remote && CeyoKopru.On && health > 0f;
            if (wantCeyo && ceyo == null) ceyo = CeyoKopru.Attach(this, wheelPos, radius, front, VitesSayisi);
            else if (!wantCeyo && ceyo != null) CeyoKopru.Detach(this);
            if (ceyo != null && ceyo.enabled) { CeyoStep(dt, fwd, speedAbs); return; }
            // --- drift: govde kayma acisi, ters direksiyon destegi, arka tutus ---
            float beta = 0f;
            if (fwd > 3f)
            {
                Vector3 fv0 = Vector3.ProjectOnPlane(rb.velocity, up);
                if (fv0.sqrMagnitude > 9f) beta = Vector3.SignedAngle(transform.forward, fv0, up);
            }
            float ab = Mathf.Abs(beta);
            float steerTarget = steerIn * maxSteer;
            if (isPlayer && !isParked && ab > 6f)
            {
                // on tekerler gidis yonune doner (oyuncu ters direksiyon yapmasa da araba toparlanir)
                float w = Mathf.SmoothStep(0f, 1f, (ab - 6f) / 20f) * 0.65f;
                steerTarget = Mathf.Lerp(steerTarget, Mathf.Clamp(beta, -maxSteer, maxSteer), w);
            }
            if (isPlayer && !isParked) DriftEnter(dt, fwd, beta); else drifting = false;
            if (drifting) steerTarget = -dDir * Mathf.Min(driftAng * 0.7f, 32f);          // on tekerler kayma yonune (ters direksiyon gorunumu)
            steerAngle = Mathf.MoveTowards(steerAngle, steerTarget, 150f * dt);
            if (isPlayer && !isParked)
            {
                float rt = 1f;
                if (handbrake > 0.5f && speedAbs > 6f) rt = 0.45f;                                                  // el freni: arka kayar
                rearK = Mathf.MoveTowards(rearK, rt, dt * (rt < rearK ? 5f : 2.5f));
            }
            else rearK = 1f;

            float engine = 0f;
            if (engineOn && health > 0f)
            {
                if (throttle > 0f)
                {
                    float ratio = Mathf.Clamp01(fwd / def.maxSpeed);
                    engine = def.accel * def.mass * throttle * (1f - ratio * ratio);
                }
                else if (throttle < 0f)
                {
                    engine = fwd > -9f ? def.accel * def.mass * 0.55f * throttle : 0f;
                }
                if (nitroIn && nitro > 0f && fwd > -1f)
                {
                    float r2 = Mathf.Clamp01(fwd / (def.maxSpeed * 1.3f));
                    engine += def.accel * def.mass * 1.1f * (1f - r2 * r2);
                    nitro = Mathf.Max(0f, nitro - dt * 0.22f / Mathf.Max(0.5f, nitroEff));
                }
            }
            if (!nitroIn) nitro = Mathf.Min(1f, nitro + dt * 0.02f * nitroEff);
            if (shoveT > 0f) shoveT -= dt;
            int g = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 anchor = transform.TransformPoint(wheelPos[i] + Vector3.up * REST);
                RaycastHit hit;
                float maxLen = REST + radius[i] + 0.14f;
                if (Physics.Raycast(anchor, -up, out hit, maxLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    grounded[i] = true;
                    g++;
                    float sl = hit.distance - radius[i];
                    springLen[i] = sl;
                    float vUp = Vector3.Dot(rb.GetPointVelocity(anchor), up);
                    float load = preload + k * (REST - sl) - c * vUp;
                    load = Mathf.Clamp(load, 0f, def.mass * 9.81f * 2.2f);
                    rb.AddForceAtPosition(up * load, anchor);

                    Quaternion sr = Quaternion.AngleAxis(front[i] ? steerAngle : 0f, up);
                    Vector3 wf = Vector3.ProjectOnPlane(sr * transform.forward, hit.normal).normalized;
                    Vector3 wr = Vector3.ProjectOnPlane(sr * transform.right, hit.normal).normalized;
                    Vector3 cv = rb.GetPointVelocity(hit.point);
                    float vLat = Vector3.Dot(cv, wr), vLong = Vector3.Dot(cv, wf);
                    float hbIn = isParked ? 0f : handbrake;
                    float grip = def.grip * TireMul() * (front[i] ? 1f : (isPlayer ? rearK : (hbIn > 0.5f ? 0.38f : 1f)));
                    if (shoveT > 0f) grip *= 0.35f;                 // carpilan arac kayar (duvar gibi durmaz)
                    float fLat = -vLat * def.mass * 0.25f * 22f;
                    float fLong = 0f;
                    if (driven[i]) fLong += engine / drivenCount;
                    float brk = isParked ? Mathf.Min(brake, 0.3f) : brake;   // park halindeki araba itilebilir
                    if (shoveT > 0f) brk = 0f;
                    if (!front[i] && hbIn > 0.5f) brk = Mathf.Max(brk, 0.8f);
                    if (brk > 0f)
                    {
                        float bf = def.brake * def.mass * 0.25f * brk;
                        fLong -= Mathf.Sign(vLong) * Mathf.Min(bf, Mathf.Abs(vLong) * def.mass * 0.25f / dt);
                    }
                    fLong -= vLong * def.mass * 0.012f;
                    if (drifting) { fLat *= 0.1f; fLong = 0f; }     // drift: hizi ve yonu DriftTick yonetir
                    // kayma acisi buyudukce yanal tutus zirveden duser (gercek kayma hissi)
                    float alpha = Mathf.Atan2(Mathf.Abs(vLat), Mathf.Max(Mathf.Abs(vLong), 3f)) * Mathf.Rad2Deg;
                    float fall = Mathf.Lerp(1f, front[i] ? 0.93f : 0.9f, Mathf.SmoothStep(0f, 1f, (alpha - 12f) / 20f));
                    float maxF = load * grip * fall;
                    // kayma siddeti: yanal kayma, el freni, kilitli fren, patinaj
                    float sk = Mathf.Clamp01((Mathf.Abs(vLat) - 2.2f) / 5f);
                    if (!front[i] && hbIn > 0.5f && Mathf.Abs(vLong) > 3f) sk = Mathf.Max(sk, 0.75f);
                    if (brk > 0.9f && Mathf.Abs(vLong) > 9f) sk = Mathf.Max(sk, 0.45f);
                    if (isPlayer && driven[i] && throttle > 0.9f && engineOn && vLong > -1f && vLong < 5f && def.accel > 6f) sk = Mathf.Max(sk, 0.6f);
                    if (drifting) sk = Mathf.Max(sk, front[i] ? 0.3f : 0.85f);
                    skidK[i] = sk;
                    skidP[i] = hit.point;
                    skidN[i] = hit.normal;
                    Vector2 f = new Vector2(fLat, fLong);
                    if (f.sqrMagnitude > maxF * maxF) f = f.normalized * maxF;
                    rb.AddForceAtPosition(wr * f.x, hit.point + up * 0.3f);
                    rb.AddForceAtPosition(wf * f.y, hit.point + up * 0.05f);
                }
                else
                {
                    grounded[i] = false;
                    skidK[i] = 0f;
                    springLen[i] = Mathf.MoveTowards(springLen[i], REST + 0.12f, dt * 2f);
                }
            }
            if (drifting) DriftTick(dt, g);
            else if (isPlayer && !isParked && g >= 3 && handbrake < 0.5f && speedAbs > 8f && ab > 4f)
            {
                // denge kontrolu: araba istemeden yana kaymaya baslarsa savrulmayi sonumle (duz gidebilsin)
                float yaw = Vector3.Dot(rb.angularVelocity, up);
                float slipSign = Mathf.Sign(beta);
                float k2 = Mathf.SmoothStep(0f, 1f, (ab - 4f) / 12f);
                if (yaw * -slipSign > 0f) rb.AddTorque(-up * yaw * def.mass * 0.9f * k2);
                Vector3 lat = Vector3.Project(Vector3.ProjectOnPlane(rb.velocity, up), transform.right);
                rb.AddForce(-lat * def.mass * 1.2f * k2);
            }
            lastG = g;
            if (g >= 2 && isPlayer && ab > 35f && !drifting)
            {
                // fazla donmeyi (spin) sonumle
                float yaw = Vector3.Dot(rb.angularVelocity, up);
                rb.AddTorque(-up * yaw * def.mass * Mathf.SmoothStep(0f, 1f, (ab - 35f) / 35f));
            }
            if (g > 0)
                rb.AddForce(-up * speedAbs * def.mass * 0.03f);
            else
                rb.angularVelocity *= 0.995f;
            if (isPlayer)
            {
                if (g == 0) airT += dt;
                else
                {
                    if (airT > 0.9f && Game.I != null) Game.I.StuntLanded(airT, transform.up.y > 0.6f);
                    airT = 0f;
                }
                Vector3 fv = Vector3.ProjectOnPlane(rb.velocity, up);
                float slip = fv.magnitude > 1f ? Vector3.Angle(fv, transform.forward) : 0f;
                if (g >= 3 && speedAbs > 11f && slip > 14f && slip < 80f && fwd > 0f)
                {
                    driftScore += speedAbs * dt * (slip / 25f);
                    driftIdle = 0f;
                }
                else driftIdle += dt;
                if (driftIdle > 0.7f && driftScore > 0f)
                {
                    if (driftScore > 35f && Game.I != null) Game.I.DriftDone(driftScore);
                    driftScore = 0f;
                }
            }
            // hafif yalpa engelleme (anti-roll)
            if (g >= 2)
            {
                Vector3 av = rb.angularVelocity;
                Vector3 rollAxis = transform.forward;
                float roll = Vector3.Dot(av, rollAxis);
                rb.AddTorque(-rollAxis * roll * def.mass * 0.45f);
            }
            // govde hareketi icin yerel ivme
            Vector3 vel = rb.velocity;
            Vector3 acc = (vel - lastVel) / dt;
            lastVel = vel;
            groundedCount = g;
            Vector3 al = transform.InverseTransformDirection(acc);
            al.y = 0f;                                                  // yay titresimi (dikey) hesaba katilmaz
            if (g == 0 || al.sqrMagnitude > 1600f) al = Vector3.zero;  // havada / carpismada ani sicrama yok
            accLocal = Vector3.Lerp(accLocal, al, 0.15f);
        }

        // Ceyo Fizigi: girdileri aktar, nitro/kayma izi/havada kalma gibi oyun ozelliklerini koru
        void CeyoStep(float dt, float fwd, float speedAbs)
        {
            float thr = engineOn && health > 0f ? throttle : 0f;
            bool nit = engineOn && health > 0f && nitroIn && nitro > 0f && fwd > -1f;
            CeyoKopru.Doldur(ceyo.handling, def, VitesSayisi);              // modifiye / yagmur surerken de etki etsin
            ceyo.gripScale = TireMul() * (shoveT > 0f ? 0.6f : 1f);
            ceyo.SetInputs(steerIn, thr, brake, handbrake);
            steerAngle = ceyo.FrontSteerAngle;
            drifting = false;
            if (nit)
            {
                float r2 = Mathf.Clamp01(fwd / (def.maxSpeed * 1.3f));
                rb.AddForce(transform.forward * (def.accel * def.mass * 1.1f * (1f - r2 * r2)));
                nitro = Mathf.Max(0f, nitro - dt * 0.22f / Mathf.Max(0.5f, nitroEff));
            }
            if (!nitroIn) nitro = Mathf.Min(1f, nitro + dt * 0.02f * nitroEff);
            if (shoveT > 0f) shoveT -= dt;
            int g = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 pt, nr;
                bool on = ceyo.WheelContact(i, out pt, out nr);
                grounded[i] = on;
                float yay = on ? REST - (ceyo.Compression(i) - ceyo.handling.suspensionTravel * ceyo.handling.staticCompression) : REST + 0.1f;
                springLen[i] = Mathf.MoveTowards(springLen[i], yay, dt * 2.5f);
                if (on)
                {
                    g++;
                    skidK[i] = ceyo.WheelSlip01(i);
                    skidP[i] = pt; skidN[i] = nr;
                }
                else skidK[i] = 0f;
            }
            lastG = g;
            if (isPlayer)
            {
                if (g == 0) airT += dt;
                else
                {
                    if (airT > 0.9f && Game.I != null) Game.I.StuntLanded(airT, transform.up.y > 0.6f);
                    airT = 0f;
                }
                Vector3 fv = Vector3.ProjectOnPlane(rb.velocity, transform.up);
                float slip = fv.magnitude > 1f ? Vector3.Angle(fv, transform.forward) : 0f;
                if (g >= 3 && speedAbs > 11f && slip > 14f && slip < 80f && fwd > 0f) { driftScore += speedAbs * dt * (slip / 25f); driftIdle = 0f; }
                else driftIdle += dt;
                if (driftIdle > 0.7f && driftScore > 0f)
                {
                    if (driftScore > 35f && Game.I != null) Game.I.DriftDone(driftScore);
                    driftScore = 0f;
                }
            }
            Vector3 vel = rb.velocity;
            Vector3 acc = (vel - lastVel) / dt;
            lastVel = vel;
            groundedCount = g;
            Vector3 al = transform.InverseTransformDirection(acc);
            al.y = 0f;
            if (g == 0 || al.sqrMagnitude > 1600f) al = Vector3.zero;
            accLocal = Vector3.Lerp(accLocal, al, 0.15f);
        }

        void BodyMotion(float dt)
        {
            if (bodyParts == null || bodyParts.Length == 0 || dt <= 0f) return;
            if (!isPlayer && Game.I != null && Game.I.cam != null && (Game.I.cam.transform.position - transform.position).sqrMagnitude > 70f * 70f) return;
            // hedef acilar (derece): ileri ivme -> burun kalkar; fren/geri ivme -> burun egilir; viraj -> dis tarafa yatar
            // gercek arabalardaki gibi birkac derece: ~0.35 derece / (m/s^2)
            float tp = Mathf.Clamp(-accLocal.z * 0.35f, -3f, 3.5f);
            float tr = Mathf.Clamp(accLocal.x * 0.3f, -3.5f, 3.5f);
            if (exploded) { tp = 0f; tr = 0f; }
            const float w = 10f, z = 0.4f;     // yay: hafif salinimli (durunca bir kez sallanir)
            // kararli olmasi icin kucuk adimlarla (dusuk FPS'te de patlamaz)
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 30);
            float h = Mathf.Min(dt, 0.25f) / n;
            for (int k2 = 0; k2 < n; k2++)
            {
                pitchV += ((tp - pitch) * w * w - 2f * z * w * pitchV) * h;
                rollV += ((tr - roll) * w * w - 2f * z * w * rollV) * h;
                pitch += pitchV * h;
                roll += rollV * h;
            }
            pitch = Mathf.Clamp(pitch, -4.5f, 4.5f);
            roll = Mathf.Clamp(roll, -4.5f, 4.5f);
            Quaternion r = Quaternion.Euler(pitch, 0f, roll);
            for (int i = 0; i < bodyParts.Length; i++)
            {
                if (bodyParts[i] == null) continue;
                bodyParts[i].localRotation = r * bodyBaseRot[i];
                bodyParts[i].localPosition = bodyPivot + r * (bodyBasePos[i] - bodyPivot);
            }
        }

        void SkidTick(float dt)
        {
            Skids sk = Skids.I;
            if (remote) { RemoteSkid(sk, dt); return; }
            if (sk == null || rb == null || rb.isKinematic) return;
            Camera cm = Game.I != null ? Game.I.cam : null;
            if (cm == null || (cm.transform.position - transform.position).sqrMagnitude > (isPlayer ? 90f * 90f : 55f * 55f))
            {
                for (int i = 0; i < 4; i++) skidOn[i] = false;
                return;
            }
            Vector3 vel = rb.velocity;
            bool puff = false;
            puffAcc += dt * (isPlayer ? 26f : 14f);
            if (puffAcc >= 1f) { puffAcc -= 1f; puff = true; }
            for (int i = 0; i < 4; i++)
            {
                float k = skidK[i];
                if (k > 0.05f && grounded[i])
                {
                    // iz tekerin dis kenarinda degil, ortasinda: temas noktasi
                    Vector3 p = skidP[i];
                    if (!skidOn[i]) { skidLast[i] = p; skidOn[i] = true; }
                    else if (sk.Segment(skidLast[i], p, skidN[i], k)) skidLast[i] = p;
                    if (puff && k > 0.35f && (!front[i] || k > 0.7f)) sk.Puff(p, vel, k, smokeTint);
                }
                else skidOn[i] = false;
            }
        }

        // online arabada kayma izi ve dumani (fizik yok: arka tekerlerin altina)
        void RemoteSkid(Skids sk, float dt)
        {
            if (sk == null) return;
            Camera cm = Game.I != null ? Game.I.cam : null;
            if (netSlip < 0.08f || cm == null || (cm.transform.position - transform.position).sqrMagnitude > 70f * 70f)
            {
                for (int i = 0; i < 4; i++) skidOn[i] = false;
                return;
            }
            bool puff = false;
            puffAcc += dt * 18f;
            if (puffAcc >= 1f) { puffAcc -= 1f; puff = true; }
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null || front[i]) continue;
                Vector3 p = wheels[i].position - transform.up * (radius[i] * 0.97f);
                if (!skidOn[i]) { skidLast[i] = p; skidOn[i] = true; }
                else if (sk.Segment(skidLast[i], p, transform.up, netSlip)) skidLast[i] = p;
                if (puff && netSlip > 0.35f) sk.Puff(p, netVel, netSlip, smokeTint);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float fwd = remote ? netSpeed : ForwardSpeed;
            if (remote) steerAngle = Mathf.MoveTowards(steerAngle, netSteer, 160f * dt);
            BodyMotion(dt);
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null) continue;
                spin[i] = Mathf.Repeat(spin[i] + (ceyo != null ? ceyo.WheelOmega(i) : fwd / radius[i]) * Mathf.Rad2Deg * dt, 360f);   // el freninde kilitlenir, patinajda bosa doner
                float off = Mathf.Clamp(REST - springLen[i], -0.12f, 0.2f);
                wheels[i].localPosition = wheelPos[i] + Vector3.up * off;
                float cb = camber == 0f ? 0f : (wheelPos[i].x > 0f ? camber : -camber);
                wheels[i].localRotation = Quaternion.Euler(0f, front[i] ? steerAngle : 0f, 0f) * Quaternion.Euler(0f, 0f, cb) * Quaternion.Euler(spin[i], 0f, 0f);
            }
            SkidTick(dt);
            if (motorSes != null && isPlayer) motorSes.Tick(fwd, dt);
            if (isPlayer)
            {
                bool fl = nitroIn && nitro > 0f && engineOn;
                if (fl && flameL == null)
                {
                    Material fm = Mats.Emit(new Color(0.3f, 0.55f, 1f), 3f);
                    flameL = Prims.Part(PrimitiveType.Cube, transform, new Vector3(-0.35f, 0.4f, body.min.z - 0.25f), new Vector3(0.12f, 0.12f, 0.5f), fm).transform;
                    flameR = Prims.Part(PrimitiveType.Cube, transform, new Vector3(0.35f, 0.4f, body.min.z - 0.25f), new Vector3(0.12f, 0.12f, 0.5f), fm).transform;
                }
                if (flameL != null)
                {
                    flameL.gameObject.SetActive(fl);
                    flameR.gameObject.SetActive(fl);
                    float k2 = 0.35f + Random.value * 0.35f;
                    flameL.localScale = new Vector3(0.12f, 0.12f, k2);
                    flameR.localScale = new Vector3(0.12f, 0.12f, k2);
                }
            }
            if (health < 200f && !exploded)
            {
                smokeT -= dt;
                if (smokeT <= 0f && Util.InView(Game.I != null ? Game.I.cam : null, transform.position))
                {
                    smokeT = health < 0f ? 0.15f : 0.4f;
                    FX.Smoke(transform.TransformPoint(new Vector3(0f, body.max.y * 0.8f, body.max.z * 0.7f)));
                }
            }
            if (isPolice && sirenOn > 0f && lightA != null)
            {
                if (Ayarlar.epi)
                {
                    // epilepsi guvenli: yanip sonme yok, sabit ve yumusak isik
                    lightA.SetColor("_EmissionColor", new Color(1.2f, 0.1f, 0.1f));
                    lightB.SetColor("_EmissionColor", new Color(0.1f, 0.3f, 1.4f));
                }
                else
                {
                    // saniyede 1.6 yanip sonme (3 flas/sn sinirinin altinda)
                    bool ph = Mathf.Repeat(Time.time * 1.6f, 1f) < 0.5f;
                    lightA.SetColor("_EmissionColor", ph ? new Color(3f, 0.2f, 0.2f) : new Color(0.15f, 0f, 0f));
                    lightB.SetColor("_EmissionColor", ph ? new Color(0f, 0.05f, 0.15f) : new Color(0.3f, 0.8f, 4f));
                }
            }
            // ters donme
            if (transform.up.y < 0.35f && Speed < 3f)
            {
                flipTimer += dt;
                if (flipTimer > (isPlayer ? 2.5f : 6f))
                {
                    flipTimer = 0f;
                    if (isPlayer || !Util.InView(Game.I != null ? Game.I.cam : null, transform.position))
                        Unflip();
                }
            }
            else flipTimer = 0f;
        }

        float bornT = -1f;
        float shoveT;

        static PhysMat slideMat;
        /// <summary>Arac govdesi icin kaygan malzeme: arabalar birbirine/duvara "yapisip" takilmaz, siyrilip gecer.</summary>
        public static PhysMat SlideMat
        {
            get
            {
                if (slideMat == null)
                {
                    slideMat = new PhysMat("arac_kaygan");
                    slideMat.dynamicFriction = 0.08f;
                    slideMat.staticFriction = 0.1f;
                    slideMat.frictionCombine = PhysMatCombine.Minimum;
                    slideMat.bounciness = 0.08f;
                    slideMat.bounceCombine = PhysMatCombine.Maximum;
                }
                return slideMat;
            }
        }

        // ---- gorsel govde hareketi: agirlik transferi (kalkista burun kalkar, frende burun egilir, virajda yatar)
        Transform[] bodyParts;
        Vector3[] bodyBasePos;
        Quaternion[] bodyBaseRot;
        Vector3 bodyPivot;
        Vector3 lastVel, accLocal;
        float pitch, pitchV, roll, rollV;
        int groundedCount;
        public float VisualPitch { get { return pitch; } }
        public float VisualRoll { get { return roll; } }

        public void Damage(float dmg, Vector3 at, bool byPlayer)
        {
            if (exploded || remote) return;
            if (isPlayer && Game.I != null && Game.I.state == GameState.Replay) return;   // kayit izlerken arabana bir sey olmasin
            if (isPlayer && Game.I != null && Game.I.NoDamage) return;   // yarista hasar yok
            if (isPlayer && Ayarlar.GodCar) return;
            if (bornT < 0f) bornT = Time.time;
            if (Time.time - bornT < 2.5f && !byPlayer) return;
            health -= dmg;
            lastHitTime = Time.time;
            if (health <= 0f && engineOn)
            {
                engineOn = false;
                if (isPlayer) Game.I.Message("Motor bozuldu! Başka bir araba bul.", 3f);
            }
            if (health <= -500f) Explode(byPlayer);
        }

        public void Explode(bool byPlayer)
        {
            if (exploded) return;
            exploded = true;
            engineOn = false;
            if (owned && Game.I != null && (Game.I.car == this || isPlayer)) Economy.OnOwnedCarDestroyed(this);
            health = -1000f;
            SetSiren(false);
            Vector3 p = transform.position;
            FX.Explosion(p);
            Sfx.Play(Sfx.boom, p, 1f);
            rb.AddForce(Vector3.up * rb.mass * 6f + Random.insideUnitSphere * rb.mass * 2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * rb.mass * 3f, ForceMode.Impulse);
            // yanik gorunum
            Material burnt = Mats.Color(new Color(0.07f, 0.065f, 0.06f), 0.1f, 0.15f);
            foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>())
            {
                Material[] ms = mr.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) ms[i] = burnt;
                mr.sharedMaterials = ms;
            }
            // cevreye hasar
            foreach (Collider c in Physics.OverlapSphere(p, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                Rigidbody r = c.attachedRigidbody;
                Pedestrian ped = c.GetComponent<Pedestrian>();
                if (ped != null) { ped.Kill((ped.transform.position - p).normalized * 8f, byPlayer); continue; }
                Gunman off = c.GetComponent<Gunman>();
                if (off != null) { off.Kill((off.transform.position - p).normalized * 8f, byPlayer); continue; }
                if (r != null && r != rb && !r.isKinematic)
                {
                    r.AddExplosionForce(r.mass * 9f, p, 10f, 1.5f, ForceMode.Impulse);
                    Vehicle ov = r.GetComponent<Vehicle>();
                    if (ov != null) ov.Damage(350f, p, byPlayer);
                }
            }
            if (Game.I != null)
            {
                float pd = Vector3.Distance(Game.I.PlayerPos, p);
                if (isPlayer) Game.I.HurtPlayer(250f);
                else if (pd < 8f) Game.I.HurtPlayer((8f - pd) * 12f);
            }
            if (byPlayer && Wanted.I != null) Wanted.I.Crime(isPolice ? 2f : 1f, p);
        }

        /// <summary>Arabayi isinla (enterpolasyonlu rigidbody'de transform tek basina yetmez).</summary>
        public void Teleport(Vector3 p, Quaternion r)
        {
            if (rb != null)
            {
                rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                rb.position = p; rb.rotation = r;
            }
            transform.SetPositionAndRotation(p, r);
            Physics.SyncTransforms();
        }

        public void Unflip()
        {
            Vector3 f = Util.Flat(transform.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            transform.position += Vector3.up * 1.2f;
            transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // ---------------------------------------------------------------- arcade drift
        void DriftEnter(float dt, float fwd, float beta)
        {
            if (drifting) return;
            float st = Mathf.Clamp(steer, -1f, 1f);
            // sadece EL FRENI + direksiyon (eskiden gaz+direksiyonla kendiliginden giriyordu: duz gidilemiyordu)
            if (Mathf.Abs(st) > 0.85f && throttle > 0.8f && fwd > 19f && def.drive != 2 && handbrake < 0.5f) flickT += dt; else if (handbrake < 0.5f) flickT = 0f;
            bool flick = flickT > 0.22f;                     // gaz + sert direksiyon bir an basili: guc kaymasi
            if (fwd < 11f || lastG < 3 || Mathf.Abs(st) < 0.3f || !engineOn || (handbrake < 0.5f && !flick)) return;
            flickT = 0f;
            drifting = true;
            dDir = st > 0f ? 1 : -1;
            dExit = 0f; dSwitch = 0f;
            driftAng = Mathf.Clamp(Mathf.Abs(beta), 3f, 15f);
            dIn = 0f;
        }

        float flickT;

        void EndDrift()
        {
            if (!drifting) return;
            drifting = false;
            rearK = 0.85f;
            dHold = 0f;
        }

        void DriftTick(float dt, int g)
        {
            Vector3 v = rb.velocity;
            Vector3 vf = new Vector3(v.x, 0f, v.z);
            float s = vf.magnitude;
            if (s < 10f || airT > 0.6f || !engineOn) { EndDrift(); return; }
            dIn += dt;
            if (g < 2) return;                                              // havada: kontrol yok
            float st = Mathf.Clamp(steer, -1f, 1f);
            Vector3 vd = vf / s;
            float same = st * dDir;
            // ters yone tam direksiyon: araba diger tarafa savrulur (yon degistiren drift)
            if (same < -0.5f) { dSwitch += dt; if (dSwitch > 0.32f) { dDir = -dDir; dSwitch = 0f; same = -same; } }
            else dSwitch = 0f;
            float tgt;
            if (Mathf.Abs(st) < 0.15f) { dExit += dt; tgt = 10f; }
            else
            {
                dExit = 0f;
                // GTA5 gibi: aci gazla buyur, gaz birakilinca ve kontra yapilinca kuculur
                float gasK = Mathf.Clamp01(throttle);
                tgt = Mathf.Lerp(16f, 42f, gasK) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(0.5f + 0.5f * same));
                tgt = Mathf.Clamp(tgt, 12f, 46f);
            }
            if (brake > 0.4f) tgt = Mathf.Min(tgt + 6f, 50f);
            // girerken yumusak (bir anda yana firlamasin), sonra normal
            driftAng = Mathf.MoveTowards(driftAng, tgt, dt * Mathf.Lerp(28f, 55f, Mathf.Clamp01(dIn / 0.8f)));
            // gidis yonu viraji takip eder (yay cizerek doner)
            float turn = (Mathf.Abs(st) < 0.15f ? 0.12f : 0.3f + 0.45f * Mathf.Clamp01(same)) * Mathf.Clamp(s / 25f, 0.55f, 1.1f);
            vd = Quaternion.AngleAxis(dDir * turn * Mathf.Rad2Deg * dt, Vector3.up) * vd;
            // hiz: gazla korunur, kayma acisi biraz yer, fren yavaslatir
            float acc = throttle > 0.1f ? def.accel * 0.5f * throttle * Mathf.Max(0f, 1f - s / Mathf.Max(10f, def.maxSpeed)) : -1.5f;
            if (nitroIn && nitro > 0f) acc += def.accel * 0.45f;
            acc -= s * 0.02f * (driftAng / 50f);
            if (brake > 0.4f) acc -= 6f;
            s = Mathf.Max(0f, s + acc * dt);
            rb.velocity = vd * s + Vector3.up * v.y;
            // govde: burun virajin icine, kayma acisi kadar
            Vector3 want = Quaternion.AngleAxis(dDir * driftAng, Vector3.up) * vd;
            Vector3 ff = transform.forward; ff.y = 0f;
            if (ff.sqrMagnitude < 0.01f) { EndDrift(); return; }
            ff.Normalize();
            float err = Vector3.SignedAngle(ff, want, Vector3.up);
            float yawRate = dDir * turn + Mathf.Clamp(err * 0.07f, -2f, 2f);
            Vector3 av = rb.angularVelocity; av.y = yawRate; rb.angularVelocity = av;
            if (dExit > 0.45f && Mathf.Abs(err) < 8f && driftAng < 13f) EndDrift();
        }

        void OnCollisionEnter(Collision col)
        {
            float imp = col.impulse.magnitude / Mathf.Max(1f, rb.mass);
            if (drifting && imp > 2.5f && Mathf.Abs(col.contactCount > 0 ? col.GetContact(0).normal.y : 1f) < 0.65f) EndDrift();   // duvara/arabaya carpinca drift biter
            Vector3 p = col.contactCount > 0 ? col.GetContact(0).point : transform.position;
            Vector3 nrm = col.contactCount > 0 ? col.GetContact(0).normal : Vector3.up;
            // hasar: kucuk surtunmeler ve inisler motoru bozmaz; sadece ciddi carpismalar
            float dmg = 0f;
            if (Mathf.Abs(nrm.y) > 0.65f) dmg = Mathf.Max(0f, imp - 9f) * 9f;            // zemine/rampadan inis
            else dmg = Mathf.Max(0f, imp - 5f) * 13f;                                     // yan/on carpisma
            if (col.rigidbody != null && col.rigidbody.mass < 200f) dmg *= 0.2f;           // hafif nesneler
            if (Time.time - lastHitTime < 0.25f) dmg *= 0.3f;                               // ayni carpismanin tekrarlari
            if (imp > 3f) Sfx.Play(Sfx.crash, p, Mathf.Clamp01(imp / 14f));
            if (isPlayer && imp > 6f) Erisim.Vibrate();
            // gorsel gocme (surusu etkilemez); uzak oyuncunun arabasi gocuklerini agdan alir
            if (!remote && Mathf.Abs(nrm.y) < 0.8f && (col.rigidbody == null || col.rigidbody.mass >= 200f)) CarDents.Hit(this, p, nrm, imp, true);
            if (isPlayer && Game.I != null && (Game.I.NoDamage || Game.I.state == GameState.Replay)) dmg = 0f;   // yarista motor bozulmaz
            if (isPlayer && Ayarlar.GodCar) dmg = 0f;
            if (dmg > 0f && !remote && (bornT < 0f || Time.time - bornT > 2.5f))
            {
                health -= dmg;
                lastHitTime = Time.time;
                if (health <= 0f && engineOn)
                {
                    engineOn = false;
                    if (isPlayer) Game.I.Message("Motor bozuldu! Tamirciye götür ya da başka araba bul.", 3f);
                }
            }
            // oyuncunun arabasi carparsa bu arac bir sure kayar ve itilebilir
            if (!isPlayer && col.rigidbody != null)
            {
                Vehicle hitter = col.rigidbody.GetComponent<Vehicle>();
                if (hitter != null && hitter.isPlayer && imp > 0.8f) shoveT = 1.4f;
            }
            if (isPlayer && col.rigidbody != null)
            {
                Vehicle hv = col.rigidbody.GetComponent<Vehicle>();
                if (hv != null) hv.shoveT = Mathf.Max(hv.shoveT, 1.4f);
            }
            PlayerOnFoot pf = col.collider.GetComponent<PlayerOnFoot>();
            if (pf != null && Speed > 5f) pf.HitByCar(rb.velocity, this);
            Gunman of = col.collider.GetComponent<Gunman>();
            if (of != null && Speed > 4f) of.Kill(rb.velocity, isPlayer);
            if (isPlayer)
            {
                if (imp > 14f) Game.I.HurtPlayer((imp - 14f) * 2f);
                Rigidbody orb = col.rigidbody;
                Vehicle ov = orb != null ? orb.GetComponent<Vehicle>() : null;
                if (ov != null && ov.isPolice && imp > 2f) Wanted.I.Crime(0.7f, transform.position);
            }
        }
    }
}
