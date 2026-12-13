using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Damage numbers sized by the hit: a hit bigger than her recent average reads larger, a small chip smaller")]
        public bool DmgScaleEnabled = true;
        [Tooltip("Size change per doubling of the hit against the running average (0.22 = a hit twice the average shows 22% larger).")]
        public float DmgScaleGain = 0.22f;
        [Tooltip("Smallest and largest size multiplier this rule may give.")]
        public float DmgScaleMin = 0.8f;
        public float DmgScaleMax = 1.4f;
        [Tooltip("How fast the running average follows new hits (0..1 per hit).")]
        public float DmgScaleAvgRate = 0.15f;
        [Tooltip("A hit at least this many times the average also lives a little longer, so a big blow stays readable.")]
        public float DmgScaleBigRatio = 2f;
        public float DmgScaleBigLife = 1.2f;
    }
}
