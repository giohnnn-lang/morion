using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge impact (PlayerController.ChargeImpact): the charged slash sends a crescent forward and cracks the ground")]
        public bool ChargeWaveEnabled = true;
        [Tooltip("Crack reach, as a share of ChargeRadius (0 = no cracks).")]
        public float ChargeCrackShare = 0.7f;
        [Tooltip("Colour of the cracks' glowing seam (HDR, so the bloom catches it).")]
        [ColorUsage(true, true)] public Color ChargeCrackSeam = new Color(2.2f, 1.6f, 0.7f, 1f);
    }
}
