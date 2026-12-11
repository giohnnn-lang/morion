using UnityEngine;

namespace Morion.Systems
{
    // Season blend (0 summer .. 1 autumn): warms the grade and hands the ground shader a tint through a
    // global (_MorionSeason = rgb tint, a = amount). GrassField and AmbientMotes read AutumnWeight for the
    // grass and the falling leaves. Tunables: LookProfile (Autumn*).
    public partial class LookDirector
    {
        float? _previewAutumn;
        static readonly int SeasonId = Shader.PropertyToID("_MorionSeason");

        // 0..1, the profile's Autumn unless a capture/self-test holds another value.
        public float AutumnWeight => Mathf.Clamp01(_previewAutumn ?? (Data != null ? Data.Autumn : 0f));

        // Captures / self-tests: hold the season (1 = full autumn); null = the profile value.
        public void PreviewAutumn(float? a) { _previewAutumn = a; _snap = true; }

        partial void ComposeSeason(ref float temperature, ref float saturation, ref float exposure)
        {
            var D = Data;
            float a = AutumnWeight;
            temperature += a * D.AutumnTemperature;
            saturation += a * D.AutumnSaturation;
            exposure += a * D.AutumnExposure;
            var t = D.AutumnGroundTint;
            Shader.SetGlobalVector(SeasonId, new Vector4(t.r, t.g, t.b, a));
        }

        public static Color SeasonLerp(Color summer, Color autumn, float a) => Color.LerpUnclamped(summer, autumn, Mathf.Clamp01(a));
    }
}
