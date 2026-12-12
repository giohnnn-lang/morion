using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // MORION's own tone layer over the day/night palette (DayNightCycle) and the grade (LookDirector.Tone): by day
    // a soft pastel haze, the sky's horizon melting into it and a lighter zenith, a little less contrast; at night a
    // deeper, cooler teal-blue fog and sky, a little less ambient light, cooler moonlight and a darker, cooler grade.
    // Pure functions of the time of day and LookProfile (MorionTone*, Tone*); off = the earlier look exactly.
    public static class MorionTone
    {
        // Self-tests: compare with the layer off without touching the profile asset.
        internal static bool OffForTest;

        public static bool On(LookProfile L) => L != null && L.MorionToneEnabled && !OffForTest;

        // day = 0 (night) .. 1 (full day), as DayNightCycle's day factor.
        public static Color Fog(Color baseCol, float day, LookProfile L)
        {
            if (!On(L)) return baseCol;
            day = Mathf.Clamp01(day);
            Color c = Color.Lerp(baseCol, L.ToneDayFog, L.ToneDayFogMix * day);
            return Color.Lerp(c, L.ToneNightFog, L.ToneNightFogMix * (1f - day));
        }

        // The sky's horizon: by day toward the (toned) fog so the far ground and the sky meet in one haze; at night
        // toward the night fog.
        public static Color Horizon(Color baseCol, Color fog, float day, LookProfile L)
        {
            if (!On(L)) return baseCol;
            day = Mathf.Clamp01(day);
            Color c = Color.Lerp(baseCol, fog, L.ToneHorizonToFog * day);
            return Color.Lerp(c, L.ToneNightFog, L.ToneNightFogMix * (1f - day));
        }

        public static Color Zenith(Color baseCol, float day, LookProfile L)
        {
            if (!On(L)) return baseCol;
            day = Mathf.Clamp01(day);
            Color c = Color.Lerp(baseCol, L.ToneDayZenith, L.ToneDayZenithMix * day);
            return Color.Lerp(c, L.ToneNightZenith, L.ToneNightZenithMix * (1f - day));
        }

        public static float AmbientMul(float day, LookProfile L)
            => On(L) ? Mathf.Lerp(Mathf.Max(0f, L.ToneNightAmbientMul), 1f, Mathf.Clamp01(day)) : 1f;

        // Moonlight: only below the day factor where the sun turns to its night colour (0.25).
        public static Color Moon(Color sunCol, float day, LookProfile L)
        {
            if (!On(L)) return sunCol;
            float n = 1f - Mathf.Clamp01(day / 0.25f);
            return Color.Lerp(sunCol, L.ToneNightMoon, L.ToneNightMoonMix * n);
        }

        // Grade offsets for noon weight `noon` and night weight `night` (both 0..1).
        public static void Grade(float noon, float night, LookProfile L, out float temperature, out float saturation,
            out float exposure, out float vignette, out float contrast, out float shadowLift)
        {
            temperature = saturation = exposure = vignette = contrast = shadowLift = 0f;
            if (!On(L)) return;
            noon = Mathf.Clamp01(noon); night = Mathf.Clamp01(night);
            saturation = noon * L.ToneDaySaturation + night * L.ToneNightSaturation;
            exposure = noon * L.ToneDayExposure + night * L.ToneNightExposure;
            contrast = noon * L.ToneDayContrast;
            shadowLift = noon * L.ToneDayShadowLift;
            temperature = night * L.ToneNightTemperature;
            vignette = night * L.ToneNightVignette;
        }

        public static void FogMul(float noon, LookProfile L, out float startMul, out float endMul)
        {
            startMul = endMul = 1f;
            if (!On(L)) return;
            noon = Mathf.Clamp01(noon);
            startMul = Mathf.Lerp(1f, Mathf.Max(0.05f, L.ToneDayFogStartMul), noon);
            endMul = Mathf.Lerp(1f, Mathf.Max(0.05f, L.ToneDayFogEndMul), noon);
        }
    }
}
