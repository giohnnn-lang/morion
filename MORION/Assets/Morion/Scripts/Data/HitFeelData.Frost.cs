using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Frost nova (FrostBurst): ice crystals burst out of the ground in a wave from her feet to the edge, hold a moment, then shatter into shards")]
        public bool FrostEnabled = true;
        [Tooltip("How many crystals, how tall (m, x the skill radius / 4) and how thick at the base (m); random spread of the height.")]
        public int FrostCount = 16;
        public float FrostHeight = 1.1f;
        public float FrostWidth = 0.17f;
        public float FrostHeightJitter = 0.35f;
        [Tooltip("Crystals fill this share of the radius, from inner to outer; the outward lean (deg).")]
        public float FrostInner = 0.3f;
        public float FrostOuter = 0.95f;
        public float FrostLeanDeg = 24f;
        [Tooltip("Timing (game s): the wave takes this long to reach the edge; each crystal shoots up over Rise with an overshoot, holds, then shatters.")]
        public float FrostWave = 0.18f;
        public float FrostRise = 0.12f;
        public float FrostOvershoot = 1.25f;
        public float FrostHold = 0.4f;
        public float FrostShatter = 0.28f;
        [Tooltip("Shards thrown per crystal as it shatters; brightness, and the extra flash as it shoots up.")]
        public int FrostShards = 3;
        public float FrostBrightness = 1.5f;
        public float FrostRiseFlash = 0.9f;
    }
}
