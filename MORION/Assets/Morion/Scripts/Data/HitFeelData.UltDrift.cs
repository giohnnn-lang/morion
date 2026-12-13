using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ultimate petal drift (Combat/PetalDrift): glowing petals keep drifting down over the bloom's ground after it")]
        public bool UltDriftEnabled = true;
        [Tooltip("Petals in all, let out evenly over this long (s), over this share of the bloom's radius.")]
        public int UltDriftCount = 70;
        public float UltDriftEmitSeconds = 1.4f;
        [Range(0f, 1f)] public float UltDriftRadiusShare = 0.85f;
        [Tooltip("Start height (m), fall speed (m/s), life (s), size (m), flutter (noise strength).")]
        public float UltDriftHeight = 2.6f;
        public float UltDriftFall = 0.5f;
        public float UltDriftLife = 2.6f;
        public float UltDriftSize = 0.11f;
        public float UltDriftFlutter = 0.35f;
    }
}
