using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Catch (HeroineMotion.Catch): a drop flying into her lifts her chest and chin for a moment")]
        public bool CatchEnabled = true;
        [Tooltip("Spring kick (deg/s), frequency (Hz) and damping of the lift.")]
        public float CatchKick = 90f;
        public float CatchHz = 3.5f;
        [Range(0f, 1f)] public float CatchDamping = 0.45f;
        [Tooltip("How much of the lift goes to the chest and to the head.")]
        public float CatchSpineShare = 0.6f;
        public float CatchHeadShare = 0.6f;
    }
}
