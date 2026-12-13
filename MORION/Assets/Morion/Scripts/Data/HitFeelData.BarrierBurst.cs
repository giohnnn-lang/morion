using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Barrier burst (Combatant.BarrierBurst): when her barrier is used up it bursts outward and shoves nearby creatures away (no damage)")]
        public bool BarrierBurstEnabled = true;
        [Tooltip("Reach of the burst (m).")]
        public float BarrierBurstRadius = 3.2f;
        [Tooltip("Shove speed at her side (m/s), and the share left at the edge of the reach.")]
        public float BarrierBurstSpeed = 9f;
        [Range(0f, 1f)] public float BarrierBurstEdge = 0.45f;
        [Tooltip("Share of the shove the boss takes.")]
        [Range(0f, 1f)] public float BarrierBurstBossShare = 0.25f;
        [Tooltip("Ground ring radius (m) in the barrier colour, and a small camera shake.")]
        public float BarrierBurstRing = 3f;
        public float BarrierBurstShake = 0.12f;
    }
}
