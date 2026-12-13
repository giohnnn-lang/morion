using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Running strike (PlayerController.RunStrike): the first swing out of a sprint")]
        [Tooltip("Swinging while sprinting turns the first swing of a chain into a running strike: a longer, faster step-in, a harder hit that shoves further, a burst of dust at her feet and a ring where the blade lands. Off in the automated runs (tests turn it on).")]
        public bool RunStrikeEnabled = true;
        [Tooltip("She must be moving at least this share of her run speed (sprint is 1.5x) for the swing to count as running.")]
        public float RunStrikeMinSpeedShare = 1.2f;
        [Tooltip("Step-in speed (x LungeSpeed) and how long it lasts (s).")]
        public float RunStrikeLungeMul = 1.9f;
        public float RunStrikeLungeSeconds = 0.2f;
        [Tooltip("Damage and knockback multipliers of the running strike.")]
        public float RunStrikeDamageMul = 1.3f;
        public float RunStrikeKnockMul = 1.6f;
        [Tooltip("Look: dust puffs at her feet as she pushes off, ring radius (m) and colour where the blade lands.")]
        public int RunStrikeDust = 9;
        public float RunStrikeRing = 1.1f;
        public Color RunStrikeRingColor = new Color(1f, 0.92f, 0.76f, 0.85f);
    }
}
