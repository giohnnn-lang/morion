using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HappySkipTests
    {
        // HMOTION_HAPPYSKIP: rules (the mood is full until its last seconds and gone at 0; a step's bounce is 0 at both
        // ends and full a quarter in). Live: a good mood started; a slow step adds no bounce, a walking step does, near
        // full, then it settles; the mood counts down. No heroine, skip off or time paused: live parts not judged.
        [AddonSelfTest]
        static IEnumerator HappySkipTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(HeroineMotion.HappyMood(10f, 3f) - 1f) < eps && Mathf.Abs(HeroineMotion.HappyMood(1.5f, 3f) - 0.5f) < eps
                        && Mathf.Abs(HeroineMotion.HappyMood(0f, 3f)) < eps
                        && Mathf.Abs(HeroineMotion.HappyBounce(0f, 0.32f)) < eps && Mathf.Abs(HeroineMotion.HappyBounce(0.32f, 0.32f)) < eps
                        && Mathf.Abs(HeroineMotion.HappyBounce(0.08f, 0.32f) - 1f) < eps
                        && HeroineMotion.HappyBounce(0.2f, 0.32f) > 0f && HeroineMotion.HappyBounce(0.2f, 0.32f) < 1f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.HappySkipEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_HAPPYSKIP no heroine/skip off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            bool started = false, slowNo = false, bounced = false, settled = false, counting = false;
            float peak = 0f;
            try
            {
                m.HappyClearForTest();
                int s0 = m.HappySkips;
                m.HappyStartForTest();
                started = m.HappySkips == s0 + 1 && m.HappyLeftForTest > P.HappySkipSeconds - 0.01f;
                int st0 = m.HappySteps;
                m.HappyStepForTest(0, P.HappySkipMinSpeed * 0.5f);
                slowNo = m.HappySteps == st0;
                yield return null;
                float left0 = m.HappyLeftForTest;
                m.HappyStepForTest(1, P.HappySkipMinSpeed + 1f);
                float dur = Mathf.Max(0.05f, P.HappySkipStepSeconds);
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (Time.time - g < dur + 0.2f && Time.realtimeSinceStartup - r < dur + 4f)
                {
                    yield return null;
                    peak = Mathf.Max(peak, m.HappyBounceNow);
                }
                bounced = m.HappySteps == st0 + 1 && peak > 0.85f;
                settled = m.HappyBounceNow < eps;
                counting = m.HappyLeftForTest < left0 && m.HappyMoodNow > 0.99f;
            }
            finally { m.HappyClearForTest(); }
            bool ok = rule && started && slowNo && bounced && settled && counting;
            results.Add($"HMOTION_HAPPYSKIP rule={rule} started={started} slowNo={slowNo} peak={peak:F2} bounced={bounced} settled={settled} counting={counting} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
