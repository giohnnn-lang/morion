using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Dodging her shots (MonsterAI.ShotDodge)")]
        [Tooltip("A nimble creature (the sidestep species) that sees one of her fireballs or bolts coming straight at it may hop out of its path, away from the side the shot is on, a beat before it arrives. It is evading while in the air, so the shot (and its homing) passes it by. Never the boss; only while it is after her; no rolls in the automated runs (tests turn it on).")]
        public bool ShotDodgeEnabled = true;
        [Tooltip("How far down the shot's line it looks (m), and how close to that line it must be to feel threatened (m).")]
        public float ShotDodgeRange = 10f;
        public float ShotDodgeLane = 1.3f;
        [Tooltip("Chance (0..1) it tries; its reaction time (s), never more than this share of the time until the shot arrives.")]
        [Range(0f, 1f)] public float ShotDodgeChance = 0.45f;
        public float ShotDodgeReact = 0.12f;
        [Range(0.1f, 0.9f)] public float ShotDodgeReactShare = 0.5f;
    }
}
