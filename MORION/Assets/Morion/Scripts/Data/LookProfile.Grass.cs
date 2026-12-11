using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dense swaying grass (GrassField, GPU-instanced)")]
        [Tooltip("Thick tufts of grass grown on the painted ground around the heroine. Blades take their colour from the ground texture under them, sway in the wind with slow gusts and lean away from her as she walks through.")]
        public bool GrassEnabled = true;
        [Tooltip("Grass is drawn within this distance (m) of the heroine and shrinks away over the last GrassFadeWidth metres, so the edge never pops.")]
        public float GrassRadius = 22f;
        public float GrassFadeWidth = 5f;
        [Tooltip("Tufts per square metre. Each tuft is GrassBladesPerTuft blades.")]
        public float GrassDensity = 2.6f;
        [Range(1, 9)] public int GrassBladesPerTuft = 5;
        [Tooltip("Hard cap on tufts drawn per frame (performance budget: 5 triangles per blade, so 25 per tuft at 5 blades).")]
        public int GrassMaxTufts = 7000;
        [Tooltip("Grid cell size (m). Grass is grown one cell at a time and each cell is one instanced draw.")]
        public float GrassCellSize = 10f;
        [Tooltip("Cells grown per frame while the heroine moves into new ground.")]
        public int GrassCellsPerFrame = 3;
        [Tooltip("Most time (ms) spent growing grass in one frame; a cell is finished over several frames if needed, so walking into new ground never hitches.")]
        public float GrassGrowBudgetMs = 1.5f;
        [Tooltip("Blade height range (m).")]
        public float GrassHeightMin = 0.3f;
        public float GrassHeightMax = 0.62f;
        [Tooltip("Blade width at the root (m) and how far blades of one tuft spread from its centre (m).")]
        public float GrassBladeWidth = 0.045f;
        public float GrassTuftSpread = 0.16f;
        [Tooltip("How much a blade curves over toward its tip (m per metre of height).")]
        public float GrassBladeCurve = 0.18f;
        [Tooltip("Keep this far (m) back from the dirt paths painted on the ground (on top of the ground's own ragged edge).")]
        public float GrassPathMargin = 0.35f;
        [Tooltip("Only grow on ground flatter than this (normal.y).")]
        [Range(0f, 1f)] public float GrassMinUp = 0.7f;

        [Header("Grass colour and light")]
        [Tooltip("Tint multiplied onto the ground texture colour the blades take.")]
        public Color GrassGroundTint = Color.white;
        [Tooltip("Sunlit tip colour, blended in toward the tip.")]
        public Color GrassTipColor = new Color(0.78f, 0.92f, 0.45f, 1f);
        [Range(0f, 1f)] public float GrassTipBlend = 0.35f;
        [Tooltip("Root darkening and tip brightening on the ground colour.")]
        [Range(0f, 1f)] public float GrassBaseShade = 0.62f;
        [Range(0.5f, 2f)] public float GrassTipShade = 1.25f;
        [Range(0f, 0.5f)] public float GrassHueJitter = 0.1f;
        [Tooltip("Soft toon light wrap: 0 = hard light, 1 = flat.")]
        [Range(0f, 1f)] public float GrassWrap = 0.6f;
        [Range(0f, 1f)] public float GrassShadowStrength = 0.75f;
        [Range(0f, 2f)] public float GrassAmbient = 1f;

        [Header("Grass motion")]
        [Tooltip("Wind sway at the tip (m), its speed, and extra sway when a slow gust rolls over.")]
        public float GrassSwayAmp = 0.1f;
        public float GrassSwaySpeed = 1.6f;
        public float GrassGustAmp = 0.08f;
        [Tooltip("Blades within this distance (m) of the heroine lean away by up to GrassPushStrength (m at the tip).")]
        public float GrassPushRadius = 0.9f;
        public float GrassPushStrength = 0.35f;
    }
}
