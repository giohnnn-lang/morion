using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dappled light under trees (CanopyDapple)")]
        [Tooltip("Soft spots of sunlight shimmer inside the shade each tree casts on the ground and the grass, as if the sun comes through moving leaves.")]
        public bool DappleEnabled = true;
        [Tooltip("Size of one light spot (m).")]
        public float DappleSpotSize = 0.55f;
        [Tooltip("Higher = fewer, smaller spots (0..1 of the noise).")]
        [Range(0f, 1f)] public float DappleThreshold = 0.58f;
        [Tooltip("Edge softness of a spot.")]
        [Range(0.01f, 0.5f)] public float DappleSoftness = 0.12f;
        [Tooltip("How much sun a spot lets through (0..1 of full sunlight).")]
        [Range(0f, 1f)] public float DappleStrength = 0.8f;
        [Tooltip("How fast the spots shimmer, and how far (m) they wobble as the leaves move.")]
        public float DappleShimmerSpeed = 1.2f;
        public float DappleWobble = 0.06f;
        [Tooltip("Shade disc radius = the tree crown's half width x this.")]
        public float DappleRadiusMul = 0.9f;
        [Tooltip("Height of the crown centre as a fraction of the tree's height (0 = root, 1 = top).")]
        [Range(0f, 1f)] public float DappleCrownHeight = 0.65f;
        [Tooltip("Only the nearest trees (up to 24) within this distance (m) of the heroine get flecks.")]
        public float DappleMaxDistance = 45f;
    }
}
