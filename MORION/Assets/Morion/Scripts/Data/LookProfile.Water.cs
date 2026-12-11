using System.Collections.Generic;
using UnityEngine;

namespace Morion.Data
{
    [System.Serializable]
    public class PondSpec
    {
        [Tooltip("World XZ of the pond centre (the water sits at the ground height found there).")]
        public Vector2 Center;
        public float Radius = 4f;
        [Tooltip("How uneven the shoreline is (0 = round, 0.3 = lobed).")]
        [Range(0f, 0.5f)] public float Wobble = 0.18f;
        public int Seed = 1;
    }

    public partial class LookProfile
    {
        [Header("Pond water (WaterPonds). Ponds are listed here, so no scene edit; empty = no water")]
        public bool WaterEnabled = true;
        // One small pond in the open ground west of the village path: north of the west fence row, east of the
        // house at (-14, 4), clear of the rocks at (-5, 7) and (-12, 9) (scene layout read, scene not edited).
        public List<PondSpec> Ponds = new List<PondSpec>
        {
            new PondSpec { Center = new Vector2(-8.4f, 4.6f), Radius = 2.3f, Wobble = 0.2f, Seed = 3 },
        };
        [Tooltip("Shore, mid and deep colours of the painted gradient; sky tint for the fresnel.")]
        public Color WaterShallow = new Color(0.62f, 0.90f, 0.84f);
        public Color WaterMid = new Color(0.20f, 0.64f, 0.68f);
        public Color WaterDeep = new Color(0.08f, 0.30f, 0.50f);
        public Color WaterSky = new Color(0.80f, 0.92f, 1.00f);
        [Range(0f, 1f)] public float WaterMidAt = 0.55f;
        [Range(0.01f, 0.6f)] public float WaterShoreFade = 0.16f;
        [Range(0f, 1f)] public float WaterOpacity = 0.92f;
        [Tooltip("Ripple size (1/m), scroll speed and normal strength.")]
        public float WaterRippleScale = 0.9f;
        public float WaterRippleSpeed = 0.35f;
        [Range(0f, 1f)] public float WaterRippleStrength = 0.35f;
        [Range(0f, 1f)] public float WaterFresnel = 0.45f;
        [Tooltip("Sun glint brightness (HDR, catches the bloom) and how many ripples twinkle.")]
        public float WaterGlint = 2.2f;
        [Range(0f, 1f)] public float WaterSparkle = 0.35f;
        [Range(0f, 0.3f)] public float WaterFoamWidth = 0.07f;
        [Tooltip("Height of the water above the ground at the pond centre (m).")]
        public float WaterLift = 0.04f;
        [Tooltip("No grass or flowers this far (m) inside the shoreline's outer edge... and beyond it.")]
        public float WaterGrassMargin = 0.3f;
    }
}
