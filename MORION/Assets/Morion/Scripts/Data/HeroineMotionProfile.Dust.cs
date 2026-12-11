using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Dodge / landing kick by ground (PlayerController.Dust)")]
        [Tooltip("The dust a dodge or a landing kicks up takes the ground's colour (soil, stone, wood, like her steps) and hard ground raises less; in pond water it splashes instead.")]
        public bool KickBySurface = true;
        [Tooltip("In water: droplets per puff the kick would have raised, and the splash size for the smallest / largest kick (x a footstep).")]
        public int KickWaterDropletsPerPuff = 2;
        public float KickWaterScaleMin = 0.9f;
        public float KickWaterScaleMax = 1.6f;
        [Tooltip("Puff count that gets the largest splash.")]
        public int KickWaterFullPuffs = 8;
    }
}
