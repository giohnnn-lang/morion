using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Effort squint (HeroineMotion.Squint): her eyes narrow as she puts her weight into a swing")]
        public bool SquintEnabled = true;
        [Tooltip("How far the lids close at the strike, as a share of a full blink.")]
        [Range(0f, 1f)] public float SquintShare = 0.35f;
        [Tooltip("The finisher (third swing) squints this much harder (capped at a full blink).")]
        public float SquintFinisherMul = 1.4f;
        [Tooltip("Seconds from the swing start to the narrowest, held, then easing back open.")]
        public float SquintRise = 0.12f;
        public float SquintHold = 0.06f;
        public float SquintRelax = 0.3f;
    }
}
