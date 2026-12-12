using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Air pose (HeroineMotion.AirPose): chin up on the way up, eyes on the landing on the way down")]
        public bool AirPoseEnabled = true;
        [Tooltip("Off the ground this long (s) before the pose starts, so walking off small bumps does not trigger it.")]
        public float AirPoseDelay = 0.08f;
        [Tooltip("How fast the pose comes in and goes away (weight per second).")]
        public float AirPoseRate = 6f;
        [Tooltip("Vertical speed (m/s, up or down) at which the pose is full.")]
        public float AirPoseRefSpeed = 5f;
        [Tooltip("Rising: head tips up and chest leans back (deg).")]
        public float AirRiseHeadDeg = 6f;
        public float AirRiseChestDeg = 2f;
        [Tooltip("Falling: head tips down toward the landing and chest leans forward (deg).")]
        public float AirFallHeadDeg = 10f;
        public float AirFallChestDeg = 4f;
    }
}
