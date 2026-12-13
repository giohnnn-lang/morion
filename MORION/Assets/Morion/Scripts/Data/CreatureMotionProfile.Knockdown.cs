using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Ultimate knockdown (MonsterAI.Knockdown): a creature the ultimate's bloom hits and leaves alive is knocked flat")]
        public bool KnockdownEnabled = true;
        [Tooltip("The fall onto its back, away from her: length (s), how far it tips (deg) and how far it sinks (m).")]
        public float KnockFallSeconds = 0.2f;
        public float KnockFallDeg = 80f;
        public float KnockDrop = 0.06f;
        [Tooltip("The thump as it lands: squash share, eased out over the first quarter of the lie.")]
        public float KnockLandSquash = 0.25f;
        [Tooltip("Lying there dazed (s), its legs kicking: rate (Hz) and size (deg) of the kick, dying away.")]
        public float KnockLieSeconds = 0.9f;
        public float KnockKickHz = 6f;
        public float KnockKickDeg = 6f;
        [Tooltip("Scrambling up: length (s) and the little hop it gives (m).")]
        public float KnockRiseSeconds = 0.35f;
        public float KnockRiseHop = 0.25f;
        [Tooltip("Dust puffed up as it hits the ground, and whether dizzy stars circle it while it lies there.")]
        public int KnockDust = 12;
        public bool KnockStars = true;
        [Tooltip("It cannot be knocked down again for this long after it gets up (s).")]
        public float KnockCooldown = 1.5f;
    }
}
