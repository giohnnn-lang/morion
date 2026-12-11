using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Feet stay reachable (pelvis settles when a straight leg can't reach its planted foot)")]
        [Tooltip("When the idle weight shift, hip roll or a hit shove lifts one hip so far that a near-straight leg can no longer reach its planted foot, the pelvis sinks just enough for the foot to stay on the ground. Most it may sink (m).")]
        public float FootReachDropMax = 0.06f;
        [Tooltip("Share of the full leg length the solver may use (a hair under 1 keeps the knee from snapping straight).")]
        [Range(0.95f, 1f)] public float FootReachShare = 0.995f;
    }
}
