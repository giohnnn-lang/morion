using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Butterflies settle on flowers (Butterflies.Rest)")]
        [Tooltip("Now and then a butterfly that reaches a spot in a flower meadow glides onto a flower head and sits for a while.")]
        public bool ButterflyRestEnabled = true;
        [Tooltip("Chance (0..1) that a butterfly reaching a spot in a meadow settles there instead of flying on.")]
        [Range(0f, 1f)] public float ButterflyRestChance = 0.45f;
        [Tooltip("How long it sits (s), min and max.")]
        public Vector2 ButterflyRestSeconds = new Vector2(2f, 6f);
        [Tooltip("It looks for a flower head within this distance (m); with none in reach it sits on the grass tops.")]
        public float ButterflyRestReach = 0.9f;
        [Tooltip("Height (m) above a flower head where its body sits.")]
        public float ButterflyRestPerch = 0.015f;
        [Tooltip("Height (m) above the ground when it sits on the grass tops (keep it at least 0.6 x the low end of ButterflyHeight so take-off doesn't jump).")]
        public float ButterflyRestHeight = 0.22f;
        [Tooltip("How fast (m/s) it glides down onto its spot, still beating its wings.")]
        public float ButterflyRestGlide = 0.8f;
        [Tooltip("While sitting: slow wing opening and closing per second.")]
        public float ButterflyRestFlapHz = 0.5f;
        [Tooltip("While sitting: wing angle (degrees) when held up together, and how far below that they open.")]
        public float ButterflyRestFoldDeg = 82f;
        public float ButterflyRestOpenDeg = 45f;
        [Tooltip("Seconds to fold the wings up on arrival (and back to flying on take-off).")]
        public float ButterflyRestBlendTime = 0.35f;
        [Tooltip("Take-off: upward and forward speed (m/s) of the little hop off the flower.")]
        public Vector2 ButterflyRestHop = new Vector2(0.45f, 0.25f);
    }
}
