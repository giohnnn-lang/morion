using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SporeCoughTests
    {
        // HMOTION_SPORECOUGH: a cough snaps up over its first quarter and eases back to nothing by its end; live: told
        // she is in a spore cloud, the weight comes up full and she coughs at least twice (the first at once); told she
        // is out, the weight fades away and no further coughs come.
        [AddonSelfTest]
        static IEnumerator SporeCoughTest(List<string> results)
        {
            const float d = 0.4f;
            bool rule = HeroineMotion.CoughPulse(0f, d) < 1e-4f && Mathf.Abs(HeroineMotion.CoughPulse(d * 0.25f, d) - 1f) < 1e-3f
                        && HeroineMotion.CoughPulse(d * 0.6f, d) > 0.1f && HeroineMotion.CoughPulse(d * 0.6f, d) < 0.9f
                        && HeroineMotion.CoughPulse(d * 0.99f, d) < 0.01f && HeroineMotion.CoughPulse(d, d) == 0f
                        && HeroineMotion.CoughPulse(-0.1f, d) == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.SporeCoughEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SPORECOUGH no heroine/cough off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float rate = Mathf.Max(0.1f, P.SporeCoughRate);
            float inW = 0f, outW = 1f, coughPeak = 0f;
            int coughsIn = 0, coughsAfter = 0;
            try
            {
                int c0 = m.Coughs;
                m.SlowedOverride = true;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                float hold = 1f / rate + Mathf.Max(0.1f, P.SporeCoughEvery) * 1.5f + 0.2f;
                while (Time.time - g1 < hold && Time.realtimeSinceStartup - r1 < 6f)
                {
                    yield return null;
                    inW = Mathf.Max(inW, m.SporeCoughWeight);
                    coughPeak = Mathf.Max(coughPeak, m.CoughNow);
                }
                coughsIn = m.Coughs - c0;
                m.SlowedOverride = false;
                int c1 = m.Coughs;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                outW = m.SporeCoughWeight;
                coughsAfter = m.Coughs - c1;
            }
            finally { m.SlowedOverride = null; }
            bool live = inW > 0.95f && coughsIn >= 2 && coughPeak > 0.8f && outW < 0.05f && coughsAfter == 0;
            bool ok = rule && live;
            results.Add($"HMOTION_SPORECOUGH in={inW:0.00} coughs={coughsIn} peak={coughPeak:0.00} out={outW:0.00} after={coughsAfter} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
