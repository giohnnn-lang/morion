using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ponds follow the sky: wind roughens them, cloud shade drifts over them (Art/Shaders/MorionWater)")]
        [Tooltip("How much of the shared wind's gusts the ripple strength takes (0 = fixed WaterRippleStrength).")]
        [Range(0f, 1f)] public float WaterWindRipple = 0.7f;
        [Tooltip("How much of the drifting cloud shade falls on the water (0 = none). The sun glint dims with it.")]
        [Range(0f, 1f)] public float WaterCloudShare = 0.8f;
    }
}
