using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Hit chain (HitFeedback.Chain): hits she lands in quick succession land a little harder each time")]
        public bool ChainEnabled = true;
        [Tooltip("A hit within this many seconds of her last one carries the chain on (game time).")]
        public float ChainWindow = 1.6f;
        [Tooltip("From the second hit of a chain, each hit adds this share to the hit stop, up to the max share.")]
        public float ChainStopPerHit = 0.05f;
        public float ChainStopMax = 0.35f;
        [Tooltip("Same for the camera shake.")]
        public float ChainShakePerHit = 0.04f;
        public float ChainShakeMax = 0.3f;
        [Tooltip("Same for the number of sparks.")]
        public float ChainSparkPerHit = 0.08f;
        public float ChainSparkMax = 0.6f;
    }
}
