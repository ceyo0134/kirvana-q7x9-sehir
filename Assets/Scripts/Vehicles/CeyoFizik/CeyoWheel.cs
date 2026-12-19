using System;
using UnityEngine;

namespace CeyoCityCarGame
{
    [Serializable]
    public sealed class CeyoWheel
    {
        public string wheelName = "Wheel";
        [Tooltip("Suspension hardpoint. Local +Y should point out of the chassis.")]
        public Transform hardpoint;
        [Tooltip("Optional wheel mesh. Its local axle should be +X and its forward direction +Z.")]
        public Transform visual;
        public bool isFrontAxle;
        public bool isLeftSide;
        public bool receivesHandbrake = true;
        [Min(0.05f)] public float radius = 0.34f;
        [Min(0.05f)] public float suspensionTravelOverride;

        public float EffectiveTravel(float defaultTravel)
        {
            return suspensionTravelOverride > 0.001f ? suspensionTravelOverride : defaultTravel;
        }
    }

}
