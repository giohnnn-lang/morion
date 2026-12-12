using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        // A layer on top of the day/night palette and grade: a soft pastel day whose horizon melts into a pale haze,
        // and a deeper, cooler night. Only the world's light, fog, sky and the screen grade change; models are
        // untouched. Turn MorionToneEnabled off to get the earlier look back exactly.
        [Header("Morion tone: pastel day, horizon haze, deeper cool night (Systems/MorionTone)")]
        public bool MorionToneEnabled = true;
        [Tooltip("Day haze: the fog colour by day turns this far (0..1) toward this pale pastel; the sky's horizon turns this far toward the fog so it melts into it; the zenith softens this far toward this lighter blue.")]
        public Color ToneDayFog = new Color(0.86f, 0.92f, 0.97f);
        [Range(0f, 1f)] public float ToneDayFogMix = 0.45f;
        [Range(0f, 1f)] public float ToneHorizonToFog = 0.5f;
        public Color ToneDayZenith = new Color(0.40f, 0.64f, 0.93f);
        [Range(0f, 1f)] public float ToneDayZenithMix = 0.35f;
        [Tooltip("Day haze distances: extra multipliers on the fog start / end at noon (on top of NoonFogStartMul/EndMul).")]
        public float ToneDayFogStartMul = 0.8f;
        public float ToneDayFogEndMul = 0.85f;
        [Tooltip("Pastel day grade, at noon: saturation, exposure and contrast offsets, and a little more shadow lift.")]
        public float ToneDaySaturation = -4f;
        public float ToneDayExposure = 0.05f;
        public float ToneDayContrast = -8f;
        public float ToneDayShadowLift = 0.03f;
        [Tooltip("Night: the fog and the sky's horizon turn this far toward a deep cool teal-blue; the zenith this far toward a deeper blue; ambient light is scaled by this; moonlight turns this far toward this cooler colour.")]
        public Color ToneNightFog = new Color(0.035f, 0.075f, 0.12f);
        [Range(0f, 1f)] public float ToneNightFogMix = 0.6f;
        public Color ToneNightZenith = new Color(0.008f, 0.025f, 0.065f);
        [Range(0f, 1f)] public float ToneNightZenithMix = 0.5f;
        public float ToneNightAmbientMul = 0.85f;
        public Color ToneNightMoon = new Color(0.40f, 0.56f, 0.92f);
        [Range(0f, 1f)] public float ToneNightMoonMix = 0.5f;
        [Tooltip("Night grade, at midnight: temperature, saturation, exposure and vignette offsets (on top of Night*).")]
        public float ToneNightTemperature = -6f;
        public float ToneNightSaturation = -4f;
        public float ToneNightExposure = -0.15f;
        public float ToneNightVignette = 0.07f;
    }
}
