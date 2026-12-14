using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Butterfly perch (Butterflies.Perch): when the heroine stands still a long while, a butterfly may land on her")]
        public bool ButterflyPerchEnabled = true;
        [Tooltip("How near (m) a butterfly must be to come and land on her.")]
        public float ButterflyPerchReach = 7f;
        [Tooltip("How fast (m/s) it glides in to land on her.")]
        public float ButterflyPerchGlide = 1.2f;
        [Tooltip("When it leaves: how far (m) away and how high (m) above it flies off to.")]
        public float ButterflyPerchLeave = 3f;
        public float ButterflyPerchLift = 1f;
        [Tooltip("The little hop it leaves with: up (m/s), away (m/s).")]
        public Vector2 ButterflyPerchHop = new Vector2(0.6f, 0.4f);
    }
}
