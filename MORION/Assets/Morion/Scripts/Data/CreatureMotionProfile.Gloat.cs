using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Gloat (MonsterAI.Gloat): after a bite lands it does a couple of pleased little hops, a short opening for her")]
        public bool GloatEnabled = true;
        [Tooltip("How long the gloat adds to the end of the attack (s).")]
        public float GloatSeconds = 0.45f;
        [Tooltip("Number of hops, their height (m) and the stretch at the top of each (share of height).")]
        public int GloatHops = 2;
        public float GloatHeight = 0.12f;
        public float GloatStretch = 0.1f;
    }
}
