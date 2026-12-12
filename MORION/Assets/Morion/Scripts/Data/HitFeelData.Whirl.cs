using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Whirlwind (WindVortex): ribbons of wind spiral up around her and sweep out to the skill's edge while they spin and fade")]
        public bool WhirlEnabled = true;
        [Tooltip("Ribbons, segments per ribbon, turns each one winds round her, height (m) and band width (m).")]
        public int WhirlRibbons = 3;
        public int WhirlSegments = 28;
        public float WhirlTurns = 1.15f;
        public float WhirlHeight = 1.7f;
        public float WhirlWidth = 0.32f;
        [Tooltip("Spin (deg/s), how long it lasts (game s), the radius share it starts at, and how much the top flares wider than the base.")]
        public float WhirlSpin = 760f;
        public float WhirlSeconds = 0.5f;
        public float WhirlStartShare = 0.3f;
        public float WhirlFlare = 0.45f;
        [Tooltip("Brightness, and dust puffs thrown at her feet.")]
        public float WhirlBrightness = 1.4f;
        public int WhirlDust = 10;
    }
}
