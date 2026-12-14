using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class RainSlipTests
    {
        // HMOTION_RAINSLIP: rules (due only wet, alive, after a long enough run just over, all but stopped, past the
        // wait). Live with her pace and the rain pretended: a run then a stop on dry ground does not slip; a short dash
        // then a stop in rain does not slip; a proper run then a stop in rain slips at once (counted), tips back and lifts
        // her shoulders close to the full amounts, wobbles both ways and is over by its length. No heroine, slip off or
        // time paused: the live parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator RainSlipTest(List<string> results)
        {
            bool rule = HeroineMotion.RainSlipDue(true, 1f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(false, 1f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 0.2f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 1f, 0.5f, 0.3f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 1f, 0.5f, 1f, 0.6f, 0.8f, 0.45f, 0.2f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 1f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 1.5f, 0.5f, false, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 1f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, true, 5f, 4f)
                        && !HeroineMotion.RainSlipDue(true, 1f, 0.5f, 1f, 0.6f, 0.2f, 0.45f, 0.2f, 0.5f, false, 3f, 4f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.RainSlipEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_RAINSLIP no heroine/slip off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float len = Mathf.Max(0.05f, P.RainSlipSeconds), run = Mathf.Max(0f, P.RainSlipMinRun);
            float fast = P.RainSlipRunSpeed + 1f, still = Mathf.Max(0f, P.RainSlipStopSpeed * 0.5f);
            bool dryNo = false, shortNo = false, slipped = false, over = false;
            float back = 0f, sh = 0f, wl = 0f, wr = 0f;
            try
            {
                // dry ground: a run and a stop
                m.RainSlipClearForTest();
                int n0 = m.RainSlips;
                m.RainSlipWetOverride = 0f; m.RainSlipSpeedOverride = fast;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (Time.time - g < run + 0.2f && Time.realtimeSinceStartup - r < run + 5f) yield return null;
                m.RainSlipSpeedOverride = still;
                yield return null; yield return null; yield return null;
                dryNo = m.RainSlips == n0 && !m.RainSlipping;

                // rain, but only a short dash
                m.RainSlipClearForTest();
                m.RainSlipWetOverride = 1f; m.RainSlipSpeedOverride = fast;
                g = Time.time; r = Time.realtimeSinceStartup;
                while (Time.time - g < run * 0.3f && Time.realtimeSinceStartup - r < run + 5f) yield return null;
                m.RainSlipSpeedOverride = still;
                yield return null; yield return null; yield return null;
                shortNo = m.RainSlips == n0 && !m.RainSlipping;

                // rain and a proper run
                m.RainSlipClearForTest();
                m.RainSlipWetOverride = 1f; m.RainSlipSpeedOverride = fast;
                g = Time.time; r = Time.realtimeSinceStartup;
                while (Time.time - g < run + 0.2f && Time.realtimeSinceStartup - r < run + 5f) yield return null;
                m.RainSlipSpeedOverride = still;
                g = Time.time; r = Time.realtimeSinceStartup;
                yield return null; yield return null;
                slipped = m.RainSlips == n0 + 1 && m.RainSlipping;
                while (m.RainSlipping && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    back = Mathf.Max(back, m.RainSlipBackNow); sh = Mathf.Max(sh, m.RainSlipShoulderNow);
                    wl = Mathf.Max(wl, m.RainSlipWobbleNow); wr = Mathf.Min(wr, m.RainSlipWobbleNow);
                    yield return null;
                }
                over = !m.RainSlipping && Time.time - g <= len + 0.25f;
            }
            finally { if (m != null) m.RainSlipClearForTest(); }
            bool Near(float v, float full) => full <= 0.5f || (v > full * 0.85f && v <= full + 1e-3f);
            bool caught = Near(back, P.RainSlipBackDeg) && Near(sh, P.RainSlipShoulderDeg);
            bool wobbled = P.RainSlipWobbleDeg <= 0.5f || P.RainSlipWobbles < 1f || (wl > P.RainSlipWobbleDeg * 0.3f && wr < -P.RainSlipWobbleDeg * 0.3f);
            bool ok = rule && dryNo && shortNo && slipped && caught && wobbled && over;
            results.Add($"HMOTION_RAINSLIP rule={rule} dry={dryNo} short={shortNo} slipped={slipped} caught={caught}({back:0.0}/{sh:0.0}) wobbled={wobbled}({wr:0.0}..{wl:0.0}) over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
