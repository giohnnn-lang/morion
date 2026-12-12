using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Barrier hits (BarrierFx): a blow the barrier takes sends a ripple across its shell where it struck; the blow that uses it up shatters it into shards that fly off and fall, and the bubble goes")]
        public bool BarrierFxEnabled = true;
        [Tooltip("The bubble's radius and the height of its middle above her feet (m), matching the barrier bubble.")]
        public float BarrierRadius = 1.15f;
        public float BarrierCenter = 1f;
        [Tooltip("Ripple: how far round the shell it spreads from the struck point (degrees), its time (game s), band width (share of the spread), brightness.")]
        public float BarrierCap = 60f;
        public float BarrierRippleSeconds = 0.35f;
        public float BarrierRippleWidth = 0.25f;
        public float BarrierBrightness = 1.4f;
        public Color BarrierColor = new Color(0.55f, 0.85f, 1f);
        [Tooltip("Shatter: shard count, size (m), outward speed (m/s), fall (m/s^2), spin (degrees/s), how long they last (game s).")]
        public int BarrierShards = 16;
        public float BarrierShardSize = 0.28f;
        public float BarrierShardSpeed = 4.5f;
        public float BarrierShardGravity = 9f;
        public float BarrierShardSpin = 540f;
        public float BarrierShardSeconds = 0.7f;
    }
}
