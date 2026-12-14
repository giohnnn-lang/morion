using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Foot tap (HeroineMotion.FootTap): left standing about a good while, she taps her toe in rounds to pass the time")]
        public bool FootTapEnabled = true;
        [Tooltip("Seconds of standing still before the tapping starts, and the most guard she can be on for it (0..1).")]
        public float FootTapDelay = 16f;
        public float FootTapMaxGuard = 0.05f;
        [Tooltip("Taps in a round, how fast they come (taps/s) and the rest between rounds (s).")]
        public int FootTapCount = 4;
        public float FootTapHz = 2.2f;
        public float FootTapRest = 3.5f;
        [Tooltip("How far her toes lift on each tap (deg), the small nod that goes with it (deg), and how fast it fades in or out (per s).")]
        public float FootTapToeDeg = 18f;
        public float FootTapNodDeg = 2.5f;
        public float FootTapFadeRate = 5f;
    }
}
