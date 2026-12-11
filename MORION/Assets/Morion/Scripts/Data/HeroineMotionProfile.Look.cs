using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Head / neck / eyes look-at")]
        public bool LookEnabled = true;
        [Tooltip("Monsters inside this distance are looked at (m).")]
        public float LookMonsterRange = 8f;
        [Tooltip("Quest giver / shopkeeper inside this distance are looked at (m).")]
        public float LookNpcRange = 4f;
        [Tooltip("Height of an NPC's eyes above its root (m).")]
        public float LookNpcEyeHeight = 1.35f;
        [Tooltip("Targets further behind than this angle from the body's forward are dropped (deg).")]
        public float LookMaxTargetAngle = 115f;
        [Tooltip("How often targets are re-scanned (s).")]
        public float LookScanInterval = 0.25f;
        [Tooltip("Total head turn limits (deg).")]
        public float LookMaxYaw = 70f;
        public float LookMaxPitchDown = 28f;
        public float LookMaxPitchUp = 20f;
        [Tooltip("Share of the turn taken by upper spine / neck / head (sums to 1).")]
        public float LookSpineShare = 0.2f;
        public float LookNeckShare = 0.3f;
        public float LookHeadShare = 0.5f;
        [Tooltip("Head follow speed (1/s). Eyes use LookEyeSmoothing and lead the head.")]
        public float LookSmoothing = 6f;
        public float LookEyeSmoothing = 22f;
        [Tooltip("Max extra eye turn beyond the head (deg).")]
        public float LookEyeMaxYaw = 18f;
        public float LookEyeMaxPitch = 10f;
        [Tooltip("Weight blend speed when a target appears or goes (1/s).")]
        public float LookWeightRate = 4f;
        [Tooltip("Look weight while attacking or casting (the swing leads the eyes).")]
        public float LookAttackWeight = 0.35f;
        [Tooltip("With no target while moving, the head leads into turns: yaw = turn rate x this (s).")]
        public float LookTurnLead = 0.12f;
        [Tooltip("Idle glances: after standing still this long (s) with nothing to look at.")]
        public float IdleGlanceDelay = 2.5f;
        public Vector2 IdleGlanceEvery = new Vector2(2.5f, 5f);
        public float IdleGlanceHold = 1.2f;
        public float IdleGlanceYaw = 35f;
        public float IdleGlancePitch = 8f;
        [Tooltip("How much of the body lean/roll the head cancels so the gaze stays level (0..1).")]
        public float HeadStabilize = 0.5f;
    }
}
