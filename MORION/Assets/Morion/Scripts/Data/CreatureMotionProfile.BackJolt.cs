using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Back jolt (MonsterBounce.BackJolt): struck from behind, a creature jumps, stretches and glances back over its shoulder")]
        public bool BackJoltEnabled = true;
        [Tooltip("How long the jolt lasts (s), how high it jumps (m) and how much it stretches tall at the top (share).")]
        public float BackJoltSeconds = 0.5f;
        public float BackJoltHop = 0.22f;
        public float BackJoltStretch = 0.18f;
        [Tooltip("The glance back: how far it twists (deg) and how many times it wobbles before it settles.")]
        public float BackJoltGlanceDeg = 35f;
        public float BackJoltWobbles = 1.5f;
        [Tooltip("All of it is this much bigger when it had not noticed anyone (a sneak attack).")]
        public float BackJoltUnawareMul = 1.4f;
    }
}
