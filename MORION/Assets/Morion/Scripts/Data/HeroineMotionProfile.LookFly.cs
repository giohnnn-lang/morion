using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at butterflies (HeroineMotion.LookFly): with nothing else to watch, her eyes follow a butterfly a while")]
        public bool LookFlyEnabled = true;
        [Tooltip("Butterflies within this many metres of her eyes catch her attention.")]
        public float LookFlyRange = 6f;
        [Tooltip("She follows one this long (s), then looks away for LookFlyCooldown (s).")]
        public float LookFlyMaxSeconds = 2.5f;
        public float LookFlyCooldown = 6f;
    }
}
