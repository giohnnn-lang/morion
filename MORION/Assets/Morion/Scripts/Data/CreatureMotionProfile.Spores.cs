using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Spores (MonsterBounce.Spores): a hit mushroom puffs a little cloud of spores off its cap (needs ShroomDetails)")]
        public bool SporesEnabled = true;
        [Tooltip("Spores for a plain hit, and how many times that for a crit and for the killing hit.")]
        public int SporeCount = 9;
        public float SporeCritMul = 1.6f;
        public float SporeKillMul = 2.5f;
        [Tooltip("Outward speed and upward speed at the start (m/s); drag slows them to a drift (1/s).")]
        public float SporeSpeed = 0.5f;
        public float SporeRise = 0.35f;
        public float SporeDrag = 1.6f;
        [Tooltip("Slow sinking once they have drifted (share of gravity; 0 = they hang in the air).")]
        public float SporeGravity = 0.015f;
        [Tooltip("Lifetime (s) and size (m), each varied by +-30%.")]
        public float SporeLife = 2.2f;
        public float SporeSize = 0.045f;
        public Color SporeColor = new Color(0.93f, 0.92f, 0.68f, 0.85f);
        [Tooltip("Where on the body they come from: share of its height up from the ground (1 = top of the cap).")]
        [Range(0f, 1f)] public float SporeFromHeight = 0.85f;
    }
}
