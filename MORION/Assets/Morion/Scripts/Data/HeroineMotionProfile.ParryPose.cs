using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry pose (HeroineMotion.ParryPose): set behind the raised blade, and jolted when a bite is caught")]
        public bool ParryPoseEnabled = true;
        [Tooltip("Behind the blade: chest turn (deg), sink forward (deg), chin tuck (deg), sword shoulder lift (deg).")]
        public float ParryTurnDeg = 12f;
        public float ParrySinkDeg = 5f;
        public float ParryChinDeg = 6f;
        public float ParryShoulderDeg = 11f;
        [Tooltip("How fast she gets the blade up and lets it down (weight per second).")]
        public float ParryPoseInRate = 22f;
        public float ParryPoseOutRate = 6f;
        [Tooltip("A catch: the chest snaps back this far (deg) and settles over this long (s).")]
        public float ParryJoltDeg = 9f;
        public float ParryJoltSeconds = 0.3f;
    }
}
