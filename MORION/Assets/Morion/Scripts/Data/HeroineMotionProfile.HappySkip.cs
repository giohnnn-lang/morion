using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Happy skip (HeroineMotion.HappySkip): after a good find or a level up she walks with a spring in her step for a while")]
        public bool HappySkipEnabled = true;
        [Tooltip("How long (s) the good mood lasts; it fades over the last part (s).")]
        public float HappySkipSeconds = 14f;
        public float HappySkipFade = 3f;
        [Tooltip("Only while moving at least this fast (m/s); not on guard above this share.")]
        public float HappySkipMinSpeed = 0.6f;
        [Range(0f, 1f)] public float HappySkipMaxGuard = 0.2f;
        [Tooltip("Each step: a quick bounce lasting this long (s): shoulders pop up (deg), chest lifts (deg) and the head tilts toward the stepping foot (deg).")]
        public float HappySkipStepSeconds = 0.32f;
        public float HappySkipShoulderDeg = 7f;
        public float HappySkipChestDeg = 3f;
        public float HappySkipHeadTiltDeg = 7f;
    }
}
