using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Giggle (HeroineMotion.Giggle): a creature in front of her chasing its tail or nuzzling a friend makes her giggle")]
        public bool GiggleEnabled = true;
        [Tooltip("How near it must be (m) and how far to the side of her facing (deg at most).")]
        public float GiggleRange = 9f;
        public float GiggleMaxAngle = 80f;
        [Tooltip("Not while on guard above this share, and not again within this long (s).")]
        [Range(0f, 1f)] public float GiggleMaxGuard = 0.3f;
        public float GiggleCooldown = 12f;
        [Tooltip("A beat before she reacts (s), and how long the giggle lasts (s).")]
        public float GiggleDelay = 0.35f;
        public float GiggleSeconds = 1.3f;
        [Tooltip("The giggle: shoulders bouncing up (deg) at this rate (per s), the chest tipping back a touch (deg) and the head tilted aside (deg).")]
        public float GiggleShoulderDeg = 6f;
        public float GiggleHz = 5.5f;
        public float GiggleChestDeg = 3f;
        public float GiggleHeadTiltDeg = 8f;
    }
}
