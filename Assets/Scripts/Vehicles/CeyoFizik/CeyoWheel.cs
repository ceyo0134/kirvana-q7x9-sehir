using System;
using UnityEngine;

namespace CeyoCityCarGame
{
    [Serializable]
    public sealed class CeyoWheel
    {
        public string wheelName = "Wheel";
        public Transform hardpoint;      // yayin ust ucu (+Y yukari)
        public bool isFrontAxle, isLeftSide, receivesHandbrake = true;
        public float radius = 0.34f;
    }
}
