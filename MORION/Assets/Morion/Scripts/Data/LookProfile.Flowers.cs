using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Wildflowers in the grass (GrassField)")]
        [Tooltip("Little clumps of pink, white and yellow flowers growing in meadow patches among the grass.")]
        public bool FlowersEnabled = true;
        [Tooltip("Clumps per square metre inside a meadow patch.")]
        public float FlowerDensity = 0.5f;
        [Tooltip("Size (m) of the meadow patches and how much of the ground they cover (higher threshold = fewer, smaller patches).")]
        public float FlowerPatchSize = 9f;
        [Range(0f, 1f)] public float FlowerPatchThreshold = 0.58f;
        [Tooltip("Flower clump height range (m).")]
        public float FlowerHeightMin = 0.26f;
        public float FlowerHeightMax = 0.48f;
        [Tooltip("Petal radius (m).")]
        public float FlowerPetalRadius = 0.055f;
        [Tooltip("Hard cap on clumps drawn per frame.")]
        public int FlowerMax = 1600;
        [ColorUsage(false)] public Color PetalA = new Color(1f, 0.62f, 0.78f);
        [ColorUsage(false)] public Color PetalB = new Color(1f, 0.97f, 0.92f);
        [ColorUsage(false)] public Color PetalC = new Color(1f, 0.86f, 0.35f);
        [Tooltip("How often each petal colour appears (A, B, C).")]
        public Vector3 PetalWeights = new Vector3(0.5f, 0.3f, 0.2f);
        [ColorUsage(false)] public Color FlowerCenter = new Color(1f, 0.82f, 0.3f);
    }
}
