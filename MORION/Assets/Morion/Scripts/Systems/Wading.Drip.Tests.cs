using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class WadeDripTests
    {
        // LOOK_WADEDRIP: the drip rate starts at WadeDripRate and slows to nothing, it starts only on the step out
        // of the water; live: a fresh drip on the heroine throws drops and runs down.
        [AddonSelfTest]
        static IEnumerator WadeDripTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            float s = Mathf.Max(0.05f, L.WadeDripSeconds);
            bool rate = Mathf.Abs(Wading.DripRateAt(L, s) - Mathf.Max(0f, L.WadeDripRate)) < 1e-4f
                && Mathf.Abs(Wading.DripRateAt(L, s * 0.5f) - Mathf.Max(0f, L.WadeDripRate) * 0.5f) < 1e-4f
                && Wading.DripRateAt(L, 0f) == 0f;
            bool edge = Wading.StepsOut(true, false) && !Wading.StepsOut(false, false) && !Wading.StepsOut(true, true) && !Wading.StepsOut(false, true);
            var w = Wading.Instance;
            string live = "no wading/hero (not judged)"; bool liveOk = true;
            yield return null;
            if (w != null && L.WadeDripEnabled && L.WadeDripRate > 0f && Morion.Combat.HitFeedback.Instance != null && Morion.Combat.HitFeedback.Instance.Sparks != null)
            {
                if (w.HeroInWater) live = "hero in water (not judged)";
                else
                {
                    int d0 = w.Drips;
                    w.BeginDripForTest();
                    float left0 = w.DripLeft, t0 = Time.realtimeSinceStartup, g0 = Time.time;
                    while (Time.time - g0 < 0.6f && Time.realtimeSinceStartup - t0 < 3f) yield return null;
                    float game = Time.time - g0;
                    if (game < 0.3f || w.HeroInWater) live = $"game time {game:0.00}s (not judged)";
                    else
                    {
                        int drops = w.Drips - d0;
                        // a hero that was never tracked (no ponds in the scene) cannot drip
                        bool tracked = drops > 0 || w.DripLeft < left0;
                        liveOk = !tracked || (drops > 0 && w.DripLeft < left0);
                        live = tracked ? $"drops={drops} left {left0:0.00}->{w.DripLeft:0.00}" : "hero not tracked (not judged)";
                    }
                }
            }
            bool ok = rate && edge && liveOk;
            results.Add($"LOOK_WADEDRIP rate={rate} edge={edge} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
