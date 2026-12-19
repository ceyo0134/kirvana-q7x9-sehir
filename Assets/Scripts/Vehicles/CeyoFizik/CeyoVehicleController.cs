using System;
using UnityEngine;

namespace CeyoCityCarGame
{
    /// <summary>
    /// Four-or-more-wheel, raycast vehicle simulation inspired by public external vehicle profile handling research.
    /// Forces are calculated per wheel; no WheelCollider is used.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CeyoVehicleController : MonoBehaviour
    {
        [Header("Setup")]
        public CeyoHandlingProfile handling;
        public CeyoWheel[] wheels = new CeyoWheel[4];
        public LayerMask groundMask = ~0;
        public float wheelContactSkin = 0.025f;
        public bool applyHandlingMass = true;
        public bool applyHandlingCentreOfMass = true;
        public bool applyHandlingInertia = true;

        [Header("Runtime input")]
        [Range(-1f, 1f)] public float steerInput;
        [Range(-1f, 1f)] public float throttleInput;
        [Range(0f, 1f)] public float brakeInput;
        [Range(0f, 1f)] public float handbrakeInput;
        public bool automaticTransmission = true;

        [Header("Runtime state (read only)")]
        [SerializeField] private float speedKph;
        [SerializeField] private float engineRPM;
        [SerializeField] private int currentGear = 1;
        [SerializeField] private bool grounded;

        private Rigidbody body;
        private WheelState[] state;
        private readonly RaycastHit[] raycastBuffer = new RaycastHit[16];
        private float gearChangeTimer;
        private float smoothedSteer;
        private const float Gravity = 9.80665f;
        private const float Rad2Deg = 57.2957795f;

        private sealed class WheelState
        {
            public float omega;
            public float compression;
            public float suspensionForce;
            public float load;
            public float steerAngle;
            public float spinDegrees;
            public bool isGrounded;
            public RaycastHit hit;
            public Vector3 wheelCentre;
            public Vector3 forward;
            public Vector3 right;
            public Vector3 normal;
            public Vector3 velocity;
            public float longitudinalSpeed;
            public float lateralSpeed;
            public float slipRatio;
            public float slipAngle;
            public float driveTorque;
            public float brakeTorque;
            public float appliedLongitudinalForce;
            public float appliedLateralForce;
        }

        public float SpeedKph { get { return speedKph; } }
        public float EngineRPM { get { return engineRPM; } }
        public int CurrentGear { get { return currentGear; } }
        public bool IsGrounded { get { return grounded; } }

        /// <summary>On tekerleklerin ortalama direksiyon acisi (derece, sag pozitif).</summary>
        public float FrontSteerAngle
        {
            get
            {
                if (state == null) return 0f;
                float sum = 0f; int n = 0;
                for (int i = 0; i < wheels.Length && i < state.Length; i++)
                    if (wheels[i] != null && wheels[i].isFrontAxle) { sum += state[i].steerAngle; n++; }
                return n > 0 ? sum / n : 0f;
            }
        }

        /// <summary>Tekerlegin yere temas noktasi (lastik izi ve duman icin).</summary>
        public bool WheelContact(int i, out Vector3 point, out Vector3 normal)
        {
            point = Vector3.zero; normal = Vector3.up;
            if (state == null || i < 0 || i >= state.Length || !state[i].isGrounded) return false;
            point = state[i].hit.point; normal = state[i].normal;
            return true;
        }

        /// <summary>Tekerlek kayma siddeti 0..1 (yanal ya da boyuna kayma).</summary>
        public float WheelSlip01(int i)
        {
            if (state == null || handling == null || i < 0 || i >= state.Length || !state[i].isGrounded) return 0f;
            float peakAngle = Mathf.Max(2f, handling.lateralGripAngle * 0.5f) / Rad2Deg;
            float a = Mathf.Abs(state[i].slipAngle) / (peakAngle * 1.6f);
            float r = Mathf.Abs(state[i].slipRatio) / (Mathf.Max(0.01f, handling.longitudinalPeakSlip) * 2.5f);
            return Mathf.Clamp01(Mathf.Max(a, r) - 0.15f);
        }

        /// <summary>Kopru profil ve tekerlekleri doldurduktan sonra elle cagirir (Awake yerine).</summary>
        public void Init()
        {
            body = GetComponent<Rigidbody>();
            if (handling == null)
            {
                Debug.LogError("CeyoVehicleController: Assign a CeyoHandlingProfile asset.", this);
                enabled = false;
                return;
            }

            if (wheels == null || wheels.Length < 2)
            {
                Debug.LogError("CeyoVehicleController: Assign at least two wheel hardpoints.", this);
                enabled = false;
                return;
            }

            state = new WheelState[wheels.Length];
            for (int i = 0; i < state.Length; i++) state[i] = new WheelState();

            if (applyHandlingMass) body.mass = handling.vehicleMass;
            if (applyHandlingCentreOfMass) body.centerOfMass = handling.centerOfMassOffset;
            if (applyHandlingInertia)
            {
                Vector3 inertia = body.inertiaTensor;
                body.inertiaTensor = Vector3.Scale(inertia, new Vector3(
                    Mathf.Max(0.05f, handling.inertiaScale.x),
                    Mathf.Max(0.05f, handling.inertiaScale.y),
                    Mathf.Max(0.05f, handling.inertiaScale.z)));
            }

            engineRPM = handling.engineIdleRPM;
            currentGear = 1;
        }

        /// <summary>Call from your own input system. All values are clamped to their documented ranges.</summary>
        public void SetInputs(float steer, float throttle, float brake, float handbrake)
        {
            steerInput = Mathf.Clamp(steer, -1f, 1f);
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            brakeInput = Mathf.Clamp01(brake);
            handbrakeInput = Mathf.Clamp01(handbrake);
        }

        private void FixedUpdate()
        {
            if (body == null || handling == null || state == null) return;

            float dt = Time.fixedDeltaTime;
            Vector3 velocity = body.velocity;
            speedKph = velocity.magnitude * 3.6f;
            gearChangeTimer = Mathf.Max(0f, gearChangeTimer - dt);
            smoothedSteer = Mathf.MoveTowards(smoothedSteer, steerInput, handling.steeringResponse * dt);

            CalculateWheelContactsAndSuspension(dt);
            CalculateEngineRPMAndShift(dt);
            CalculateSteeringAngles();
            DistributeDriveAndBrakeTorques();
            ApplyWheelTyreForces(dt);
            ApplyAntiRollBars();
            ApplyAerodynamics();
            UpdateWheelVisuals(dt);
        }

        private void CalculateWheelContactsAndSuspension(float dt)
        {
            grounded = false;
            int validWheelCount = 0;
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null && wheels[i].hardpoint != null) validWheelCount++;

            if (validWheelCount == 0) return;
            float massPerWheel = body.mass / validWheelCount;
            float travelDefault = Mathf.Max(0.05f, handling.suspensionTravel);

            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                WheelState ws = state[i];
                ws.isGrounded = false;
                ws.suspensionForce = 0f;
                ws.load = 0f;
                ws.compression = 0f;
                if (wheel == null || wheel.hardpoint == null) continue;

                float travel = wheel.EffectiveTravel(travelDefault);
                float radius = Mathf.Max(0.05f, wheel.radius);
                Vector3 up = transform.up;
                Vector3 origin = wheel.hardpoint.position;
                float castDistance = travel + radius + wheelContactSkin;
                RaycastHit hit;
                if (!FindGroundHit(origin, -up, castDistance, out hit))
                {
                    ws.omega = Mathf.MoveTowards(ws.omega, 0f, dt * 0.5f);
                    continue;
                }

                float rawCompression = (travel + radius - hit.distance) / travel;
                if (rawCompression < 0f) continue;
                ws.isGrounded = true;
                grounded = true;
                ws.hit = hit;
                ws.compression = Mathf.Clamp01(rawCompression);
                ws.normal = hit.normal.sqrMagnitude > 0.01f ? hit.normal.normalized : up;
                ws.wheelCentre = hit.point + ws.normal * radius;

                float desiredCompression = Mathf.Max(0.05f, handling.targetStaticCompression);
                float springRate = (body.mass * Gravity / validWheelCount) /
                                   (travel * desiredCompression) * (handling.springStrength / 2f);
                float pointVelocityUp = Vector3.Dot(body.GetPointVelocity(wheel.hardpoint.position), up);
                float compressionVelocity = -pointVelocityUp;
                float criticalDamping = 2f * Mathf.Sqrt(Mathf.Max(1f, springRate * massPerWheel));
                float dampingScale = compressionVelocity >= 0f
                    ? handling.compressionDamping
                    : handling.reboundDamping;
                float damper = criticalDamping * handling.suspensionDamperRatio * dampingScale;
                float spring = springRate * (ws.compression * travel);
                float suspensionForce = Mathf.Max(0f, spring + damper * compressionVelocity);

                ws.suspensionForce = suspensionForce;
                ws.load = suspensionForce;
                body.AddForceAtPosition(up * suspensionForce, wheel.hardpoint.position, ForceMode.Force);
            }
        }


        private bool FindGroundHit(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearestHit)
        {
            int hitCount = Physics.RaycastNonAlloc(origin, direction, raycastBuffer, distance, groundMask, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.MaxValue;
            nearestHit = new RaycastHit();
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = raycastBuffer[i];
                if (candidate.collider == null) continue;
                if (candidate.collider.attachedRigidbody == body) continue;
                if (candidate.collider.transform == transform || candidate.collider.transform.IsChildOf(transform)) continue;
                if (candidate.distance >= nearestDistance) continue;
                nearestDistance = candidate.distance;
                nearestHit = candidate;
                found = true;
            }
            return found;
        }

        private void CalculateEngineRPMAndShift(float dt)
        {
            float drivenOmegaSum = 0f;
            int drivenCount = 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                float axleShare = wheels[i].isFrontAxle ? handling.FrontDriveShare : handling.RearDriveShare;
                if (axleShare <= 0.001f) continue;
                drivenOmegaSum += Mathf.Abs(state[i].omega);
                drivenCount++;
            }

            float wheelOmega = drivenCount > 0 ? drivenOmegaSum / drivenCount : 0f;
            bool reverseRequested = throttleInput < -0.02f;
            float gearRatio = reverseRequested ? 3.33f : GetGearRatio(currentGear);
            float targetRPM = wheelOmega * handling.finalDriveRatio * gearRatio * 60f / (2f * Mathf.PI);
            if (targetRPM < handling.engineIdleRPM) targetRPM = handling.engineIdleRPM;
            if (throttleInput > 0.02f && !grounded)
                targetRPM = Mathf.Max(targetRPM, Mathf.Lerp(handling.engineIdleRPM, handling.engineRedlineRPM, throttleInput));

            float rpmRate = Mathf.Max(1f, handling.engineResponse) * 2200f;
            engineRPM = Mathf.MoveTowards(engineRPM, Mathf.Min(targetRPM, handling.engineRedlineRPM * 1.08f), rpmRate * dt);

            if (!automaticTransmission || gearChangeTimer > 0f || reverseRequested) return;
            float upThreshold = handling.engineRedlineRPM * 0.92f;
            float downThreshold = handling.engineRedlineRPM * 0.34f;
            if (engineRPM > upThreshold && currentGear < handling.gearCount)
                ChangeGear(currentGear + 1, handling.upshiftResponse);
            else if (engineRPM < downThreshold && currentGear > 1 && throttleInput > 0.05f)
                ChangeGear(currentGear - 1, handling.downshiftResponse);
        }

        private void ChangeGear(int nextGear, float shiftRate)
        {
            currentGear = Mathf.Clamp(nextGear, 1, handling.gearCount);
            gearChangeTimer = 0.22f / Mathf.Max(0.1f, shiftRate);
        }

        private float GetGearRatio(int gear)
        {
            int count = Mathf.Max(1, handling.gearCount);
            if (count == 1) return 1f;
            float t = (Mathf.Clamp(gear, 1, count) - 1f) / (count - 1f);
            return Mathf.Lerp(3.33f, 0.90f, t);
        }

        private float GetEngineTorqueFactor()
        {
            float t = Mathf.InverseLerp(handling.engineIdleRPM, handling.engineRedlineRPM, engineRPM);
            // Approximate broad mid-range torque plateau and power taper near redline.
            if (t < 0.45f) return Mathf.Lerp(0.68f, 1f, t / 0.45f);
            return Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(0.45f, 1f, t));
        }

        private void CalculateSteeringAngles()
        {
            float speedT = Mathf.Clamp01(speedKph / Mathf.Max(10f, handling.steeringFadeSpeedKph));
            float steeringScale = Mathf.Lerp(1f, handling.highSpeedSteeringScale, speedT);
            float baseAngle = smoothedSteer * handling.maximumSteeringAngle * steeringScale;
            float wheelBase = FindWheelBase();
            float halfTrack = FindHalfTrack();
            float baseRadians = Mathf.Abs(baseAngle) / Rad2Deg;
            float turningRadius = baseRadians > 0.001f ? wheelBase / Mathf.Tan(baseRadians) : 100000f;

            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                if (wheel == null || wheel.hardpoint == null || !wheel.isFrontAxle)
                {
                    state[i].steerAngle = 0f;
                    continue;
                }

                float angle = baseAngle;
                if (handling.useAckermannSteering && Mathf.Abs(baseAngle) > 0.1f && turningRadius > halfTrack + 0.05f)
                {
                    float wheelX = wheel.hardpoint.localPosition.x;
                    bool insideWheel = Mathf.Sign(wheelX) == Mathf.Sign(baseAngle);
                    float denominator = turningRadius + (insideWheel ? -halfTrack : halfTrack);
                    float ackermann = Mathf.Atan(wheelBase / Mathf.Max(0.05f, denominator)) * Rad2Deg;
                    angle = Mathf.Sign(baseAngle) * ackermann;
                }
                state[i].steerAngle = angle;
            }
        }

        private float FindWheelBase()
        {
            float front = float.MinValue;
            float rear = float.MaxValue;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheels[i].hardpoint == null) continue;
                float z = wheels[i].hardpoint.localPosition.z;
                if (wheels[i].isFrontAxle) front = Mathf.Max(front, z);
                else rear = Mathf.Min(rear, z);
            }
            return front > float.MinValue && rear < float.MaxValue ? Mathf.Max(0.5f, front - rear) : 2.5f;
        }

        private float FindHalfTrack()
        {
            float left = float.MinValue;
            float right = float.MaxValue;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheels[i].hardpoint == null) continue;
                float x = wheels[i].hardpoint.localPosition.x;
                left = Mathf.Max(left, x);
                right = Mathf.Min(right, x);
            }
            return left > float.MinValue && right < float.MaxValue ? Mathf.Max(0.2f, (left - right) * 0.5f) : 0.8f;
        }

        private void DistributeDriveAndBrakeTorques()
        {
            float gearRatio = throttleInput < -0.02f ? 3.33f : GetGearRatio(currentGear);
            float engineFactor = GetEngineTorqueFactor();
            float shiftCut = gearChangeTimer > 0f ? 0f : 1f;
            float speedLimit = Mathf.Max(1f, handling.topSpeedKph);
            float limiter = 1f - Mathf.InverseLerp(speedLimit * 0.94f, speedLimit, speedKph);
            float totalDriveForce = handling.enginePower * body.mass * Gravity * gearRatio *
                                   engineFactor * handling.drivetrainEfficiency * throttleInput * shiftCut * limiter;
            int frontDrivenCount = CountDrivenWheels(true);
            int rearDrivenCount = CountDrivenWheels(false);

            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                WheelState ws = state[i];
                ws.driveTorque = 0f;
                ws.brakeTorque = 0f;
                if (wheel == null) continue;

                float driveShare = wheel.isFrontAxle ? handling.FrontDriveShare : handling.RearDriveShare;
                int axleCount = wheel.isFrontAxle ? frontDrivenCount : rearDrivenCount;
                if (axleCount > 0)
                    ws.driveTorque = totalDriveForce * driveShare / axleCount * wheel.radius;

                float brakeBias = wheel.isFrontAxle ? handling.frontBrakeShare * 2f : (1f - handling.frontBrakeShare) * 2f;
                float brakeForceN = handling.brakeStrength * body.mass * Gravity * brakeBias * brakeInput;
                if (!wheel.isFrontAxle && wheel.receivesHandbrake)
                    brakeForceN += handling.handbrakeStrength * body.mass * Gravity * 2f * handbrakeInput;
                ws.brakeTorque = Mathf.Max(0f, brakeForceN * wheel.radius);
            }
        }

        private int CountDrivenWheels(bool front)
        {
            float share = front ? handling.FrontDriveShare : handling.RearDriveShare;
            if (share <= 0.001f) return 0;
            int count = 0;
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null && wheels[i].hardpoint != null && wheels[i].isFrontAxle == front) count++;
            return count;
        }

        private void ApplyWheelTyreForces(float dt)
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                WheelState ws = state[i];
                if (wheel == null || wheel.hardpoint == null || !ws.isGrounded)
                {
                    IntegrateFreeWheel(i, dt);
                    continue;
                }

                Quaternion steerRotation = Quaternion.AngleAxis(ws.steerAngle, transform.up);
                Vector3 wheelForward = Vector3.ProjectOnPlane(steerRotation * transform.forward, ws.normal).normalized;
                if (wheelForward.sqrMagnitude < 0.001f) wheelForward = Vector3.ProjectOnPlane(transform.forward, ws.normal).normalized;
                Vector3 wheelRight = Vector3.Cross(ws.normal, wheelForward).normalized;
                ws.forward = wheelForward;
                ws.right = wheelRight;
                ws.velocity = body.GetPointVelocity(ws.hit.point);
                ws.longitudinalSpeed = Vector3.Dot(ws.velocity, wheelForward);
                ws.lateralSpeed = Vector3.Dot(ws.velocity, wheelRight);

                float radius = Mathf.Max(0.05f, wheel.radius);
                float contactPatchSpeed = ws.omega * radius;
                float denom = Mathf.Max(handling.lowSpeedSlipReference,
                    Mathf.Max(Mathf.Abs(ws.longitudinalSpeed), Mathf.Abs(contactPatchSpeed)));
                ws.slipRatio = (contactPatchSpeed - ws.longitudinalSpeed) / denom;
                ws.slipAngle = Mathf.Atan2(ws.lateralSpeed, Mathf.Abs(ws.longitudinalSpeed) + 0.5f);

                float surfaceGrip = GetSurfaceGrip(ws.hit.collider);
                float axleGrip = wheel.isFrontAxle ? handling.FrontGripScale : handling.RearGripScale;
                float tractionG = Mathf.Max(0.05f, handling.peakGrip);
                float slidingG = Mathf.Clamp(handling.slidingGrip, 0.05f, tractionG);
                float maxForce = ws.load * tractionG * surfaceGrip * axleGrip;
                float minForce = ws.load * slidingG * surfaceGrip * axleGrip;

                float longShape = SlipCurve(Mathf.Abs(ws.slipRatio), handling.longitudinalPeakSlip);
                float longCapacity = Mathf.Lerp(maxForce, minForce, LongitudinalPostPeak(Mathf.Abs(ws.slipRatio)));
                float longitudinalForce = Mathf.Sign(ws.slipRatio) * longCapacity * longShape;

                float peakSlipAngle = Mathf.Max(2f, handling.lateralGripAngle * 0.5f) / Rad2Deg;
                float latShape = SlipCurve(Mathf.Abs(ws.slipAngle), peakSlipAngle);
                float lateralPostPeak = Mathf.Clamp01((Mathf.Abs(ws.slipAngle) - peakSlipAngle) / Mathf.Max(0.01f, peakSlipAngle * 2f));
                float lateralCapacity = Mathf.Lerp(maxForce, minForce, lateralPostPeak);
                float lateralForce = -Mathf.Sign(ws.lateralSpeed) * lateralCapacity * latShape;

                // Combined-slip friction ellipse: longitudinal and lateral demand share one contact patch.
                float combined = Mathf.Sqrt(
                    (maxForce > 0.001f ? longitudinalForce * longitudinalForce / (maxForce * maxForce) : 0f) +
                    (maxForce > 0.001f ? lateralForce * lateralForce / (maxForce * maxForce) : 0f));
                if (combined > 1f)
                {
                    longitudinalForce /= combined;
                    lateralForce /= combined;
                }

                Vector3 tyreForce = wheelForward * longitudinalForce + wheelRight * lateralForce;
                body.AddForceAtPosition(tyreForce, ws.hit.point, ForceMode.Force);
                ws.appliedLongitudinalForce = longitudinalForce;
                ws.appliedLateralForce = lateralForce;

                float angularAccelerationTorque = ws.driveTorque - longitudinalForce * radius;
                float brakeStep = ws.brakeTorque * dt;
                float angularMomentum = ws.omega * handling.wheelRotationalInertia + angularAccelerationTorque * dt;
                if (Mathf.Abs(angularMomentum) <= brakeStep)
                    ws.omega = 0f;
                else
                    ws.omega = (angularMomentum - Mathf.Sign(angularMomentum) * brakeStep) /
                               Mathf.Max(0.1f, handling.wheelRotationalInertia);

                ws.spinDegrees += ws.omega * dt * Rad2Deg;
            }
        }

        private static float SlipCurve(float slip, float peakSlip)
        {
            float x = Mathf.Clamp01(slip / Mathf.Max(0.0001f, peakSlip));
            return Mathf.Sin(x * Mathf.PI * 0.5f);
        }

        private float LongitudinalPostPeak(float slip)
        {
            float peak = Mathf.Max(0.01f, handling.longitudinalPeakSlip);
            return Mathf.Clamp01((slip - peak) / (peak * 3f));
        }

        private float GetSurfaceGrip(Collider surface)
        {
            if (surface == null) return 1f;
            CeyoSurfaceGrip custom = surface.GetComponent<CeyoSurfaceGrip>();
            if (custom == null) custom = surface.GetComponentInParent<CeyoSurfaceGrip>();
            if (custom == null) return 1f;
            float loss = Mathf.Max(0f, handling.surfaceGripLoss) * Mathf.Max(0f, custom.roughness);
            return Mathf.Clamp(custom.gripMultiplier * (1f - 0.15f * loss), 0.05f, 2f);
        }

        private void IntegrateFreeWheel(int index, float dt)
        {
            WheelState ws = state[index];
            float torque = ws.driveTorque;
            float momentum = ws.omega * handling.wheelRotationalInertia + torque * dt;
            float brakeStep = ws.brakeTorque * dt;
            if (Mathf.Abs(momentum) <= brakeStep) ws.omega = 0f;
            else ws.omega = (momentum - Mathf.Sign(momentum) * brakeStep) / Mathf.Max(0.1f, handling.wheelRotationalInertia);
            ws.spinDegrees += ws.omega * dt * Rad2Deg;
        }

        private void ApplyAntiRollBars()
        {
            if (handling.antiRollStrength <= 0.001f) return;
            ApplyAxleAntiRoll(true);
            ApplyAxleAntiRoll(false);
        }

        private void ApplyAxleAntiRoll(bool frontAxle)
        {
            int leftIndex = -1;
            int rightIndex = -1;
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null || wheels[i].hardpoint == null || wheels[i].isFrontAxle != frontAxle) continue;
                if (wheels[i].isLeftSide) leftIndex = i;
                else rightIndex = i;
            }
            if (leftIndex < 0 || rightIndex < 0) return;

            WheelState left = state[leftIndex];
            WheelState right = state[rightIndex];
            if (!left.isGrounded && !right.isGrounded) return;
            float travel = handling.suspensionTravel;
            float compressionDifference = (left.compression - right.compression) * travel;
            float antiRollRate = body.mass * Gravity * 0.45f / Mathf.Max(0.05f, travel) * handling.antiRollStrength;
            float force = compressionDifference * antiRollRate;
            if (left.isGrounded)
                body.AddForceAtPosition(transform.up * force, wheels[leftIndex].hardpoint.position, ForceMode.Force);
            if (right.isGrounded)
                body.AddForceAtPosition(transform.up * -force, wheels[rightIndex].hardpoint.position, ForceMode.Force);
        }

        private void ApplyAerodynamics()
        {
            Vector3 velocity = body.velocity;
            float speed = velocity.magnitude;
            if (speed < 0.1f) return;

            // aerodynamicResistance is not a physical Cd. 0.0001 is the documented game/native scale;
            // this converts it into a stable Unity acceleration approximation.
            float dragAcceleration = speed * speed * handling.aerodynamicResistance * 0.0001f;
            body.AddForce(-velocity.normalized * (body.mass * dragAcceleration), ForceMode.Force);

            if (handling.downforceStrength > 0f)
            {
                float downforceG = handling.downforceStrength <= 1f
                    ? 0.035f
                    : 0.035f * handling.downforceStrength * Mathf.Clamp01(speedKph / Mathf.Max(1f, handling.topSpeedKph));
                body.AddForce(-transform.up * body.mass * Gravity * downforceG, ForceMode.Force);
            }
        }

        private void UpdateWheelVisuals(float dt)
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                if (wheel == null || wheel.visual == null || wheel.hardpoint == null) continue;
                WheelState ws = state[i];
                float travel = wheel.EffectiveTravel(handling.suspensionTravel);
                Vector3 centre = ws.isGrounded
                    ? ws.wheelCentre
                    : wheel.hardpoint.position - transform.up * travel;
                wheel.visual.position = centre;

                Vector3 normal = ws.isGrounded ? ws.normal : transform.up;
                Vector3 forward = ws.forward.sqrMagnitude > 0.001f ? ws.forward :
                    Quaternion.AngleAxis(ws.steerAngle, transform.up) * transform.forward;
                Quaternion baseRotation = Quaternion.LookRotation(forward, normal);
                wheel.visual.rotation = baseRotation * Quaternion.AngleAxis(ws.spinDegrees, Vector3.right);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (wheels == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < wheels.Length; i++)
            {
                CeyoWheel wheel = wheels[i];
                if (wheel == null || wheel.hardpoint == null) continue;
                float travel = handling != null ? wheel.EffectiveTravel(handling.suspensionTravel) : 0.22f;
                Vector3 origin = wheel.hardpoint.position;
                Gizmos.DrawLine(origin, origin - transform.up * travel);
                Gizmos.DrawWireSphere(origin - transform.up * travel, wheel.radius);
            }
        }
#endif
    }
}
