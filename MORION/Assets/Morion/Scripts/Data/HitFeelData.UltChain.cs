using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Chain bloom (Player/UltimateStrike.Chain): a foe the ultimate fells bursts into a small bloom of its own")]
        public bool UltChainEnabled = true;
        [Tooltip("How far the small bloom reaches (m) and how many other foes it can strike at most.")]
        public float UltChainRadius = 2.8f;
        public int UltChainMax = 4;
        [Tooltip("Share of the ultimate's blow each foe in the small bloom takes, and how hard it is thrown back.")]
        public float UltChainShare = 0.35f;
        public float UltChainKnock = 4f;
        [Tooltip("Sparks where the fallen foe bursts, and on each foe the small bloom strikes.")]
        public int UltChainSparks = 14;
        public int UltChainSparksPerFoe = 6;
    }
}
