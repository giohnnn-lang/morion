using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class ScreenFadeTests
    {
        // LOOK_FADE: at the respawn warp the screen is fully dark at once, the line shows while it holds, then it
        // opens back to clear; Cover() dims to dark and opens again; nothing is left dark.
        [AddonSelfTest]
        static IEnumerator ScreenFadeTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.FadeEnabled) { results.Add("LOOK_FADE off in profile PASS"); yield break; }
            if (ScreenFade.Instance == null) new GameObject("ScreenFade").AddComponent<ScreenFade>();
            yield return null;
            var f = ScreenFade.Instance;
            if (f == null) { results.Add("LOOK_FADE no fade system FAIL"); yield break; }
            f.ResetForTest();

            f.RespawnedForTest();
            bool darkAtWarp = f.Alpha >= 0.999f;
            float lineMax = 0f, t0 = Time.realtimeSinceStartup;
            float budget = L.FadeHoldSeconds + L.FadeInSeconds + 1f;
            while (Time.realtimeSinceStartup - t0 < budget && (f.Alpha > 0f || f.Opening)) { lineMax = Mathf.Max(lineMax, f.LineAlpha); yield return null; }
            bool opened = f.Alpha <= 0f && !f.Opening;
            bool line = string.IsNullOrEmpty(L.FadeRespawnLine) || L.FadeHoldSeconds < 0.2f || lineMax > 0.3f;

            int c0 = f.Covers;
            f.Cover(0.2f, 0.1f);
            float peak = 0f; t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.2f + 0.1f + L.FadeInSeconds + 1f)
            {
                peak = Mathf.Max(peak, f.Alpha);
                if (peak >= 0.999f && f.Alpha <= 0f) break;
                yield return null;
            }
            bool cover = f.Covers == c0 + 1 && peak >= 0.999f && f.Alpha <= 0f;
            f.ResetForTest();

            bool ok = darkAtWarp && opened && line && cover;
            results.Add($"LOOK_FADE darkAtWarp={darkAtWarp} line={line}({lineMax:0.00}) opened={opened} cover={cover}(peak {peak:0.00}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
