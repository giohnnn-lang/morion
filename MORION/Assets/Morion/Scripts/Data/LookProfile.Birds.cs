using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Birds overhead: now and then by day a small flock flies across the sky, their shadows sweeping the ground")]
        public bool BirdsEnabled = true;
        [Tooltip("Seconds between flocks (random in this range); the first waits the lower bound after the scene starts.")]
        public Vector2 BirdsEvery = new Vector2(28f, 65f);
        [Tooltip("Birds per flock (random, inclusive).")]
        public Vector2Int BirdsCount = new Vector2Int(4, 7);
        [Tooltip("Height above her (m), flight speed (m/s), and how far away they start and finish (m).")]
        public Vector2 BirdsHeight = new Vector2(9f, 13f);
        public float BirdsSpeed = 8f;
        public float BirdsDistance = 38f;
        [Tooltip("How far to the side of her the flight line can pass (m).")]
        public float BirdsSideOffset = 10f;
        [Tooltip("Loose V: spacing back and to the side per rank (m), plus a little jitter.")]
        public Vector2 BirdsSpacing = new Vector2(1.5f, 1.3f);
        public float BirdsJitter = 0.5f;
        [Tooltip("Wing beats per second, beat angle (deg), and the glide in between: flap seconds / glide seconds ranges.")]
        public float BirdsFlapHz = 5.5f;
        public float BirdsFlapAngle = 48f;
        public Vector2 BirdsFlapSeconds = new Vector2(1.1f, 2.2f);
        public Vector2 BirdsGlideSeconds = new Vector2(0.7f, 1.5f);
        [Tooltip("Wings held this far up while gliding (deg).")]
        public float BirdsGlideAngle = 9f;
        [Tooltip("Gentle weave of each bird: side sway (m), rise and fall (m).")]
        public float BirdsWeave = 0.5f;
        public float BirdsBob = 0.25f;
        public float BirdsSize = 1f;
        public Color BirdsColor = new Color(0.36f, 0.31f, 0.3f, 1f);
        public bool BirdsCastShadows = true;
        [Tooltip("Daylight needed for a flock (0 night .. 1 noon), and areas where no flock flies.")]
        [Range(0f, 1f)] public float BirdsMinDaylight = 0.35f;
        public string[] BirdsSkipRegions = { "이끼 동굴" };
    }
}
