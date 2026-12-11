using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Sigh (HeroineMotion.Sigh): when a fight ends she lifts her shoulders, then lets them drop")]
        public bool SighEnabled = true;
        [Tooltip("Only after a fight where her ready stance reached at least this weight, and only if she is standing.")]
        [Range(0f, 1f)] public float SighMinGuard = 0.8f;
        [Tooltip("Seconds for the whole sigh: breath in, let go, settle.")]
        public float SighSeconds = 1.4f;
        [Tooltip("Shoulder lift at the breath in (deg); they drop half this far below rest as she lets go.")]
        public float SighShoulderDeg = 5f;
        [Tooltip("Chest lift at the breath in (deg); it sinks forward as she lets go.")]
        public float SighChestDeg = 3f;
        [Tooltip("Small nod as she lets go (deg).")]
        public float SighNodDeg = 3f;
        [Tooltip("Seconds off the ground that cut the sigh short (shorter blips are the controller's grounded flicker).")]
        public float SighAirCut = 0.2f;
    }
}
