using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Butterfly perch (HeroineMotion.ButterflyPerch): standing still a long while, a butterfly may land on her; she looks at it")]
        public bool PerchEnabled = true;
        [Tooltip("Standing still this long (s) before one may come; then a try every so often (s) with this chance, and not again within the cooldown (s) after one has sat on her.")]
        public float PerchIdleDelay = 6f;
        public float PerchTryEvery = 4f;
        [Range(0f, 1f)] public float PerchChance = 0.4f;
        public float PerchCooldown = 45f;
        [Tooltip("Not while on guard above this share.")]
        [Range(0f, 1f)] public float PerchMaxGuard = 0.15f;
        [Tooltip("How long (s, from-to) it sits once it has landed, unless she moves first.")]
        public Vector2 PerchSeconds = new Vector2(5f, 10f);
        [Tooltip("Share of landings on top of her head (the rest on a shoulder).")]
        [Range(0f, 1f)] public float PerchHeadShare = 0.4f;
        [Tooltip("The spot: on the shoulder, out to the side from the collarbone (m) and up (m); on the head, up from the head bone (m).")]
        public float PerchShoulderOut = 0.11f;
        public float PerchShoulderUp = 0.05f;
        public float PerchHeadUp = 0.24f;
        [Tooltip("Looking at it while it sits: on a shoulder, head turned (deg) and tipped down (deg) toward it; on her head, eyes-up tilt back (deg); both with a small fond tilt (deg). Eased in and out over this long (s).")]
        public float PerchLookYaw = 38f;
        public float PerchLookDown = 14f;
        public float PerchLookUp = 10f;
        public float PerchFondTilt = 7f;
        public float PerchEase = 0.6f;
    }
}
