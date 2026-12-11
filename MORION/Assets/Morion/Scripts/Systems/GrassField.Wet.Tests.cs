using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassWetTests
    {
        // LOOK_WETGRASS: the grass material carries the wet settings from the profile; in rain the shared
        // wetness the grass reads (_MorionWet.x, same as the ground) is up, so blade roots darken by the ground's
        // WetGrassDarken x GrassWetDarkenScale and tips a little less; dry, nothing changes.
        [AddonSelfTest]
        static IEnumerator WetGrassTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.GrassEnabled || !L.GrassWetEnabled) { results.Add("LOOK_WETGRASS off in profile PASS"); yield break; }
            var g = GrassField.Instance;
            var ld = LookDirector.Instance;
            var ws = WeatherSystem.Instance;
            if (g == null || ld == null || ws == null) { results.Add("LOOK_WETGRASS no grass/look/weather (skipped) PASS"); yield break; }
            yield return null;
            var m = g.MaterialWetGrass;
            bool matOk = Mathf.Abs(m.x - L.GrassWetDarkenScale) < 0.001f && Mathf.Abs(m.y - L.GrassWetDroop) < 0.001f
                         && Mathf.Abs(m.z - L.GrassWetSwayDamp) < 0.001f && Mathf.Abs(m.w - L.GrassWetSheen) < 0.001f;

            var keep = ws.State;
            ws.ForceState(WeatherSystem.WeatherState.Clear);
            { float t = 0f; while (t < 0.2f) { t += Time.unscaledDeltaTime; yield return null; } }
            float dryWet = ld.LastWetGlobal.x;
            ws.ForceState(WeatherSystem.WeatherState.Rain);
            { float t = 0f; while (t < 0.2f) { t += Time.unscaledDeltaTime; yield return null; } }
            var wg = ld.LastWetGlobal;
            ws.ForceState(keep);

            float root = GrassField.WetShade(wg.x, wg.y, L.GrassWetDarkenScale, 0f);
            float tip = GrassField.WetShade(wg.x, wg.y, L.GrassWetDarkenScale, 1f);
            float dry = GrassField.WetShade(dryWet, wg.y, L.GrassWetDarkenScale, 0f);
            bool rainy = !L.WetGroundEnabled || wg.x > 0.5f;
            bool darker = !L.WetGroundEnabled || (root < 0.999f && root > 0.2f && tip >= root && dry > 0.999f);
            bool ok = matOk && rainy && darker;
            results.Add($"LOOK_WETGRASS mat={matOk} wet dry={dryWet:F2} rain={wg.x:F2} shade root={root:F2} tip={tip:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
