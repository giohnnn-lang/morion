using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        // MonsterAI's attack, stagger and steering. Defaults equal the numbers that were written in MonsterAI,
        // except the two new smoothing values (pounce release, pose blend).
        [Header("Attack: crouch (warning), pounce, settle (MonsterAI)")]
        [Tooltip("Seconds of the readable crouch before the pounce, of the pounce, and of the settle after it.")]
        public float AttackWindup = 0.42f;
        public float AttackPounce = 0.2f;
        public float AttackRecover = 0.25f;
        [Tooltip("Seconds between attacks.")]
        public float AttackCooldown = 1.5f;
        [Tooltip("Knockback (m/s) the bite gives the heroine.")]
        public float AttackKnockback = 3f;
        [Tooltip("Crouch: back (m), widen and flatten (scale share), tilt back (deg).")]
        public float CrouchBack = 0.25f;
        public float CrouchWiden = 0.18f;
        public float CrouchFlatten = 0.22f;
        public float CrouchTiltDeg = 10f;
        [Tooltip("Pounce arc: height (m), forward (m), narrow and stretch (scale share), tilt forward (deg).")]
        public float PounceHeight = 0.45f;
        public float PounceForward = 0.75f;
        public float PounceNarrow = 0.12f;
        public float PounceStretch = 0.2f;
        public float PounceTiltDeg = 22f;
        [Tooltip("Share of the pounce over which the crouch springs open. The pose used to snap from full crouch to " +
                 "upright on the pounce's first frame; now it releases over this share (0 = the old snap).")]
        [Range(0f, 1f)] public float PounceRelease = 0.35f;
        [Tooltip("Squash-and-stretch wobble while settling (scale share).")]
        public float RecoverWobble = 0.14f;

        [Header("Stagger when hit (MonsterAI)")]
        public float StaggerSeconds = 0.28f;
        public float StaggerCritSeconds = 0.45f;
        public float StaggerTiltDeg = 24f;
        public float StaggerShakeDeg = 5f;
        [Tooltip("Shake speed (radians per second of the sine).")]
        public float StaggerShakeRate = 45f;

        [Header("Pose changes and steering (MonsterAI)")]
        [Tooltip("When the action changes (hit mid-crouch, attack ends) the body blends to the new pose over this many " +
                 "seconds instead of jumping (0 = jump).")]
        public float PoseBlendSeconds = 0.07f;
        [Tooltip("How fast it turns to face where it goes, and how fast its speed follows (1/s).")]
        public float TurnRate = 8f;
        public float MoveSmoothing = 8f;
        [Tooltip("Wandering when the heroine is out of sight: new spot every N s, within this radius (m), at this share of move speed.")]
        public float WanderInterval = 2.5f;
        public float WanderRadius = 4f;
        public float WanderSpeedShare = 0.35f;
    }
}
