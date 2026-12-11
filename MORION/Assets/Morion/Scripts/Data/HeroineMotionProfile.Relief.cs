using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Relief (HeroineMotion.Relief): healed out of weariness, she lets out one deep breath")]
        public bool ReliefEnabled = true;
        [Tooltip("Only when she was at least this weary (0..1) as the heal lifted her above WearyHpFraction.")]
        [Range(0f, 1f)] public float ReliefMinWeary = 0.25f;
        [Tooltip("Wind (0..1) the breath jumps to: a slower, deeper breath that calms down as wind recovers.")]
        [Range(0f, 1f)] public float ReliefWind = 0.85f;
    }
}
