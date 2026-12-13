using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Weapon reach (PlayerController.WeaponReach): her blade hits as far as its slash arc shows")]
        [Tooltip("Each weapon's sword-swing hit follows its slash look (LookProfile.WeaponSlashes): a longer arc reaches further, a wider sweep catches a little wider.")]
        public bool WeaponReachEnabled = true;
        [Tooltip("Share of the arc's reach multiplier (OuterMul) that the hit's reach follows (1 = exactly the arc).")]
        [Range(0f, 1f)] public float WeaponReachShare = 1f;
        [Tooltip("Share of the arc's sweep multiplier (SweepMul) that the hit's radius follows.")]
        [Range(0f, 1f)] public float WeaponRadiusShare = 0.6f;
        [Tooltip("Limits on both multipliers, so no weapon makes the swing silly short or long.")]
        public float WeaponReachMin = 0.8f;
        public float WeaponReachMax = 1.3f;
    }
}
