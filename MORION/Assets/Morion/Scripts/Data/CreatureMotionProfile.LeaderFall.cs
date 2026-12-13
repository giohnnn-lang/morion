using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Leader fall (MonsterAI.LeaderFall): when an elite falls, the light creatures near it lose heart")]
        [Tooltip("Whether this creature can lose heart when an elite close by falls.")]
        public bool LeaderFallEnabled = true;
        [Tooltip("Reach from the fallen elite (m), read from the elite's profile.")]
        public float LeaderFallRadius = 7f;
        [Tooltip("Chance (0..1) that a creature in reach turns and runs (MonsterAI.Flee) rather than only holding back.")]
        public float LeaderFallFleeChance = 0.55f;
        [Tooltip("One that stays still waits at least this long (s) before its next bite.")]
        public float LeaderFallDelay = 1.1f;
    }
}
