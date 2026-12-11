using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Breathing")]
        public bool BreathEnabled = true;
        [Tooltip("Breaths per second at rest / fully winded.")]
        public float BreathRate = 0.28f;
        public float BreathRateWinded = 0.62f;
        [Tooltip("Chest lift (upper spine pitch back, deg) at rest / fully winded.")]
        public float BreathChestDeg = 1.1f;
        public float BreathChestWindedDeg = 2.6f;
        [Tooltip("Shoulder rise (clavicles, deg) at rest / fully winded.")]
        public float BreathShoulderDeg = 1.2f;
        public float BreathShoulderWindedDeg = 3.0f;
        [Tooltip("Inhale share of a breath (0.5 = symmetric; real breathing inhales faster).")]
        [Range(0.2f, 0.8f)] public float BreathInhaleShare = 0.42f;
        [Tooltip("How fast running winds her (per second at full sprint speed) and how fast she recovers.")]
        public float WindGainPerSecond = 0.22f;
        public float WindRecoverPerSecond = 0.12f;
        [Tooltip("Planar speed (m/s) that counts as hard running.")]
        public float WindSpeed = 6f;

        [Header("Idle weight shift")]
        public bool WeightShiftEnabled = true;
        [Tooltip("Standing still this long (s) before the weight starts to shift.")]
        public float WeightShiftDelay = 1.5f;
        [Tooltip("One full left-right-left shift (s).")]
        public float WeightShiftPeriod = 7f;
        [Tooltip("Hip slide toward the standing leg (m) and hip roll (deg).")]
        public float WeightShiftAmount = 0.018f;
        public float WeightShiftRollDeg = 1.6f;
        [Tooltip("How much of the hip roll the spine cancels (keeps the shoulders level).")]
        public float WeightShiftSpineCounter = 0.85f;
        public float WeightShiftFadeRate = 1.2f;

        [Header("Hurt flinch")]
        public bool FlinchEnabled = true;
        [Tooltip("Spring kick on a hit (deg/s of upper-body recoil); crits multiply it.")]
        public float FlinchKick = 160f;
        public float FlinchCritMultiplier = 1.6f;
        public float FlinchHz = 4.2f;
        [Range(0f, 1f)] public float FlinchDamping = 0.42f;
        [Tooltip("Share of the recoil on spine / head; the head also snaps a little extra.")]
        public float FlinchSpineShare = 0.6f;
        public float FlinchHeadShare = 0.5f;
        [Tooltip("A hit also takes some breath (adds wind).")]
        public float FlinchWind = 0.15f;
    }
}
