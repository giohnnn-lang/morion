using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Potion shrug (HeroineMotion.PotionShrug): reaching for a potion she can't drink, she shakes her head and shrugs")]
        public bool PotionShrugEnabled = true;
        [Tooltip("How long the whole shrug lasts (s).")]
        public float PotionShrugSeconds = 0.9f;
        [Tooltip("How far (deg) and how many times she shakes her head.")]
        public float PotionShrugShakeDeg = 14f;
        public float PotionShrugShakes = 2f;
        [Tooltip("How far her shoulders rise (deg), and how far her head droops when none are left (deg).")]
        public float PotionShrugShoulderDeg = 7f;
        public float PotionShrugDroopDeg = 8f;
        [Tooltip("Share of the shake and shrug when she is only already full (no droop then).")]
        public float PotionShrugFullShare = 0.5f;
    }
}
