using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Sword swing: anticipation and follow-through (upper body)")]
        [Tooltip("Before the blade lands the upper body winds the other way, then whips through past the swing and settles.")]
        public bool SwingEnabled = true;
        [Tooltip("Wind-up twist against the swing (deg, peak).")]
        public float SwingAnticipationDeg = 6f;
        [Tooltip("Follow-through twist into the swing after the blade lands (deg, peak).")]
        public float SwingFollowDeg = 14f;
        [Tooltip("Forward lean into the strike (deg, peak).")]
        public float SwingLeanDeg = 5f;
        [Tooltip("Combo finisher (3rd swing) multiplier.")]
        public float SwingFinisherMul = 1.4f;
        [Tooltip("Follow-through direction per combo step (x = 1st Slash, y = 2nd Attack2, z = 3rd Slash): -1 twists left, +1 right. Flip one if a clip swings the other way.")]
        public Vector3 SwingSigns = new Vector3(-1f, 1f, -1f);
        [Tooltip("When the follow-through kicks in, as a fraction of PlayerController.StrikeDelay (1 = when the hit lands).")]
        public float SwingStrikeFraction = 0.7f;
        public float SwingHz = 3.2f;
        [Range(0f, 1f)] public float SwingDamping = 0.45f;
        [Tooltip("Share of the twist the head undoes so the eyes stay on the target (0..1).")]
        public float SwingHeadCounter = 0.6f;
    }
}
