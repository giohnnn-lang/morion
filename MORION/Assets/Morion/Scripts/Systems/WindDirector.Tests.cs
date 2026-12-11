using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class WindDirectorTests
    {
        // LOOK_WIND: the shared wind strength is the base at an average gust, rises and falls by WindGustAmount,
        // is stronger in rain by WindRainBoost, never drops under WindFloor; the live value moves over time
        // (gusts) and is what the shaders get; chimney smoke drift follows it.
        [AddonSelfTest]
        static IEnumerator WindTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            var wd = WindDirector.Instance;
            if (wd == null) { results.Add("LOOK_WIND no WindDirector FAIL"); yield break; }
            if (!L.WindEnabled) { results.Add($"LOOK_WIND off in profile current={WindDirector.Current:F2} {(Mathf.Approximately(WindDirector.StrengthFor(L, 0.9f, 1f), 1f) ? "PASS" : "FAIL")}"); yield break; }
            float avg = WindDirector.StrengthFor(L, 0.5f, 0f);
            float hi = WindDirector.StrengthFor(L, 1f, 0f), lo = WindDirector.StrengthFor(L, 0f, 0f);
            float rain = WindDirector.StrengthFor(L, 0.5f, 1f);
            bool math = Mathf.Abs(avg - L.WindBase) < 1e-4f
                        && Mathf.Abs(hi - L.WindBase * (1f + L.WindGustAmount)) < 1e-4f
                        && Mathf.Abs(lo - Mathf.Max(L.WindBase * L.WindFloor, L.WindBase * (1f - L.WindGustAmount))) < 1e-4f
                        && Mathf.Abs(rain - L.WindBase * (1f + L.WindRainBoost)) < 1e-4f;

            float s0 = wd.Strength, minS = s0, maxS = s0;
            float t = 0f;
            while (t < 1.5f) { t += Time.deltaTime; yield return null; minS = Mathf.Min(minS, wd.Strength); maxS = Mathf.Max(maxS, wd.Strength); }
            bool moves = maxS - minS > 1e-4f || Time.timeScale < 0.01f || L.WindGustAmount <= 0f;
            Vector4 g = Shader.GetGlobalVector("_MorionWind");
            bool sent = Mathf.Abs(g.x - wd.Strength) < 1e-3f && g.y > 0.5f;
            bool inRange = minS >= L.WindBase * L.WindFloor - 1e-4f && maxS <= L.WindBase * (1f + L.WindGustAmount) * (1f + L.WindRainBoost) + 1e-4f;
            bool ok = math && moves && sent && inRange;
            results.Add($"LOOK_WIND math={math} live {minS:F3}..{maxS:F3} sent={sent} inRange={inRange} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
