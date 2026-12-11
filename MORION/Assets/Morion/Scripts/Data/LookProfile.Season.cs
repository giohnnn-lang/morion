using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Season (autumn blend)")]
        [Tooltip("0 = green summer (the authored look), 1 = full autumn: golden-orange grade, amber grass and ground, orange and red falling leaves. Can be set per area or for captures.")]
        [Range(0f, 1f)] public float Autumn = 0f;
        [Tooltip("Grade offsets at full autumn (added on top of the time-of-day grade).")]
        public float AutumnTemperature = 12f;
        public float AutumnSaturation = 6f;
        public float AutumnExposure = 0.03f;
        [Tooltip("Multiplier on the painted ground's grass colour at full autumn.")]
        [ColorUsage(false)] public Color AutumnGroundTint = new Color(1.18f, 0.95f, 0.62f);
        [Tooltip("Grass blades at full autumn: tint on the ground colour, and the tip colour.")]
        [ColorUsage(false)] public Color AutumnGrassTint = new Color(1.15f, 0.92f, 0.6f);
        [ColorUsage(false)] public Color AutumnGrassTip = new Color(1f, 0.72f, 0.3f);
        [Tooltip("Falling leaf colours at full autumn.")]
        [ColorUsage(false)] public Color AutumnLeafA = new Color(0.95f, 0.55f, 0.18f);
        [ColorUsage(false)] public Color AutumnLeafB = new Color(0.86f, 0.3f, 0.16f);
        [Tooltip("Leaves fall this many times faster at full autumn.")]
        public float AutumnLeafMul = 2.5f;
    }
}
