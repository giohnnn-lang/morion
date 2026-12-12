using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at birds flying off (HeroineMotion.LookBirds): a flock of ground birds bursting up near her draws her eyes as it rises")]
        public bool LookBirdsEnabled = true;
        [Tooltip("A flock within this many metres of her eyes catches her attention.")]
        public float LookBirdsRange = 12f;
        [Tooltip("She reacts this long (s) after they burst up, then follows the flock this long (s).")]
        public float LookBirdsDelay = 0.15f;
        public float LookBirdsSeconds = 1.6f;
        [Tooltip("Height (m) above the middle of the flock she looks at.")]
        public float LookBirdsLift = 0.05f;
    }
}
