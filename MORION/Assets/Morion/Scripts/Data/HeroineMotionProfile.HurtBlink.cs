using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Hurt blink (HeroineMotion.HurtBlink): a hit makes her squeeze her eyes shut for a moment")]
        public bool HurtBlinkEnabled = true;
        [Tooltip("Extra time (s) the eyes stay shut on a hit, and on a critical hit, on top of BlinkHold.")]
        public float HurtBlinkHold = 0.12f;
        public float HurtBlinkHoldCrit = 0.2f;
    }
}
