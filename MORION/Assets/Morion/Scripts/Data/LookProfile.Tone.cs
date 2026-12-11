using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Daytime high-key tone (soft pastel day, lifted lavender shadows, horizon haze)")]
        [Tooltip("Applies around noon (fades out toward dusk and night).")]
        public bool DayToneEnabled = true;
        [Tooltip("Noon offsets on the authored profile: a little less saturated, a little brighter, a touch cooler.")]
        public float NoonSaturation = -10f;
        public float NoonExposure = 0.12f;
        public float NoonTemperature = -4f;
        [Tooltip("Lifts the darkest tones at noon (ShadowsMidtonesHighlights shadows offset).")]
        public float NoonShadowLift = 0.06f;
        [Tooltip("Shadow colour at noon, multiplied onto the authored shadows tint (soft lavender, not black).")]
        public Color NoonShadowTint = new Color(0.96f, 0.94f, 1.06f, 1f);
        [Tooltip("Lowers the authored vignette at noon so the day stays open.")]
        public float NoonVignette = -0.06f;

        [Header("Horizon haze (linear fog distances; the colour still comes from DayNightCycle)")]
        public bool HazeEnabled = true;
        [Tooltip("Multipliers on the scene's fog start / end at noon (< 1 = haze closer in).")]
        public float NoonFogStartMul = 0.7f;
        public float NoonFogEndMul = 0.8f;
        [Tooltip("... and at night (night closes in a bit more).")]
        public float NightFogStartMul = 0.6f;
        public float NightFogEndMul = 0.75f;
    }
}
