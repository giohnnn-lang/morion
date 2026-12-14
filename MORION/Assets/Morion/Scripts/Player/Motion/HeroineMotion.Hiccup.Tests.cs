using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class HiccupTests
    {
        // HMOTION_HICCUP: rules (the run of drinks grows inside the window and starts over outside it; one jolt rises,
        // falls and is 0 outside; the fit picks the right hiccup and is 0 before the first; the length adds up).
        // Hook: her own controller's potion counts toward a run, a null one does not. Drinks: one potion or slow
        // drinks never start a fit, quick drinks do on the set count. Live: the fit jolts the set number of times with
        // the tilt to both sides, peaks near the set amounts and is over by its length. No heroine / hiccup off /
        // time paused / she is down: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator HiccupTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = HeroineMotion.HiccupStreak(0, 1f, 4f) == 1
                        && HeroineMotion.HiccupStreak(1, 1f, 4f) == 2
                        && HeroineMotion.HiccupStreak(2, 3.5f, 4f) == 3
                        && HeroineMotion.HiccupStreak(2, 6f, 4f) == 1
                        && HeroineMotion.HiccupStreak(2, float.PositiveInfinity, 4f) == 1
                        && HeroineMotion.HiccupPulse(0f, 0.06f, 0.28f) < eps
                        && HeroineMotion.HiccupPulse(-0.1f, 0.06f, 0.28f) < eps
                        && HeroineMotion.HiccupPulse(0.35f, 0.06f, 0.28f) < eps
                        && Mathf.Abs(HeroineMotion.HiccupPulse(0.06f, 0.06f, 0.28f) - 1f) < 0.02f
                        && HeroineMotion.HiccupPulse(0.1f, 0.06f, 0.28f) > HeroineMotion.HiccupPulse(0.25f, 0.06f, 0.28f)
                        && HeroineMotion.HiccupIndex(0.5f, 3, 0.9f, 0.7f) == -1
                        && HeroineMotion.HiccupIndex(1.0f, 3, 0.9f, 0.7f) == 0
                        && HeroineMotion.HiccupIndex(1.7f, 3, 0.9f, 0.7f) == 1
                        && HeroineMotion.HiccupIndex(9f, 3, 0.9f, 0.7f) == 2
                        && HeroineMotion.HiccupIndex(1f, 0, 0.9f, 0.7f) == -1
                        && HeroineMotion.HiccupFit(0.5f, 3, 0.9f, 0.7f, 0.06f, 0.28f) < eps
                        && HeroineMotion.HiccupFit(0.96f, 3, 0.9f, 0.7f, 0.06f, 0.28f) > 0.9f
                        && HeroineMotion.HiccupFit(1.66f, 3, 0.9f, 0.7f, 0.06f, 0.28f) > 0.9f
                        && HeroineMotion.HiccupFit(1.5f, 3, 0.9f, 0.7f, 0.06f, 0.28f) < eps
                        && Mathf.Abs(HeroineMotion.HiccupLength(3, 0.9f, 0.7f, 0.06f, 0.28f) - 2.64f) < eps
                        && HeroineMotion.HiccupLength(0, 0.9f, 0.7f, 0.06f, 0.28f) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.HiccupEnabled
                || Time.timeScale < 0.05f || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_HICCUP no heroine/hiccup off/she is down or time paused (hook and live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            int need = Mathf.Max(2, P.HiccupDrinks);
            float win = Mathf.Max(0.1f, P.HiccupWindow);

            // hook: her own potion counts toward the run, a null one does not
            bool hookOwn = false, hookNull = false;
            try
            {
                m.HiccupClearForTest();
                m.HiccupHookForTest(null);
                hookNull = m.HiccupStreakNow == 0;
                m.HiccupHookForTest(m.HiccupCtlForTest);
                hookOwn = m.HiccupCtlForTest == null || m.HiccupStreakNow == 1 || m.Hiccuping;
            }
            finally { m.HiccupClearForTest(); }
            bool hookOk = hookOwn && hookNull;

            // drinks, fed with set times far from now
            bool single = false, slow = true, quick = false;
            try
            {
                m.HiccupClearForTest();
                int h0 = m.Hiccups;
                single = !m.HiccupDrinkForTest(1000f) && m.Hiccups == h0;
                m.HiccupClearForTest();
                for (int i = 0; i < need + 1; i++) slow &= !m.HiccupDrinkForTest(1000f + i * (win + 1f));
                slow &= m.Hiccups == h0;
                m.HiccupClearForTest();
                bool early = false;
                for (int i = 0; i < need - 1; i++) early |= m.HiccupDrinkForTest(1000f + i * win * 0.25f);
                quick = !early && m.HiccupDrinkForTest(1000f + (need - 1) * win * 0.25f) && m.Hiccups == h0 + 1 && m.Hiccuping;
            }
            finally { m.HiccupClearForTest(); }

            // live
            float len = HeroineMotion.HiccupLength(P.HiccupCount, P.HiccupDelay, P.HiccupGap, P.HiccupAttack, P.HiccupDecay);
            bool started = false, over = false;
            float chMax = 0f, shMax = 0f, tiHi = 0f, tiLo = 0f, took = -1f, last = 0f;
            int jolts = 0;
            try
            {
                m.HiccupClearForTest();
                for (int i = 0; i < need; i++) started = m.HiccupDrinkForTest(2000f + i * 0.1f);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m != null && m.Hiccuping && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    float p = m.HiccupPulseNow;
                    if (p > 0.5f && last <= 0.5f) jolts++;
                    last = p;
                    chMax = Mathf.Max(chMax, m.HiccupChestNow); shMax = Mathf.Max(shMax, m.HiccupShoulderNow);
                    tiHi = Mathf.Max(tiHi, m.HiccupTiltNow); tiLo = Mathf.Min(tiLo, m.HiccupTiltNow);
                }
                took = Time.time - g;
                over = m != null && !m.Hiccuping && took <= len + 0.2f;
            }
            finally { if (m != null) m.HiccupClearForTest(); }
            if (m == null) { results.Add($"HMOTION_HICCUP heroine gone mid-test (live not judged) rule={rule} hook={hookOk} {(rule && hookOk ? "PASS" : "FAIL")}"); yield break; }

            // a slow frame can skip a short jolt's top: judge the peaks loosely and the count as at least most of them
            bool count = P.HiccupCount <= 0 || P.HiccupAttack + P.HiccupDecay < 0.1f || (jolts >= Mathf.Max(1, P.HiccupCount - 1) && jolts <= P.HiccupCount);
            bool chest = P.HiccupChestDeg <= 0.5f || (chMax > P.HiccupChestDeg * 0.5f && chMax <= P.HiccupChestDeg + eps);
            bool shoulder = P.HiccupShoulderDeg <= 0.5f || (shMax > P.HiccupShoulderDeg * 0.5f && shMax <= P.HiccupShoulderDeg + eps);
            bool tilt = P.HiccupTiltDeg <= 0.5f || P.HiccupCount < 2 || (tiHi > P.HiccupTiltDeg * 0.3f && tiLo < -P.HiccupTiltDeg * 0.3f);
            bool liveOk = started && count && chest && shoulder && tilt && over;
            bool ok = rule && hookOk && single && slow && quick && liveOk;
            results.Add($"HMOTION_HICCUP rule={rule} hook={hookOk}(own={hookOwn} null={hookNull}) single={single} slow={slow} quick={quick} started={started} "
                        + $"jolts={count}({jolts}/{P.HiccupCount}) chest={chest}({chMax:0.0}) shoulder={shoulder}({shMax:0.0}) tilt={tilt}({tiLo:0.0}..{tiHi:0.0}) "
                        + $"over={over}({took:0.00}s/{len:0.00}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
