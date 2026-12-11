using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public partial class LookDirector
    {
        // LOOK_TONE: at noon the grade is brighter and softer than the authored profile and the shadows are
        // lifted; at midnight it is darker than at noon; with linear fog on, the noon haze starts closer than
        // the scene's own fog start.
        [AddonSelfTest]
        static IEnumerator ToneTest(List<string> results)
        {
            var d = Instance;
            if (d == null) { results.Add("LOOK_TONE no LookDirector FAIL"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (d.Volume == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            if (d.Volume == null) { results.Add("LOOK_TONE no volume bound FAIL"); yield break; }
            if (!d.Data.DayToneEnabled) { results.Add("LOOK_TONE off in profile PASS"); yield break; }

            d.PreviewTime(0.25f); yield return null; yield return null;
            float noonExp = d.Exposure, noonSat = d.Saturation, noonLift = d.ShadowsValue.w, noonFog = d.FogStart;
            d.PreviewTime(0.75f); yield return null; yield return null;
            float nightExp = d.Exposure;
            d.PreviewTime(null);

            bool fogOn = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && d._bFogEnd > d._bFogStart;
            bool day = noonExp > d.BaseExposure + d.Data.NoonExposure * 0.5f && noonSat < d.BaseSaturation + d.Data.NoonSaturation * 0.5f && noonLift >= d._bShadows.w + d.Data.NoonShadowLift * 0.5f;
            bool night = nightExp < noonExp - 0.1f;
            bool haze = !d.Data.HazeEnabled || !fogOn || noonFog < d._bFogStart - 0.5f;
            bool ok = day && night && haze;
            results.Add($"LOOK_TONE exp base={d.BaseExposure:F2} noon={noonExp:F2} night={nightExp:F2} sat base={d.BaseSaturation:F0} noon={noonSat:F0} shadowLift={noonLift:F2} fog={(fogOn ? $"{d._bFogStart:F0}->{noonFog:F0}" : "off")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
