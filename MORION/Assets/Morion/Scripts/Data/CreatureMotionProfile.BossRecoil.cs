using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss hit recoil (BossPulse, needs BossDetails)")]
        [Tooltip("On a hit the boss's jelly body tips away from the attacker and slides a little, then sways back.")]
        public bool BossRecoilEnabled = true;
        [Tooltip("Peak tilt away from the hit (deg). Smaller than the small monsters: it is heavy.")]
        public float BossRecoilDeg = 6f;
        public float BossRecoilCritMul = 1.6f;
        public float BossRecoilMaxDeg = 14f;
        [Tooltip("Peak slide of the body along the hit (m, the feet stay put: the pivot moves, not the root).")]
        public float BossRecoilShove = 0.12f;
        public float BossRecoilMaxShove = 0.3f;
        [Tooltip("Slow, heavy spring: low Hz, a little overshoot so it rocks back toward the attacker.")]
        public float BossRecoilHz = 2.2f;
        [Range(0f, 1f)] public float BossRecoilDamping = 0.32f;
        [Tooltip("How much of the old random-side hit wobble stays once the recoil is on (0 = none, 1 = all).")]
        [Range(0f, 1f)] public float BossRecoilRandomWobble = 0.35f;
    }
}
