using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Spacing (MonsterAI.Spacing): monsters after her keep a little room between them and fan out around her")]
        public bool SpacingEnabled = true;
        [Tooltip("Monsters closer than this (m, centre to centre) push apart; the push grows as they get closer.")]
        public float SpacingRadius = 1.3f;
        [Tooltip("Push speed at full overlap, as a share of its move speed.")]
        [Range(0f, 1.5f)] public float SpacingStrength = 0.8f;
    }
}
