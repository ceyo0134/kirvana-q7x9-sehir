using UnityEngine;

namespace CeyoCityCarGame
{
    /// <summary>Optional surface component. Place on road/terrain colliders to tune tyre grip.</summary>
    [DisallowMultipleComponent]
    public sealed class CeyoSurfaceGrip : MonoBehaviour
    {
        [Range(0f, 2f)] public float gripMultiplier = 1f;
        [Tooltip("Scales surface grip loss caused by surfaceGripLoss.")]
        [Range(0f, 2f)] public float roughness = 0f;
    }
}
