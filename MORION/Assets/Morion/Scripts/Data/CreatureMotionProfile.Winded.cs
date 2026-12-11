using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Winded (MonsterBounce.Winded): after a long chase it pants, quick and deep, and hangs its head a little")]
        public bool WindedEnabled = true;
        [Tooltip("Moving faster than this share of its move speed counts as chasing (wandering is about 0.35).")]
        [Range(0.3f, 1f)] public float WindedChaseShare = 0.7f;
        [Tooltip("How fast chasing winds it (weight per second, 0.25 = fully winded after 4 s) and how fast it gets its breath back.")]
        public float WindedGainPerSecond = 0.25f;
        public float WindedRecoverPerSecond = 0.12f;
        [Tooltip("Breath rate and depth multipliers when fully winded (they show once it stops).")]
        public float WindedBreathRateMul = 2.2f;
        public float WindedBreathAmpMul = 1.8f;
        [Tooltip("Head-down tilt (deg) when fully winded and standing.")]
        public float WindedHangDeg = 4f;
    }
}
