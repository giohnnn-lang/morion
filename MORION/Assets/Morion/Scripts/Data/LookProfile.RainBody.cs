using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Rain on bodies (Systems/RainSplash.Bodies): drops burst on the heads and backs of her and the creatures near her")]
        public bool RainBodyEnabled = true;
        [Tooltip("Splashes per square metre of top per second in full rain; how far from her creatures get them (m); most on one body in one frame.")]
        public float RainBodyRate = 30f;
        public float RainBodyRange = 12f;
        public int RainBodyMaxAtOnce = 3;
        [Tooltip("Middle share of each body's top that the drops hit (across).")]
        [Range(0f, 1f)] public float RainBodyTopShare = 0.6f;
        [Tooltip("Droplets per splash, how hard they spring up (m/s) and how far out (share of the upward speed).")]
        public Vector2Int RainBodyDroplets = new Vector2Int(2, 3);
        public float RainBodyBounce = 0.75f;
        public float RainBodySpread = 0.5f;
        [Tooltip("Droplet size as a share of the ground splash's droplets.")]
        public float RainBodySizeShare = 0.8f;
    }
}
