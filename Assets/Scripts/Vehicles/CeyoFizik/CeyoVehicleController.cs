using UnityEngine;

namespace CeyoCityCarGame
{
    /// <summary>
    /// Ceyo Fizigi: isin (raycast) tekerli surus modeli. Her teker kendi yaylanir, kayar ve tutunur; WheelCollider yok.
    /// Motor kuvveti arabanin hizlanma / son hiz degerinden gelir, vitesler bu egriyi basamaklara boler (ses ve gostergeler buradan okur).
    /// Teker donusu kapali (implicit) cozulur: 40 Hz fizikte titreme yapmaz.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CeyoVehicleController : MonoBehaviour
    {
        public CeyoHandlingProfile handling;
        public CeyoWheel[] wheels = new CeyoWheel[4];
        public LayerMask groundMask = ~0;
        /// <summary>Lastik / yagmur etkisi (1 = kuru, normal lastik).</summary>
        public float gripScale = 1f;

        float steerInput, throttleInput, brakeInput, handbrakeInput;
        float smoothedSteer, steerAngle, shiftTimer, rpm01, wheelBase = 2.5f, halfTrack = 0.8f, slipBeta, maxSteerNow = 30f;
        int gear = 1;
        bool grounded;
        Rigidbody body;
        W[] st;
        Vector3 oldCom, oldInertia; Quaternion oldInertiaRot;
        readonly RaycastHit[] hits = new RaycastHit[12];
        const float G = 9.81f;

        sealed class W
        {
            public float omega, comp, load, steer, slipLong, slipLat;
            public bool on;
            public Vector3 point, normal = Vector3.up;
        }

        public float SpeedKph { get { return body != null ? body.velocity.magnitude * 3.6f : 0f; } }
        public int CurrentGear { get { return gear; } }
        /// <summary>Devir: 0 = rolanti, 1 = kesici.</summary>
        public float Rpm01 { get { return rpm01; } }
        public bool Shifting { get { return shiftTimer > 0f; } }
        public bool IsGrounded { get { return grounded; } }
        public float FrontSteerAngle { get { return steerAngle; } }
        /// <summary>Tekerin yay sikismasi (metre).</summary>
        public float Compression(int i) { return st != null && i < st.Length && st[i].on ? st[i].comp * handling.suspensionTravel : 0f; }

        /// <summary>Tekerin donus hizi (rad/s): el freninde kilitlenir, patinajda hizlanir.</summary>
        public float WheelOmega(int i) { return st != null && i < st.Length ? st[i].omega : 0f; }
        /// <summary>Araba yana kayiyor mu (derece).</summary>
        public float SlipAngle { get { return Mathf.Abs(slipBeta); } }

        public bool WheelContact(int i, out Vector3 point, out Vector3 normal)
        {
            point = Vector3.zero; normal = Vector3.up;
            if (st == null || i < 0 || i >= st.Length || !st[i].on) return false;
            point = st[i].point; normal = st[i].normal;
            return true;
        }

        /// <summary>Kayma siddeti 0..1 (lastik izi, duman, ciglik sesi).</summary>
        public float WheelSlip01(int i)
        {
            if (st == null || i < 0 || i >= st.Length || !st[i].on) return 0f;
            return Mathf.Clamp01(Mathf.Max((st[i].slipLat - 2f) / 5f, (st[i].slipLong - 2.5f) / 7f));
        }

        public void Init()
        {
            body = GetComponent<Rigidbody>();
            if (handling == null || wheels == null || wheels.Length < 4) { enabled = false; return; }
            st = new W[wheels.Length];
            float zf = 0f, zr = 0f, xl = 0f, xr = 0f; int nf = 0, nr = 0, nl = 0, ng = 0;
            float v0 = Vector3.Dot(body.velocity, transform.forward);
            for (int i = 0; i < st.Length; i++)
            {
                st[i] = new W { omega = v0 / Mathf.Max(0.05f, wheels[i].radius) };
                Vector3 p = wheels[i].hardpoint.localPosition;
                if (wheels[i].isFrontAxle) { zf += p.z; nf++; } else { zr += p.z; nr++; }
                if (wheels[i].isLeftSide) { xl += p.x; nl++; } else { xr += p.x; ng++; }
            }
            if (nf > 0 && nr > 0) wheelBase = Mathf.Max(1.2f, zf / nf - zr / nr);
            if (nl > 0 && ng > 0) halfTrack = Mathf.Max(0.3f, (xr / ng - xl / nl) * 0.5f);
            oldCom = body.centerOfMass; oldInertia = body.inertiaTensor; oldInertiaRot = body.inertiaTensorRotation;
            float mid = nf > 0 && nr > 0 ? (zf / nf + zr / nr) * 0.5f : 0f;
            body.centerOfMass = new Vector3(0f, handling.centerOfMassHeight, mid);
            body.inertiaTensor = Vector3.Scale(oldInertia, handling.inertiaScale);
            gear = 1;
            for (int n = 0; n < handling.gearCount; n++) if (v0 > GearTop(gear) * 0.93f) gear++;
            gear = Mathf.Min(gear, handling.gearCount);
        }

        /// <summary>Eski agirlik dagilimi geri konur (arabaya her binip inmede birikmesin).</summary>
        public void Restore()
        {
            if (body == null || st == null) return;
            body.centerOfMass = oldCom; body.inertiaTensor = oldInertia; body.inertiaTensorRotation = oldInertiaRot;
        }

        public void SetInputs(float steer, float throttle, float brake, float handbrake)
        {
            steerInput = Mathf.Clamp(steer, -1f, 1f);
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            brakeInput = Mathf.Clamp01(brake);
            handbrakeInput = Mathf.Clamp01(handbrake);
        }

        float GearTop(int g) { return handling.topSpeed * Mathf.Pow((float)g / handling.gearCount, 0.8f); }

        void FixedUpdate()
        {
            if (body == null || handling == null || st == null || body.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            Vector3 up = transform.up, vel = body.velocity;
            float fwd = Vector3.Dot(vel, transform.forward), side = Vector3.Dot(vel, transform.right);
            slipBeta = fwd > 3f ? Mathf.Atan2(side, fwd) * Mathf.Rad2Deg : 0f;

            Suspension(dt, up);
            float drive = Engine(dt, fwd);
            Steering(dt, fwd);
            Tyres(dt, up, drive);
            Stability(dt, up, fwd);
        }

        // ---------------------------------------------------------------- yaylar
        void Suspension(float dt, Vector3 up)
        {
            grounded = false;
            float travel = handling.suspensionTravel, m = body.mass * 0.25f;
            // durgun sikisma hedefi kadar cokunce agirligi tasiyacak yay
            float k = m * G / (travel * handling.staticCompression), c = 2f * Mathf.Sqrt(k * m) * handling.damperRatio;
            for (int i = 0; i < wheels.Length; i++)
            {
                W w = st[i]; CeyoWheel h = wheels[i];
                w.on = false; w.load = 0f;
                Vector3 o = h.hardpoint.position;
                RaycastHit hit;
                if (!Ground(o, -up, travel + h.radius, out hit)) { w.comp = Mathf.MoveTowards(w.comp, 0f, dt * 5f); continue; }
                float comp = travel + h.radius - hit.distance;
                w.on = true; grounded = true;
                w.comp = Mathf.Clamp(comp / travel, 0f, 1.3f);
                w.point = hit.point;
                w.normal = hit.normal.sqrMagnitude > 0.01f ? hit.normal : up;
                float vUp = Vector3.Dot(body.GetPointVelocity(o), up);
                float f = k * comp - c * (vUp > 0f ? 1.25f : 0.9f) * vUp;
                if (comp > travel * 0.85f) f += k * 3f * (comp - travel * 0.85f);      // takoz: inisde dibe vurmasin
                w.load = Mathf.Clamp(f, 0f, body.mass * G * 2.4f);
            }
            // viraj demiri: yana yatmayi azaltir
            for (int a = 0; a < 2; a++)
            {
                int l = -1, r = -1;
                for (int i = 0; i < wheels.Length; i++) if (wheels[i].isFrontAxle == (a == 0)) { if (wheels[i].isLeftSide) l = i; else r = i; }
                if (l < 0 || r < 0 || !st[l].on || !st[r].on) continue;
                float f = (st[l].comp - st[r].comp) * travel * k * handling.antiRollStrength;
                st[l].load = Mathf.Max(0f, st[l].load + f); st[r].load = Mathf.Max(0f, st[r].load - f);
            }
            for (int i = 0; i < wheels.Length; i++) if (st[i].on) body.AddForceAtPosition(up * st[i].load, wheels[i].hardpoint.position, ForceMode.Force);
        }

        bool Ground(Vector3 o, Vector3 d, float dist, out RaycastHit best)
        {
            int n = Physics.RaycastNonAlloc(o, d, hits, dist, groundMask, QueryTriggerInteraction.Ignore);
            float bd = float.MaxValue; best = new RaycastHit(); bool ok = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider == null || hits[i].collider.attachedRigidbody == body || hits[i].distance >= bd) continue;
                bd = hits[i].distance; best = hits[i]; ok = true;
            }
            return ok;
        }

        // ---------------------------------------------------------------- motor + vites. Donen: toplam itis (N)
        float Engine(float dt, float fwd)
        {
            shiftTimer = Mathf.Max(0f, shiftTimer - dt);
            float om = 0f; int n = 0;
            for (int i = 0; i < wheels.Length; i++)
                if (Share(i) > 0.001f) { om += st[i].omega * wheels[i].radius; n++; }
            float wheelSpeed = n > 0 ? Mathf.Abs(om / n) : Mathf.Abs(fwd);
            float top = GearTop(gear), gas = Mathf.Abs(throttleInput);
            float r = wheelSpeed / top;
            if (shiftTimer <= 0f)
            {
                if (fwd < -0.5f) gear = 1;
                // patinajda degil, arabanin gercek hizina gore yukari gecer
                else if (fwd > top * 0.94f && gear < handling.gearCount) { gear++; shiftTimer = handling.shiftTime; }
                else if (gear > 1 && fwd < GearTop(gear - 1) * (gas > 0.7f ? 0.74f : 0.52f)) { gear--; shiftTimer = handling.shiftTime * 0.8f; }
            }
            // debriyaj: kalkista motor tekerden bagimsiz doner
            float free = Mathf.Lerp(0f, handbrakeInput > 0.5f ? 0.9f : 0.5f, gas);
            float want = Mathf.Abs(fwd) < 7f ? Mathf.Max(r, free * (handbrakeInput > 0.5f ? 1f : 1f - Mathf.Abs(fwd) / 14f)) : r;
            if (!grounded) want = Mathf.Max(want, gas);
            rpm01 = Mathf.Lerp(rpm01, Mathf.Clamp01(want), 1f - Mathf.Exp(-dt * 12f));

            if (throttleInput < 0f) return fwd > -9f ? handling.acceleration * 0.55f * body.mass * throttleInput : 0f;
            if (throttleInput <= 0f || shiftTimer > 0f) return 0f;
            float q = Mathf.Clamp01(fwd / handling.topSpeed);
            // vites icinde tork: ortada dolgun, kesiciye yakin duser
            float x = Mathf.Clamp01(Mathf.Abs(fwd) / top);
            float shape = gear == 1 ? 1.04f : Mathf.Lerp(1.14f, 0.96f, Mathf.InverseLerp(0.6f, 1f, x));
            return handling.acceleration * body.mass * throttleInput * (1f - q * q) * shape;
        }

        /// <summary>Oyuncu kaymayi bilerek surduruyor: arac kayiyor, gaz ve direksiyon basili.</summary>
        bool DriftWanted { get { return handbrakeInput > 0.5f || (Mathf.Abs(slipBeta) > 11f && throttleInput > 0.5f && Mathf.Abs(smoothedSteer) > 0.35f && handling.frontDriveShare < 0.9f); } }

        float Share(int i) { return wheels[i].isFrontAxle ? handling.frontDriveShare * 0.5f : (1f - handling.frontDriveShare) * 0.5f; }

        // ---------------------------------------------------------------- direksiyon
        void Steering(float dt, float fwd)
        {
            smoothedSteer = Mathf.MoveTowards(smoothedSteer, steerInput, handling.steeringResponse * dt);
            float v2 = Mathf.Max(1f, fwd * fwd);
            // hizlandikca teker, lastigin tutabilecegi kadar kirilir
            float lim = Mathf.Atan(wheelBase * handling.peakGrip * gripScale * G * 0.8f / v2) * Mathf.Rad2Deg + 3.2f;
            float max = Mathf.Min(handling.maximumSteeringAngle, lim);
            float want = smoothedSteer * max; maxSteerNow = max;
            float ab = Mathf.Abs(slipBeta);
            if (ab > 5f)
            {
                // kayarken on tekerler gidis yonune doner (kontra): dokunmatik ekranda araba toparlanabilsin
                float w = Mathf.SmoothStep(0f, 1f, (ab - 5f) / 18f) * handling.counterSteer;
                want = Mathf.Clamp(want + slipBeta * w, -handling.maximumSteeringAngle - 6f, handling.maximumSteeringAngle + 6f);
            }
            steerAngle = Mathf.MoveTowards(steerAngle, want, 200f * dt);
            float rad = Mathf.Abs(steerAngle) * Mathf.Deg2Rad;
            float R = rad > 0.002f ? wheelBase / Mathf.Tan(rad) : 1e5f;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (!wheels[i].isFrontAxle) { st[i].steer = 0f; continue; }
                if (Mathf.Abs(steerAngle) < 0.2f) { st[i].steer = steerAngle; continue; }
                bool inner = wheels[i].isLeftSide == (steerAngle < 0f);      // ic teker daha cok kirilir
                st[i].steer = Mathf.Sign(steerAngle) * Mathf.Atan(wheelBase / Mathf.Max(0.5f, R + (inner ? -halfTrack : halfTrack))) * Mathf.Rad2Deg;
            }
        }

        // ---------------------------------------------------------------- lastik
        void Tyres(float dt, Vector3 up, float drive)
        {
            float mu0 = handling.peakGrip * gripScale, inertia = handling.wheelInertia, mq = body.mass * 0.25f;
            bool hb = handbrakeInput > 0.5f;
            for (int i = 0; i < wheels.Length; i++)
            {
                W w = st[i]; CeyoWheel h = wheels[i];
                float R = Mathf.Max(0.05f, h.radius), share = Share(i);
                float tDrive = drive * share * R;
                float tBrake = brakeInput * handling.brakeDeceleration * body.mass * R * (h.isFrontAxle ? 0.3f : 0.2f);
                if (hb && !h.isFrontAxle) { tBrake += body.mass * G * 0.9f * R; tDrive *= 0.35f; }
                if (!w.on)
                {
                    w.omega += tDrive / inertia * dt;
                    w.omega = Mathf.MoveTowards(w.omega, 0f, (tBrake / inertia + 2f) * dt);
                    w.omega = Mathf.Clamp(w.omega, -handling.topSpeed * 1.1f / R, handling.topSpeed * 1.1f / R);
                    w.slipLat = w.slipLong = 0f;
                    continue;
                }
                Quaternion sr = Quaternion.AngleAxis(w.steer, up);
                Vector3 f = Vector3.ProjectOnPlane(sr * transform.forward, w.normal).normalized;
                Vector3 s = Vector3.Cross(w.normal, f).normalized;
                Vector3 pv = body.GetPointVelocity(w.point);
                float vl = Vector3.Dot(pv, f), vs = Vector3.Dot(pv, s);

                // lastik yukle orantili tutar, asiri yukte biraz verim kaybeder
                float nominal = mq * G, mu = mu0 * Mathf.Lerp(1.06f, 0.9f, Mathf.InverseLerp(0.3f, 2.2f, w.load / nominal));
                if (!h.isFrontAxle) mu *= hb ? 0.62f : 1.05f;                       // arka hafif fazla tutar: duz giderken kendiliginden savrulmaz
                float cap = Mathf.Max(1f, w.load * mu);
                // cekis kontrolu: lastigin kaldiracagindan fazla guc verilmez. Drift surerken (kayma + direksiyon basili) arka serbest doner.
                if (tDrive != 0f)
                {
                    float sa = Mathf.Atan2(Mathf.Abs(vs), Mathf.Max(3f, Mathf.Abs(vl))) * Mathf.Rad2Deg / handling.peakSlipAngle;
                    float room = Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Min(1f, sa * sa)));
                    float lim0 = cap * R * (DriftWanted ? 1.25f : 1.03f * room);
                    tDrive = Mathf.Clamp(tDrive, -lim0, lim0);
                }

                // --- teker donusu: kapali cozum (ikiye bolme)
                float refV = Mathf.Max(3f, Mathf.Abs(vl));
                float a = Mathf.Min(w.omega, vl / R) - 60f, b = Mathf.Max(w.omega, vl / R) + 60f;
                for (int it = 0; it < 14; it++)
                {
                    float o = (a + b) * 0.5f;
                    float tb = tBrake * Mathf.Clamp(o / 0.6f, -1f, 1f);
                    float g = inertia * (o - w.omega) / dt - tDrive + tb + R * cap * Curve((o * R - vl) / refV, handling.peakSlip);
                    if (g > 0f) b = o; else a = o;
                }
                w.omega = (a + b) * 0.5f;
                float sl = (w.omega * R - vl) / refV, ang = Mathf.Atan2(vs, Mathf.Max(3f, Mathf.Abs(vl))) * Mathf.Rad2Deg;
                // birlesik kayma: lastik ayni anda hem gaza hem viraja tam tutunamaz
                float nl = sl / handling.peakSlip, ns = -ang / handling.peakSlipAngle, len = Mathf.Sqrt(nl * nl + ns * ns);
                float fl = 0f, fs = 0f;
                if (len > 1e-4f)
                {
                    float F = cap * Shape(len, handling.slideRatio);
                    fl = F * nl / len; fs = F * ns / len;
                }
                // dusuk hizda titremesin: kuvvet, kaymayi bir adimda en fazla sifirlar
                float lim = Mathf.Abs(vs) * mq / dt * 0.55f; fs = Mathf.Clamp(fs, -lim, lim);
                if (tDrive == 0f || tBrake > Mathf.Abs(tDrive)) { float l2 = Mathf.Abs(vl) * mq / dt * 0.7f; fl = Mathf.Clamp(fl, -l2, l2); }
                fl -= vl * mq * handling.rollingDrag;
                body.AddForceAtPosition(s * fs, w.point + up * handling.forceHeight, ForceMode.Force);
                body.AddForceAtPosition(f * fl, w.point + up * handling.forceHeight * 0.6f, ForceMode.Force);
                w.slipLat = Mathf.Abs(vs); w.slipLong = Mathf.Abs(w.omega * R - vl);
            }
        }

        float Curve(float slip, float peak) { float x = slip / peak; return Mathf.Sign(x) * Shape(Mathf.Abs(x), handling.slideRatio); }
        /// <summary>Lastik egrisi: zirveye kadar yukselir, kayinca yavasca azalir.</summary>
        static float Shape(float x, float slide)
        {
            if (x < 1f) return x * (2f - x);
            return Mathf.Lerp(1f, slide, Mathf.Clamp01((x - 1f) / 3f));
        }

        // ---------------------------------------------------------------- denge yardimi
        void Stability(float dt, Vector3 up, float fwd)
        {
            int n = 0; for (int i = 0; i < st.Length; i++) if (st[i].on) n++;
            if (n == 0) { body.angularVelocity *= 1f - dt * 0.4f; return; }
            body.AddForce(-up * Mathf.Abs(fwd) * body.mass * 0.05f, ForceMode.Force);
            if (n < 3 || fwd < 4f) return;
            float yaw = Vector3.Dot(body.angularVelocity, up), ab = Mathf.Abs(slipBeta);
            bool hb = handbrakeInput > 0.5f;
            if (!hb && !DriftWanted)
            {
                // denge destegi: araba oyuncunun direksiyonda istedigi kadar doner (duz giderken gaz kacirmaz, drift bitince toparlar)
                float istek = Mathf.Clamp(fwd * Mathf.Tan(smoothedSteer * maxSteerNow * Mathf.Deg2Rad) / wheelBase, -3f, 3f);
                float top = handling.peakGrip * gripScale * G / Mathf.Max(4f, fwd);
                istek = Mathf.Clamp(istek, -top, top) + slipBeta * Mathf.Deg2Rad * 1.6f;
                float fark = Mathf.Clamp(istek - yaw, -1.2f, 1.2f);
                body.angularVelocity += up * fark * Mathf.Clamp01(dt * 3.2f * handling.stability);
                return;
            }
            // drift: kayma acisi cok buyuyunce savrulmayi sonumle (kendi etrafinda donmesin)
            float k = Mathf.SmoothStep(0f, 1f, (ab - 28f) / 20f) * handling.stability;
            if (k > 0f && yaw * slipBeta < 0f) body.angularVelocity -= up * yaw * Mathf.Clamp01(k * dt * 5f);
        }
    }
}
