using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Bloom bask (HeroineMotion.BloomBask): on her heal's blessed patch she tips her face up to its warm light")]
        public bool BloomBaskEnabled = true;
        [Tooltip("Seconds to ease fully in as she steps on, and back out.")]
        public float BloomBaskEase = 0.6f;
        [Tooltip("How far her face tips up (deg), and how far her chest lifts back (deg).")]
        public float BloomBaskHeadDeg = 8f;
        public float BloomBaskChestDeg = 3f;
    }
}
