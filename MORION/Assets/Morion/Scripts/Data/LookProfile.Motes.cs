using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Fireflies (night)")]
        [Tooltip("Blinking fireflies hovering over the grass around the heroine after dusk (on top of the older pollen/firefly motes).")]
        public bool FirefliesEnabled = true;
        [Tooltip("How many are alive around her at full night.")]
        public int FireflyCount = 46;
        [Tooltip("They live within this radius (m) and this height band (m above her feet).")]
        public float FireflyRadius = 13f;
        public Vector2 FireflyHeight = new Vector2(0.25f, 2.2f);
        public Vector2 FireflySize = new Vector2(0.07f, 0.13f);
        [ColorUsage(false)] public Color FireflyColor = new Color(0.86f, 1f, 0.42f);
        [Tooltip("Wander speed (m/s noise strength) and blinks per life.")]
        public float FireflyWander = 0.45f;
        [Tooltip("Fireflies that drift (or are left behind) this far past FireflyRadius, or this far outside FireflyHeight, are retired so new ones spawn around the heroine.")]
        public float FireflyRecycleSlack = 2f;
        [Range(1, 4)] public int FireflyBlinks = 3;

        [Header("Sun dust (day)")]
        [Tooltip("Tiny twinkling motes catching the sun, mostly near the heroine.")]
        public bool SunDustEnabled = true;
        public int SunDustCount = 34;
        public float SunDustRadius = 9f;
        public Vector2 SunDustSize = new Vector2(0.025f, 0.05f);
        [ColorUsage(false)] public Color SunDustColor = new Color(1f, 0.95f, 0.8f);
        [Range(0f, 1f)] public float SunDustStrength = 0.55f;

        [Header("Falling leaves")]
        [Tooltip("Leaves let go of the nearby trees now and then and tumble down in the breeze.")]
        public bool LeavesEnabled = true;
        [Tooltip("Leaves per second from each tree within LeafTreeRadius (fewer at night).")]
        public float LeavesPerTree = 0.22f;
        public float LeafTreeRadius = 18f;
        public int LeafMax = 60;
        public Vector2 LeafSize = new Vector2(0.12f, 0.2f);
        [Tooltip("Leaf colours (a random mix between the two).")]
        [ColorUsage(false)] public Color LeafColorA = new Color(0.55f, 0.78f, 0.3f);
        [ColorUsage(false)] public Color LeafColorB = new Color(0.85f, 0.86f, 0.38f);
        [Tooltip("Fall speed (m/s), sideways sway and drift with the wind (m/s).")]
        public float LeafFallSpeed = 0.55f;
        public float LeafSway = 0.6f;
        public float LeafWind = 0.35f;
    }
}
