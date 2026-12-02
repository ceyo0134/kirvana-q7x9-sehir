using UnityEngine;

namespace Kirvana
{
    /// <summary>Isin (raycast) suspansiyonlu arac fizigi. Oyuncu, trafik ve polis ayni sinifi kullanir.</summary>
    public class Vehicle : MonoBehaviour
    {
        public CarDef def;
        public Rigidbody rb;
        public bool isPlayer, isPolice, isParked;
        public bool engineOn = true;
        public float health = 1000f;
        // girdiler
        public float throttle, brake, steer, handbrake;
        public float sirenOn;

        public Transform[] wheels = new Transform[4];
        public Vector3[] wheelPos = new Vector3[4];
        public float[] radius = new float[4];
        readonly float[] springLen = new float[4];
        readonly float[] spin = new float[4];
        readonly bool[] grounded = new bool[4];
        bool[] front = new bool[4], driven = new bool[4];
        int drivenCount;
        public Bounds body;
        public float width, length, roofY;
        float steerAngle;
        const float REST = 0.22f;
        float k, c, preload;
        AudioSource engineSrc, sirenSrc;
        Material lightA, lightB;
        float flipTimer;
        public float lastHitTime = -10f;
        public bool Grounded { get { return grounded[0] || grounded[1] || grounded[2] || grounded[3]; } }

        public float Speed { get { return rb != null ? rb.velocity.magnitude : 0f; } }
        public float ForwardSpeed { get { return rb != null ? Vector3.Dot(rb.velocity, transform.forward) : 0f; } }

        public void Init(CarDef d)
        {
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
            float top = Mathf.Max(bottom + 0.4f, body.max.y * 0.94f);
            bc.center = new Vector3(body.center.x, (bottom + top) * 0.5f, body.center.z);
            bc.size = new Vector3(width * 0.93f, top - bottom, length * 0.97f);
            rb.centerOfMass = new Vector3(0f, Mathf.Min(0.45f, bottom * 0.9f), body.center.z * 0.3f);

            k = d.mass * 32f;
            c = 2f * Mathf.Sqrt(k * d.mass * 0.25f) * 0.38f;
            preload = d.mass * 9.81f * 0.25f;

            if (d.role == CarRole.Police) DressPolice();
            else if (d.role == CarRole.Taxi) DressTaxi();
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

        void DressPolice()
        {
            Repaint(new Color(0.93f, 0.94f, 0.96f));
            lightA = Mats.EmitUnique(new Color(1f, 0.1f, 0.1f), 2f);
            lightB = Mats.EmitUnique(new Color(0.1f, 0.3f, 1f), 2f);
            float z = body.center.z - 0.1f;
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
            rb.interpolation = p ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            rb.collisionDetectionMode = p ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
            if (p && engineSrc == null)
            {
                engineSrc = gameObject.AddComponent<AudioSource>();
                engineSrc.clip = Sfx.engine;
                engineSrc.loop = true;
                engineSrc.volume = 0.35f;
                engineSrc.spatialBlend = 0f;
                engineSrc.Play();
            }
            if (engineSrc != null) engineSrc.enabled = p;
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
            float maxSteer = Mathf.Lerp(def.steer, def.steer * 0.28f, Mathf.Clamp01(speedAbs / 45f));
            steerAngle = Mathf.MoveTowards(steerAngle, Mathf.Clamp(steer, -1, 1) * maxSteer, 150f * dt);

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
            }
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
                    float grip = def.grip * ((!front[i] && handbrake > 0.5f) ? 0.38f : 1f);
                    float fLat = -vLat * def.mass * 0.25f / dt * 0.6f;
                    float fLong = 0f;
                    if (driven[i]) fLong += engine / drivenCount;
                    float brk = brake;
                    if (!front[i] && handbrake > 0.5f) brk = Mathf.Max(brk, 0.8f);
                    if (brk > 0f)
                    {
                        float bf = def.brake * def.mass * 0.25f * brk;
                        fLong -= Mathf.Sign(vLong) * Mathf.Min(bf, Mathf.Abs(vLong) * def.mass * 0.25f / dt);
                    }
                    fLong -= vLong * def.mass * 0.012f;
                    float maxF = load * grip;
                    Vector2 f = new Vector2(fLat, fLong);
                    if (f.sqrMagnitude > maxF * maxF) f = f.normalized * maxF;
                    rb.AddForceAtPosition(wr * f.x + wf * f.y, hit.point + up * 0.3f);
                }
                else
                {
                    grounded[i] = false;
                    springLen[i] = Mathf.MoveTowards(springLen[i], REST + 0.12f, dt * 2f);
                }
            }
            if (g > 0)
                rb.AddForce(-up * speedAbs * def.mass * 0.03f);
            else
                rb.angularVelocity *= 0.995f;
            // hafif yalpa engelleme (anti-roll)
            if (g >= 2)
            {
                Vector3 av = rb.angularVelocity;
                Vector3 rollAxis = transform.forward;
                float roll = Vector3.Dot(av, rollAxis);
                rb.AddTorque(-rollAxis * roll * def.mass * 0.6f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float fwd = ForwardSpeed;
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null) continue;
                spin[i] += fwd / radius[i] * Mathf.Rad2Deg * dt;
                if (spin[i] > 360f) spin[i] -= 360f; else if (spin[i] < -360f) spin[i] += 360f;
                float off = Mathf.Clamp(REST - springLen[i], -0.12f, 0.2f);
                wheels[i].localPosition = wheelPos[i] + Vector3.up * off;
                wheels[i].localRotation = Quaternion.Euler(0f, front[i] ? steerAngle : 0f, 0f) * Quaternion.Euler(spin[i], 0f, 0f);
            }
            if (engineSrc != null && isPlayer)
            {
                float r = Mathf.Clamp01(Mathf.Abs(fwd) / def.maxSpeed);
                float gearR = Mathf.Repeat(r * 5f, 1f);
                engineSrc.pitch = 0.55f + r * 0.9f + gearR * 0.35f + throttle * 0.08f;
                engineSrc.volume = engineOn && health > 0 ? 0.22f + Mathf.Abs(throttle) * 0.18f : 0f;
            }
            if (isPolice && sirenOn > 0f && lightA != null)
            {
                bool ph = Mathf.Repeat(Time.time * 3.2f, 1f) < 0.5f;
                lightA.SetColor("_EmissionColor", ph ? new Color(3f, 0.2f, 0.2f) : new Color(0.15f, 0f, 0f));
                lightB.SetColor("_EmissionColor", ph ? new Color(0f, 0.05f, 0.15f) : new Color(0.3f, 0.8f, 4f));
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

        public void Unflip()
        {
            Vector3 f = Util.Flat(transform.forward);
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            transform.position += Vector3.up * 1.2f;
            transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        void OnCollisionEnter(Collision col)
        {
            float imp = col.impulse.magnitude / Mathf.Max(1f, rb.mass);
            Vector3 p = col.contactCount > 0 ? col.GetContact(0).point : transform.position;
            if (imp > 2.5f)
            {
                health -= (imp - 2.5f) * 40f;
                lastHitTime = Time.time;
                Sfx.Play(Sfx.crash, p, Mathf.Clamp01(imp / 12f));
                if (health <= 0f && engineOn)
                {
                    engineOn = false;
                    if (isPlayer) Game.I.Message("Motor bozuldu! Baska bir araba bul.", 3f);
                }
            }
            PlayerOnFoot pf = col.collider.GetComponent<PlayerOnFoot>();
            if (pf != null && Speed > 5f) pf.HitByCar(rb.velocity, this);
            if (isPlayer)
            {
                if (imp > 10f) Game.I.HurtPlayer((imp - 10f) * 2.5f);
                Rigidbody orb = col.rigidbody;
                Vehicle ov = orb != null ? orb.GetComponent<Vehicle>() : null;
                if (ov != null && ov.isPolice && imp > 2f) Wanted.I.Crime(0.7f, transform.position);
            }
        }
    }
}
