using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Rain greys the day a little: exposure, saturation, warmth and bloom move toward LookProfile.Rain* as the
    // weather's Wet rises (it builds up and dies away with the rain, see WeatherSystem). The same wetness goes to the
    // ground shader as globals: darker, faintly glossy ground and puddles on the dirt path (LookProfile.Wet*/Puddle*).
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

        static readonly int WetId = Shader.PropertyToID("_MorionWet");
        static readonly int Wet2Id = Shader.PropertyToID("_MorionWet2");
        static readonly int PuddleTintId = Shader.PropertyToID("_MorionPuddleTint");

        // Pure: the ground shader's wet globals at wetness w (see MorionGround.shader).
        public static void WetGroundGlobals(LookProfile D, float w, out Vector4 wet, out Vector4 wet2, out Vector4 tint)
        {
            float on = D.WetGroundEnabled ? Mathf.Clamp01(w) : 0f;
            wet = new Vector4(on, D.WetGrassDarken, D.WetDirtDarken, D.PuddlesEnabled ? D.PuddleCover : 0f);
            wet2 = new Vector4(D.WetGrassSmoothness, D.WetDirtSmoothness, D.PuddleSmoothness, Mathf.Max(0.5f, D.PuddleScale));
            tint = new Vector4(D.PuddleTint.r, D.PuddleTint.g, D.PuddleTint.b, D.PuddleDarken);
        }

        public Vector4 LastWetGlobal { get; private set; }

        partial void ComposeWeather(ref float temperature, ref float saturation, ref float exposure, ref float bloom)
        {
            float w = WetWeight;
            WeatherGrade(Data, w, out float t, out float s, out float e, out float b);
            temperature += t; saturation += s; exposure += e; bloom += b;
            WetGroundGlobals(Data, w, out var wet, out var wet2, out var tint);
            Shader.SetGlobalVector(WetId, wet);
            Shader.SetGlobalVector(Wet2Id, wet2);
            Shader.SetGlobalVector(PuddleTintId, tint);
            LastWetGlobal = wet;
        }
    }
}
