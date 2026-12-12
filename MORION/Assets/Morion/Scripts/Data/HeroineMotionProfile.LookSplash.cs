using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at a splash (HeroineMotion.LookSplash): a fish leaping in the pond near her draws her eyes along its arc")]
        public bool LookSplashEnabled = true;
        [Tooltip("Splashes within this many metres of her eyes catch her attention.")]
        public float LookSplashRange = 9f;
        [Tooltip("She reacts this long (s) after the splash, then keeps her eyes there (on the fish while it is in the air) this long (s) after the last splash of the leap.")]
        public float LookSplashDelay = 0.12f;
        public float LookSplashSeconds = 1.4f;
        [Tooltip("Height (m) above the splash point she looks at.")]
        public float LookSplashLift = 0.05f;
    }
}
