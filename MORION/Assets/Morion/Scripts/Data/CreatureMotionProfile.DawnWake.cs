using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Dawn wake (MonsterBounce.DawnWake): dozed off in the night, it wakes with a big stretch when the night is over")]
        public bool DawnWakeEnabled = true;
        [Tooltip("It counts as having dozed off once its drowsiness reaches DawnWakeFrom, and as awake again at DawnWakeTo.")]
        [Range(0f, 1f)] public float DawnWakeFrom = 0.6f;
        [Range(0f, 1f)] public float DawnWakeTo = 0.1f;
        [Tooltip("It stretches only if the night has gone down to this much or less (otherwise something else woke it).")]
        [Range(0f, 1f)] public float DawnWakeNightMax = 0.3f;
        [Tooltip("How long the stretch lasts (s), how far it rears its face up (deg) and stretches tall (share).")]
        public float DawnWakeSeconds = 1.8f;
        public float DawnWakeRearDeg = 22f;
        public float DawnWakeStretch = 0.1f;
        [Tooltip("The little head shake at the end: how far (deg) and how many times.")]
        public float DawnWakeShakeDeg = 8f;
        public float DawnWakeShakes = 2f;
    }
}
