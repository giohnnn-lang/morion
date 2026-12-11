using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Wet grass in rain (MorionGrass shader, follows the same wetness as the ground)")]
        [Tooltip("In rain the blades darken with the ground under them, droop a little, sway less and catch a soft wet glint.")]
        public bool GrassWetEnabled = true;
        [Tooltip("Darkening, as a share of the ground's WetGrassDarken (1 = blades darken exactly like the grass ground).")]
        [Range(0f, 2f)] public float GrassWetDarkenScale = 1f;
        [Tooltip("How far (m) the tips sink at full rain, and how much less they sway (0..1).")]
        public float GrassWetDroop = 0.06f;
        [Range(0f, 1f)] public float GrassWetSwayDamp = 0.3f;
        [Tooltip("Wet glint toward the sun: strength and tightness.")]
        [Range(0f, 1f)] public float GrassWetSheen = 0.3f;
        public float GrassWetSheenPower = 18f;
    }
}
