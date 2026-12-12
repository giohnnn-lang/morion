using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Hit-stop shudder (the struck body shakes along the blow while the world is frozen)")]
        public bool ShudderEnabled = true;
        [Tooltip("Side-to-side travel of the shake in meters, along the direction of the blow.")]
        public float ShudderAmp = 0.05f;
        [Tooltip("Shake size multiplier for a critical hit.")]
        public float ShudderCritMul = 1.4f;
        [Tooltip("Shake speed in cycles per real second.")]
        public float ShudderHz = 28f;
        [Tooltip("The shake lasts as long as the hit stop, kept between these real seconds.")]
        public float ShudderMinSeconds = 0.06f;
        public float ShudderMaxSeconds = 0.25f;
    }
}
