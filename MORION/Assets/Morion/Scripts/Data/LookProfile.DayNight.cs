using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        // Defaults are the values DayNightCycle used to have written in code (no visible change until tuned).
        [Header("Day/night palette: sun, fog, ambient, sky, torches (Systems/DayNightCycle)")]
        public Color SunNoonColor = new Color(1f, 0.95f, 0.82f);
        public Color SunDuskColor = new Color(1f, 0.58f, 0.30f);
        public Color SunNightColor = new Color(0.45f, 0.55f, 0.85f);
        [Tooltip("How far the sun colour turns to the dusk colour at the horizon (0..1).")]
        [Range(0f, 1f)] public float SunDuskShare = 0.75f;
        [Tooltip("Sun intensity at night, and what full day adds.")]
        public float SunIntensityNight = 0.10f;
        public float SunIntensityDayAdd = 1.08f;
        [Tooltip("Highest sun elevation (deg) and the sun's compass direction (deg).")]
        public float SunElevationMax = 62f;
        public float SunYaw = -30f;
        public Color FogNightColor = new Color(0.06f, 0.09f, 0.16f);
        public Color FogDayColor = new Color(0.74f, 0.85f, 0.93f);
        [Tooltip("Ambient intensity at night, and what full day adds.")]
        public float AmbientNight = 0.35f;
        public float AmbientDayAdd = 0.65f;
        [Tooltip("Torch light multiplier by day, and what full night adds.")]
        public float TorchBoostDay = 0.55f;
        public float TorchBoostNightAdd = 1.15f;
        [Tooltip("Torch flicker amounts (two waves).")]
        public float TorchFlickerA = 0.16f;
        public float TorchFlickerB = 0.11f;

        [Header("Gradient sky colours (Morion/GradientSky skybox)")]
        public Color SkyZenithNight = new Color(0.015f, 0.03f, 0.09f);
        public Color SkyZenithDay = new Color(0.22f, 0.48f, 0.88f);
        public Color SkyZenithDusk = new Color(0.35f, 0.30f, 0.55f);
        [Range(0f, 1f)] public float SkyZenithDuskShare = 0.35f;
        public Color SkyHorizonNight = new Color(0.05f, 0.08f, 0.16f);
        public Color SkyHorizonDay = new Color(0.74f, 0.85f, 0.95f);
        public Color SkyHorizonDusk = new Color(1f, 0.55f, 0.25f);
        [Range(0f, 1f)] public float SkyHorizonDuskShare = 0.75f;
        public Color SkyGroundNight = new Color(0.05f, 0.07f, 0.10f);
        public Color SkyGroundDay = new Color(0.45f, 0.55f, 0.40f);
        [Tooltip("Sun disc brightness at night, and what full day adds.")]
        public float SkySunDiscNight = 0.25f;
        public float SkySunDiscDayAdd = 0.95f;
        [Tooltip("Stars fade in once the day factor drops below this.")]
        [Range(0.01f, 1f)] public float SkyStarsBelowDay = 0.35f;
    }
}
