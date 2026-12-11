using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Weary at low HP")]
        [Tooltip("Below this share of HP she carries herself tired: breath stays laboured and the upper body sags a little. Deeper as HP drops.")]
        public bool WearyEnabled = true;
        [Range(0.05f, 0.6f)] public float WearyHpFraction = 0.3f;
        [Tooltip("Wind (breathing effort, 0..1) never drops below this at the bottom of low HP.")]
        [Range(0f, 1f)] public float WearyWindFloor = 0.75f;
        [Tooltip("Upper-body sag forward (deg, lower spine) and extra head droop (deg) at the bottom of low HP.")]
        public float WearySlumpDeg = 5f;
        public float WearyHeadDeg = 3f;
        [Tooltip("How fast she settles into or out of it (per second).")]
        public float WearyFadeRate = 1.5f;
    }
}
