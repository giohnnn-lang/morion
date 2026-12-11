using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        // Whole-body lean on PlayerController's visual root (under the spine lean in HeroineMotion.Gait).
        // Defaults equal the numbers that were written in PlayerController, except the turn-rate filter, which is new.
        [Header("Body lean and bank (PlayerController visual root)")]
        [Tooltip("Forward tip (degrees) at full move speed.")]
        public float BodyLeanPerSpeed = 7f;
        [Tooltip("How fast the lean and bank follow (1/s).")]
        public float BodyLeanSmoothing = 10f;
        [Tooltip("Bank into turns: degrees of roll per degree/second of turning, at full speed; and the most it banks.")]
        public float BankPerDegS = 0.03f;
        public float BankMaxDeg = 10f;
        [Tooltip("Turn rates above this (deg/s) count as an instant re-facing (attack/dodge snap), not a curve, and are capped " +
                 "before the bank sees them, so a snap does not throw her sideways for a frame.")]
        public float BankTurnRateCap = 540f;
        [Tooltip("Smoothing of the measured turn rate (1/s). Per-frame yaw steps are noisy at high frame rates; this keeps the bank calm.")]
        public float BankTurnRateSmoothing = 14f;

        [Header("Landing squash (PlayerController visual root)")]
        [Tooltip("Kick given by a full-strength landing.")]
        public float SquashKick = 6f;
        [Tooltip("Spring stiffness and damping of the squash (quick settle with a hint of overshoot).")]
        public float SquashStiffness = 110f;
        public float SquashDamping = 14f;
        [Tooltip("Widening (x/z) and flattening (y) per unit of squash.")]
        public float SquashWiden = 0.22f;
        public float SquashFlatten = 0.30f;
    }
}
