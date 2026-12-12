using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Perfect-dodge glance (HeroineMotion.JustGlance): on a perfect dodge (Combat/JustDodge) she snaps a look at the attacker")]
        public bool JustGlanceEnabled = true;
        [Tooltip("Length of the glance in real seconds (the world is slowed meanwhile, so it reads crisp).")]
        public float JustGlanceSeconds = 0.6f;
        [Tooltip("Most her head turns toward the attacker (deg), and the share of that turn her chest follows.")]
        public float JustGlanceMaxDeg = 60f;
        [Range(0f, 1f)] public float JustGlanceChestShare = 0.35f;
        [Tooltip("She leans her chest back from the bite at the peak (deg).")]
        public float JustGlanceLeanDeg = 7f;
    }
}
