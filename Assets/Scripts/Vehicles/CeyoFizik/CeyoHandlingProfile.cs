using UnityEngine;

namespace CeyoCityCarGame
{
    /// <summary>
    /// Unity-side interpretation of Ceyo vehicle tuning values.
    /// Values retain their Ceyo tuning names where possible. This is a calibrated recreation,
    /// not any third-party proprietary implementation.
    /// </summary>
    [CreateAssetMenu(menuName = "Ceyo City Car Game/Handling Data", fileName = "CeyoHandling")]
    public sealed class CeyoHandlingProfile : ScriptableObject
    {
        [Header("Physical")]
        [Min(100f)] public float vehicleMass = 1500f;
        [Min(0f)] public float aerodynamicResistance = 8f;
        public Vector3 centerOfMassOffset = new Vector3(0f, 0f, -0.12f);
        public Vector3 inertiaScale = new Vector3(1f, 1.25f, 1.5f);

        [Header("Transmission")]
        [Range(0f, 1f)] public float frontDriveShare = 0f;
        [Range(0.01f, 1.5f)] public float enginePower = 0.30f;
        [Range(1, 7)] public int gearCount = 5;
        [Min(1f)] public float topSpeedKph = 180f;
        [Range(0.1f, 5f)] public float engineResponse = 1f;
        [Range(0.1f, 10f)] public float upshiftResponse = 2.5f;
        [Range(0.1f, 10f)] public float downshiftResponse = 2f;
        [Min(1000f)] public float engineRedlineRPM = 6500f;
        [Min(500f)] public float engineIdleRPM = 900f;
        [Min(1f)] public float finalDriveRatio = 3.2f;
        [Min(0.1f)] public float drivetrainEfficiency = 0.88f;

        [Header("Brakes and Steering")]
        [Range(0f, 2f)] public float brakeStrength = 0.35f;
        [Range(0f, 1f)] public float frontBrakeShare = 0.55f;
        [Range(0f, 2f)] public float handbrakeStrength = 0.8f;
        [Range(1f, 90f)] public float maximumSteeringAngle = 35f;
        [Range(0.05f, 1f)] public float highSpeedSteeringScale = 0.38f;
        [Min(10f)] public float steeringFadeSpeedKph = 110f;
        [Min(0.1f)] public float steeringResponse = 5f;
        public bool useAckermannSteering = true;

        [Header("Tyres / Grip")]
        [Range(0.1f, 5f)] public float peakGrip = 2.0f;
        [Range(0.1f, 5f)] public float slidingGrip = 1.65f;
        [Range(5f, 45f)] public float lateralGripAngle = 22.5f;
        [Range(0f, 1f)] public float frontGripShare = 0.5f;
        [Range(0f, 3f)] public float surfaceGripLoss = 1f;
        [Min(0.01f)] public float longitudinalPeakSlip = 0.13f;
        [Range(0.05f, 2f)] public float lowSpeedSlipReference = 1.5f;
        [Range(0.1f, 5f)] public float wheelRotationalInertia = 1.4f;

        [Header("Suspension")]
        [Range(0.1f, 10f)] public float springStrength = 2f;
        [Range(0.05f, 5f)] public float compressionDamping = 1f;
        [Range(0.05f, 5f)] public float reboundDamping = 1.5f;
        [Range(0.05f, 1f)] public float suspensionTravel = 0.22f;
        [Range(0f, 5f)] public float antiRollStrength = 0.8f;
        [Range(0.05f, 0.8f)] public float targetStaticCompression = 0.32f;
        [Range(0.1f, 1f)] public float suspensionDamperRatio = 0.38f;

        [Header("Optional Aero")]
        [Range(0f, 10f)] public float downforceStrength = 0.5f;

        /// <summary>Ceyo vehicle simulation-style front axle share; 0 = RWD, 0.5 = even AWD, 1 = FWD.</summary>
        public float FrontDriveShare
        {
            get
            {
                // The Ceyo drive-share mapping treats values near the endpoints as pure axle drive.
                if (frontDriveShare < 0.1f) return 0f;
                if (frontDriveShare > 0.9f) return 1f;
                return Mathf.Clamp01(frontDriveShare);
            }
        }

        public float RearDriveShare { get { return 1f - FrontDriveShare; } }

        public float FrontGripScale { get { return Mathf.Clamp(frontGripShare * 2f, 0.05f, 2f); } }
        public float RearGripScale { get { return Mathf.Clamp((1f - frontGripShare) * 2f, 0.05f, 2f); } }

        private void OnValidate()
        {
            gearCount = Mathf.Clamp(gearCount, 1, 7);
            slidingGrip = Mathf.Min(slidingGrip, peakGrip);
            engineIdleRPM = Mathf.Min(engineIdleRPM, engineRedlineRPM - 100f);
        }
    }
}
