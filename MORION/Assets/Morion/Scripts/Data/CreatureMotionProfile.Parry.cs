using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Parried (MonsterAI.Parry): a bite she turns aside leaves the creature reeling and shoved back (not the boss)")]
        [Tooltip("How long it reels (s), in the stagger pose.")]
        public float ParryStaggerSeconds = 0.75f;
        [Tooltip("Shove away from her (m/s).")]
        public float ParryShove = 5.5f;
    }
}
