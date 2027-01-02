namespace CeyoCityCarGame
{
    /// <summary>Ceyo Fizigi ayarlari. Arabaya ozel olanlar CarDef'ten doldurulur (CeyoKopru.MakeProfile).</summary>
    public sealed class CeyoHandlingProfile
    {
        // arabaya gore
        public float acceleration = 8f;            // m/s^2 (kalkis)
        public float topSpeed = 60f;               // m/s
        public int gearCount = 5;
        public float frontDriveShare = 0f;         // 0 arkadan, 1 onden
        public float maximumSteeringAngle = 34f;
        public float peakGrip = 1.6f;              // g
        public float brakeDeceleration = 11f;
        // ortak
        public float shiftTime = 0.16f;
        public float centerOfMassHeight = 0.34f;
        public UnityEngine.Vector3 inertiaScale = new UnityEngine.Vector3(1f, 1.15f, 1.2f);
        public float steeringResponse = 4.2f, counterSteer = 0.62f, stability = 1f;
        public float peakSlip = 0.12f, peakSlipAngle = 8f, slideRatio = 0.84f;
        public float wheelInertia = 1.6f, rollingDrag = 0.003f, forceHeight = 0.18f;
        public float suspensionTravel = 0.22f, staticCompression = 0.42f, damperRatio = 0.5f, antiRollStrength = 0.6f;
    }
}
