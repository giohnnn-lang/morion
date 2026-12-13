using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Bloom lull (MonsterBounce.BloomLull): standing on her heal's blessed patch it droops and sways, drowsy")]
        public bool BloomLullEnabled = true;
        [Tooltip("Extra distance (m) past the patch's edge that still counts as on it (its body overlaps the rim).")]
        public float BloomLullMargin = 0.3f;
        [Tooltip("Seconds to ease fully into the lull, and back out of it.")]
        public float BloomLullEase = 0.5f;
        [Tooltip("How far its head droops forward (deg), and how far (deg) and how often (per second) it sways side to side.")]
        public float BloomLullDroopDeg = 10f;
        public float BloomLullSwayDeg = 6f;
        public float BloomLullSwayHz = 0.5f;
    }
}
