using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Greeting bow (HeroineMotion.GreetBow): a villager's welcome bounce gets a small polite bow back")]
        public bool GreetBowEnabled = true;
        [Tooltip("Wait after the greeting before she bows (s), then down (s), held (s) and back up (s).")]
        public float GreetBowDelay = 0.3f;
        public float GreetBowDown = 0.35f;
        public float GreetBowHold = 0.3f;
        public float GreetBowUp = 0.5f;
        [Tooltip("How far her back tips forward (deg, shared between lower and upper back), the lower back's share, and how far her head dips on top (deg).")]
        public float GreetBowSpineDeg = 14f;
        [Range(0f, 1f)] public float GreetBowLowShare = 0.4f;
        public float GreetBowHeadDeg = 10f;
        [Tooltip("Her pace: the full bow at or under the first speed (m/s), none at or over the second.")]
        public float GreetBowStillSpeed = 0.6f;
        public float GreetBowNoneSpeed = 4f;
        [Tooltip("How close the greeted spot must be to her to count as her (m), and how far the villager may be (m).")]
        public float GreetBowMatch = 1.5f;
        public float GreetBowReach = 7f;
    }
}
