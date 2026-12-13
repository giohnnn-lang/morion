using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LuckCheerTests
    {
        // HMOTION_LUCKCHEER: the wiggle is 0 at both ends and swings both ways inside the envelope; live: pretending one
        // more lucky swing landed starts one cheer that tips her head both ways close to its full tilt and leans her
        // back, and is over by its length; the count going back (a reset) starts none.
        [AddonSelfTest]
        static IEnumerator LuckCheerTest(List<string> results)
        {
            bool rule = HeroineMotion.LuckCheerTilt(0f, 2f) == 0f && HeroineMotion.LuckCheerTilt(1f, 2f) == 0f
                        && HeroineMotion.LuckCheerTilt(0.5f, 2f) > 0.99f && HeroineMotion.LuckCheerTilt(0.25f, 2f) < -0.99f
                        && Mathf.Abs(HeroineMotion.LuckCheerTilt(0.4f, 0f) - 1f) < 1e-4f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.LuckCheerEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_LUCKCHEER no heroine/cheer off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float hi = 0f, lo = 0f, lean = 0f; bool started = false, over = false, reset = false;
            try
            {
                m.LuckSwingsForTest = 5;
                yield return null;
                m.LuckCheerClearForTest();
                int n0 = m.LuckCheers;
                m.LuckSwingsForTest = 6;
                yield return null;
                started = m.LuckCheers == n0 + 1;
                float len = Mathf.Max(0.1f, P.LuckCheerSeconds), g = Time.time, r = Time.realtimeSinceStartup;
                while (m.LuckCheering && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    hi = Mathf.Max(hi, m.LuckCheerTiltNow); lo = Mathf.Min(lo, m.LuckCheerTiltNow); lean = Mathf.Max(lean, m.LuckCheerLeanNow);
                }
                over = !m.LuckCheering && Time.time - g <= len + 0.2f;
                m.LuckSwingsForTest = 0;
                yield return null;
                reset = m.LuckCheers == n0 + 1 && !m.LuckCheering;
            }
            finally { if (m != null) { m.LuckSwingsForTest = null; m.LuckCheerClearForTest(); } }
            float td = P.LuckCheerTiltDeg;
            bool tilt = td <= 0f || P.LuckCheerWiggles < 1f || (hi > td * 0.6f && lo < -td * 0.6f && hi <= td + 1e-3f && lo >= -td - 1e-3f);
            bool leaned = P.LuckCheerLeanDeg <= 0f || (lean > P.LuckCheerLeanDeg * 0.8f && lean <= P.LuckCheerLeanDeg + 1e-3f);
            bool ok = rule && started && tilt && leaned && over && reset;
            results.Add($"HMOTION_LUCKCHEER started={started} tilt={tilt}({lo:0.0}..{hi:0.0}) lean={leaned}({lean:0.0}) over={over} reset={reset} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
