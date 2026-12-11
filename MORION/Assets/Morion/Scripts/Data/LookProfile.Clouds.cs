using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Cloud shade drifting over the land (Systems/CloudShadows; ground and grass)")]
        [Tooltip("Soft patches of cloud shade drift across the ground with the wind; the grass on it takes the same shade, so the two match.")]
        public bool CloudShadeEnabled = true;
        [Tooltip("Size of the cloud pattern (m) and drift speed (m/s, world x/z).")]
        public float CloudScale = 38f;
        public Vector2 CloudWind = new Vector2(1.1f, 0.5f);
        [Tooltip("Tints: under a cloud, and in open sun (multiplied onto the ground/grass colour).")]
        public Color CloudShadeColor = new Color(0.78f, 0.82f, 0.9f);
        public Color CloudSunColor = new Color(1.05f, 1.03f, 0.98f);
        [Tooltip("Noise range over which shade turns to sun (lower = more cloud).")]
        public Vector2 CloudEdge = new Vector2(0.38f, 0.58f);
        [Tooltip("How many soft cloud blobs across one cloud size (the pattern is worked out in the shaders).")]
        public float CloudNoiseCells = 3f;
        [Tooltip("In rain the sky closes in: the edge moves up by this much at full rain (more of the land under cloud).")]
        [Range(0f, 0.5f)] public float CloudRainCover = 0.18f;
        [Tooltip("How much of the cloud shade the grass blades take (1 = the same as the ground under them).")]
        [Range(0f, 1f)] public float CloudGrassShare = 1f;
    }
}
