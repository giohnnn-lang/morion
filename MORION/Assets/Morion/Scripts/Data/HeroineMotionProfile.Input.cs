using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Input buffer: a press made a moment too early still counts")]
        [Tooltip("How long an attack or dodge press is remembered while she can't act yet (s). Short on purpose, " +
                 "so a press just before a swing ends chains into the next one, but mashing never queues stale attacks.")]
        public float InputBufferSeconds = 0.2f;
        [Tooltip("How far through a dodge (0..1) an attack may cut it short and swing out of the roll. 1 = never.")]
        [Range(0f, 1f)] public float DodgeAttackCancelProgress = 0.55f;
        [Tooltip("Time after a swing in which the next swing continues the combo instead of starting over (s).")]
        public float ComboWindowSeconds = 0.9f;
    }
}
