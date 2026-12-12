using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // Ultimate layer of the grade: while the heroine gathers "Dawn Bloom" the screen darkens, greys and closes in
    // (warm dark vignette), so the gather reads as a held breath; on release it lets go at once with a short warm
    // flash. Real time, so the slow motion and hit stop do not stretch it. Tunables: LookProfile.UltGrade.
    public partial class LookDirector
    {
        // Self-tests: pretend the ultimate is this far through its gather / was released this many real seconds ago.
        [System.NonSerialized] internal float? UltGatherForTest;
        [System.NonSerialized] internal float? UltSinceReleaseForTest;

        public float UltDimShown { get; private set; }
        public float UltFlashShown { get; private set; }

        // Pure rule: grade offsets for a gather `share` (0..1; ignored unless gathering) and `sinceRelease` real
        // seconds after the release (negative = none). vigMix: how far to pull the vignette colour to the dim colour.
        public static void UltimateGrade(LookProfile D, bool gathering, float share, float sinceRelease,
            out float dExp, out float dSat, out float dVig, out float vigMix, out float dim, out float flash)
        {
            dim = 0f; flash = 0f;
            if (D != null && D.UltGradeEnabled)
            {
                if (gathering) dim = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share / Mathf.Max(0.01f, D.UltGradeDimIn)));
                float secs = Mathf.Max(0.01f, D.UltGradeFlashSeconds);
                if (sinceRelease >= 0f && sinceRelease < secs) { float k = 1f - sinceRelease / secs; flash = k * k; }
            }
            dExp = D != null ? D.UltGradeDimExposure * dim + D.UltGradeFlashExposure * flash : 0f;
            dSat = D != null ? D.UltGradeDimSaturation * dim + D.UltGradeFlashSaturation * flash : 0f;
            dVig = D != null ? D.UltGradeDimVignette * dim : 0f;
            vigMix = dim;
        }

        partial void ComposeUltimate(ref float exposure, ref float saturation, ref float vignette, ref Color vignetteColor)
        {
            var D = Data;
            if (D == null) return;
            var u = UltimateStrike.Instance;
            bool gathering = UltGatherForTest.HasValue || (u != null && u.Now == UltimateStrike.Phase.Gather);
            float share = UltGatherForTest ?? (u != null ? u.GatherShare : 0f);
            float since = UltSinceReleaseForTest ?? (u != null ? Time.realtimeSinceStartup - u.LastReleaseRealtime : -1f);
            UltimateGrade(D, gathering, share, since, out float dExp, out float dSat, out float dVig, out float mix,
                out float dim, out float flash);
            UltDimShown = dim; UltFlashShown = flash;
            exposure += dExp;
            saturation += dSat;
            vignette += dVig;
            if (mix > 0f) vignetteColor = Color.Lerp(vignetteColor, D.UltGradeDimVignetteColor, mix);
        }
    }
}
