using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Sidestep (MonsterAI.Sidestep): a nimble creature in front of her and within reach may hop aside as she starts a swing, slipping the blade (her swing misses it while it is in the air), then snaps back in with a quick bite. Never the boss; no rolls in the automated runs")]
        public bool SidestepEnabled = true;
        [Tooltip("Species that do it (ids, comma-separated).")]
        public string SidestepSpecies = "fox";
        [Tooltip("Chance per swing; it has to be within this range of her (m) and in front of her (dot of her facing toward it, at least); seconds before it can do it again.")]
        public float SidestepChance = 0.3f;
        public float SidestepRange = 3f;
        public float SidestepFacing = 0.4f;
        public float SidestepCooldown = 4f;
        [Tooltip("The hop: sideways distance (m), time (s), height (m), crouch before and squash on landing (share), lean into the hop (degrees).")]
        public float SidestepDistance = 1.8f;
        public float SidestepSeconds = 0.24f;
        public float SidestepHeight = 0.35f;
        public float SidestepSquash = 0.18f;
        public float SidestepLean = 14f;
        [Tooltip("After landing its next bite comes no later than this (s). Text shown over it as it slips the blade (empty for none).")]
        public float SidestepCounterAfter = 0.15f;
        public string SidestepText = "회피";
    }
}
