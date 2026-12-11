using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Swing aim: which creature a swing turns to, and how she turns (PlayerController)")]
        [Tooltip("Creatures within this range (m) can be aimed at.")]
        public float AimRange = 3.2f;
        [Tooltip("Prefer the creature in the direction she is pushing (or facing). 0 = simply the nearest (old rule); " +
                 "1 = one straight behind her counts as twice as far away as one in front.")]
        [Range(0f, 2f)] public float AimFacingWeight = 0.6f;
        [Tooltip("Closer than this (m) she swings in place instead of stepping in.")]
        public float AimInReach = 1.3f;
        [Tooltip("How fast she turns to the target (1/s). 0 = the old instant snap. 30 turns her 98% of the way before " +
                 "the blade lands (0.13 s), without a one-frame pop.")]
        public float AimTurnRate = 30f;
        [Tooltip("For how long (s) after a swing the aim turn keeps steering her.")]
        public float AimTurnSeconds = 0.15f;
    }
}
