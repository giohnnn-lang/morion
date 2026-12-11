using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Whiff: a bite she dodged overreaches (MonsterAI)")]
        [Tooltip("Extra seconds the creature spends recovering after a bite the heroine dodged: a window to hit back. 0 = none (old rule).")]
        [Range(0f, 1.5f)] public float WhiffExtraSeconds = 0.45f;
        [Tooltip("How far it pitches forward (deg) and slides on (m) at the middle of the overreach; it eases in and out.")]
        public float WhiffTiltDeg = 14f;
        public float WhiffForward = 0.12f;
    }
}
