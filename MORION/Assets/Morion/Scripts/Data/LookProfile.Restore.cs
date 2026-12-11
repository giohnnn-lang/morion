using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Restore: drinking a potion or being healed shows a sparkle fountain, a ring at her feet and a +number")]
        public bool RestoreFxEnabled = true;
        public Color RestoreHealColor = new Color(0.55f, 0.95f, 0.55f, 1f);
        public Color RestoreManaColor = new Color(0.55f, 0.78f, 1f, 1f);
        [Tooltip("Sparkle colour of each potion (red / blue).")]
        public Color RestoreRedSparkle = new Color(1f, 0.62f, 0.66f, 1f);
        public Color RestoreBlueSparkle = new Color(0.62f, 0.82f, 1f, 1f);
        public float RestoreNumberSize = 1.05f;
        [Tooltip("Where the +number starts above her (m); heals smaller than this are not shown.")]
        public float RestoreNumberHeight = 1.9f;
        public float RestoreMinShown = 0.5f;
        [Tooltip("Sparkles: how many, how fast up (m/s), how wide a circle they start on (m), how long they live (s).")]
        public int RestoreSparkles = 22;
        public float RestoreRise = 3.2f;
        public float RestoreRadius = 0.45f;
        public float RestoreSparkleLife = 0.75f;
        public float RestoreSparkleSize = 0.09f;
        [Tooltip("Ring at her feet: grows from start to end radius (m) over this many seconds while it fades; its band is RingWidth x radius either side (read at start-up).")]
        public float RestoreRingStart = 0.25f;
        public float RestoreRingEnd = 1.25f;
        public float RestoreRingSeconds = 0.55f;
        public float RestoreRingWidth = 0.12f;
        [Range(0f, 1f)] public float RestoreRingAlpha = 0.85f;
    }
}
