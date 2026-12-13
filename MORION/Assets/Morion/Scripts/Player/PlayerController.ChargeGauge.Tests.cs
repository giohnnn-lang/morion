using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargeGaugeTests
    {
        // UI_CHARGEGAUGE: rules (lit segments follow the charge, none at 0, all at full; breathing stays in 0..1).
        // Live, with the held button set by the test and no blow: partway the ring shows part lit; full, it lights
        // every segment and pops once; dropped (no slash), it fades out and hides.
        [AddonSelfTest]
        static IEnumerator ChargeGaugeTest(List<string> results)
        {
            bool lit = PlayerController.GaugeLit(0f, 48) == 0 && PlayerController.GaugeLit(1f, 48) == 48 && PlayerController.GaugeLit(0.5f, 48) == 24
                       && PlayerController.GaugeLit(2f, 48) == 48 && PlayerController.GaugeLit(0.5f, 0) == 0;
            bool breath = true;
            for (float t = 0f; t < 1f; t += 0.07f) { float b = PlayerController.GaugeBreath(t, 2.2f); if (b < 0f || b > 1f) breath = false; }
            bool rules = lit && breath;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl != null && P != null && P.ChargeEnabled && P.ChargeGaugeEnabled && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    int full0 = ctl.GaugeFulls;
                    ctl.ChargeHoldForTest = true;
                    float g0 = Time.time, t0 = Time.realtimeSinceStartup;
                    float half = P.ChargeHoldStart + P.ChargeSeconds * 0.5f;
                    while (Time.time - g0 < half && Time.realtimeSinceStartup - t0 < half + 3f) yield return null;
                    bool partShown = ctl.GaugeShown && ctl.GaugeLitSegments > 0 && ctl.GaugeLitSegments < 48;
                    float full = P.ChargeHoldStart + P.ChargeSeconds + 0.1f;
                    bool popped = false;
                    while (Time.time - g0 < full && Time.realtimeSinceStartup - t0 < full + 3f) { if (ctl.GaugeScaleNow > 1.02f) popped = true; yield return null; }
                    if (!ctl.ChargeReady) live = "(not judged: charge did not fill)";
                    else
                    {
                        bool allLit = ctl.GaugeLitSegments == 48 && ctl.GaugeFulls == full0 + 1;
                        if (!popped) { float g1 = Time.time; while (Time.time - g1 < 0.05f && Time.realtimeSinceStartup - t0 < full + 4f) { if (ctl.GaugeScaleNow > 1.02f) popped = true; yield return null; } }
                        popped |= P.ChargeGaugePop <= 0f;
                        ctl.ChargeResetForTest();          // drop the wind-up without a slash
                        g0 = Time.time; t0 = Time.realtimeSinceStartup;
                        float fade = 1.5f / Mathf.Max(0.5f, P.ChargeGaugeFadeRate) + 0.3f;
                        while (ctl.GaugeShown && Time.time - g0 < fade && Time.realtimeSinceStartup - t0 < fade + 3f) yield return null;
                        bool hidden = !ctl.GaugeShown && ctl.GaugeAlphaNow <= 0f;
                        liveOk = partShown && allLit && popped && hidden;
                        live = $"part={partShown} allLit={allLit} popped={popped} hidden={hidden}";
                    }
                }
                finally { ctl.ChargeResetForTest(); }
            }
            bool ok = rules && liveOk;
            results.Add($"UI_CHARGEGAUGE lit={lit} breath={breath} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
