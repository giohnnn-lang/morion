using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Butterflies over the meadows by day (Butterflies)")]
        public bool ButterfliesEnabled = true;
        [Tooltip("How many flutter around the heroine at full day (none at night).")]
        [Range(0, 24)] public int ButterflyCount = 8;
        [Tooltip("They pick spots within this radius (m) of the heroine, preferring flower meadows.")]
        public float ButterflyRadius = 14f;
        [Tooltip("Height above the ground (m), min and max.")]
        public Vector2 ButterflyHeight = new Vector2(0.35f, 1.5f);
        [Tooltip("Cruise speed (m/s) and how hard they turn toward the next spot.")]
        public float ButterflySpeed = 1.3f;
        public float ButterflyTurn = 2.2f;
        [Tooltip("Wing beats per second and how far the wings fold (degrees).")]
        public float ButterflyFlapHz = 7f;
        public float ButterflyFlapDeg = 65f;
        [Tooltip("Wing span (m).")]
        public float ButterflySize = 0.2f;
        [Tooltip("When the heroine comes this close (m) they scatter away and up.")]
        public float ButterflyFleeRadius = 1.8f;
        [Tooltip("Wing colours (one per butterfly, cycling).")]
        public Color[] ButterflyColors =
        {
            new Color(1f, 0.85f, 0.35f), new Color(0.98f, 0.98f, 0.95f),
            new Color(0.55f, 0.78f, 1f), new Color(1f, 0.62f, 0.78f),
        };
    }
}
