using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Loot landing in a pond: a splash and a ring when it lands, slow rings while it floats there (Combat/LootFx.Water)")]
        public bool LootWaterEnabled = true;
        [Tooltip("Droplets and splash size when a drop lands in pond water.")]
        public int LootWaterDroplets = 8;
        public float LootWaterScale = 0.8f;
        [Tooltip("While it floats: a slow ring every this many seconds, at this size.")]
        public float LootWaterRingEvery = 1.6f;
        public float LootWaterRingScale = 0.6f;
        [Tooltip("Its ground shadow is this share as dark on the water.")]
        [Range(0f, 1f)] public float LootWaterShadowShare = 0.35f;
    }
}
