using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Chimney smoke: soft puffs rising from the village houses' chimneys and drifting with the breeze (Systems/ChimneySmoke)")]
        public bool SmokeEnabled = true;
        [Tooltip("Objects whose name starts with this get smoke; the chimney top is this point in the house mesh's own space.")]
        public string SmokeHostPrefix = "HouseHD";
        public Vector3 SmokeChimneyLocal = new Vector3(0.085f, 0.14f, 0.99f);
        [Tooltip("Puffs per second, their life (s, min..max), rise speed (m/s, min..max) and size (m, min..max).")]
        public float SmokeRate = 2.2f;
        public Vector2 SmokeLife = new Vector2(5f, 7f);
        public Vector2 SmokeRise = new Vector2(0.35f, 0.55f);
        public Vector2 SmokeSize = new Vector2(0.35f, 0.6f);
        [Tooltip("How much a puff grows over its life, and its strongest opacity (reached early, then fading out).")]
        public float SmokeGrow = 2.6f;
        [Range(0f, 1f)] public float SmokeAlpha = 0.5f;
        public Color SmokeColor = new Color(0.93f, 0.92f, 0.90f);
        [Tooltip("Breeze the smoke drifts with (m/s, world x/z) and how much it wobbles.")]
        public Vector2 SmokeWind = new Vector2(0.28f, 0.12f);
        public float SmokeWobble = 0.18f;
        [Tooltip("In rain the chimneys smoke a little less (rate scale at full rain).")]
        [Range(0f, 1f)] public float SmokeRainScale = 0.6f;
        [Tooltip("Shader look: edge softness, lumpy edge, how much the sun's colour lights it.")]
        [Range(0.05f, 1f)] public float SmokeSoftness = 0.55f;
        [Range(0f, 0.5f)] public float SmokeLumps = 0.18f;
        [Range(0f, 1f)] public float SmokeSunLit = 0.6f;
    }
}
