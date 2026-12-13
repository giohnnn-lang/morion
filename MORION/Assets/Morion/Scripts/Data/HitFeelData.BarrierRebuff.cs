using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Barrier rebuff (MonsterAI.BarrierRebuff): a bite her barrier takes without breaking throws the biter back")]
        public bool BarrierRebuffEnabled = true;
        [Tooltip("Speed of the slide it is thrown back with (m/s); a heavy one gets BarrierRebuffHeavyShare of it.")]
        public float BarrierRebuffSpeed = 7f;
        public float BarrierRebuffHeavyShare = 0.25f;
        [Tooltip("A light biter stays staggered this long (s); heavy ones are not staggered.")]
        public float BarrierRebuffStagger = 0.45f;
        [Tooltip("Sparks thrown from the point of the bite, in the barrier colour (0 = none).")]
        public int BarrierRebuffSparks = 10;
    }
}
