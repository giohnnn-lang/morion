using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Rain greys the day a little: exposure, saturation, warmth and bloom move toward LookProfile.Rain* as the
    // weather's Wet rises (it builds up and dies away with the rain, see WeatherSystem).
    public partial class LookDirector
    {
        float? _previewWet;

        // Captures / self-tests: hold the wetness (0..1); null = follow the weather.
        public void PreviewWet(float? w) { _previewWet = w; _snap = true; }

        public float WetWeight => Mathf.Clamp01(_previewWet ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f));

        // Pure: what full-to-none rain adds at wetness w.
        public static void WeatherGrade(LookProfile D, float w, out float temperature, out float saturation, out float exposure, out float bloom)
        {
            w = Mathf.Clamp01(w);
            temperature = w * D.RainTemperature;
            saturation = w * D.RainSaturation;
            exposure = w * D.RainExposure;
            bloom = w * D.RainBloom;
        }

        partial void ComposeWeather(ref float temperature, ref float saturation, ref float exposure, ref float bloom)
        {
            WeatherGrade(Data, WetWeight, out float t, out float s, out float e, out float b);
            temperature += t; saturation += s; exposure += e; bloom += b;
        }
    }
}
