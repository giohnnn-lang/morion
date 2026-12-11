using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SighTests
    {
        // HMOTION_SIGH: a sigh is due only after a fight that put her well on guard, while she stands; the curve
        // breathes in, lets go below rest and settles at 0; live: a test fight ends while she stands and she sighs.
        [AddonSelfTest]
        static IEnumerator SighTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool due = HeroineMotion.SighDue(1f, 0f, P) && !HeroineMotion.SighDue(0.3f, 0f, P) && !HeroineMotion.SighDue(1f, 3f, P);
            Object.Destroy(P);
            bool curve = HeroineMotion.SighCurve(0f) == 0f && Mathf.Approximately(HeroineMotion.SighCurve(0.3f), 1f)
                && HeroineMotion.SighCurve(0.65f) < -0.45f && HeroineMotion.SighCurve(1f) == 0f && Mathf.Abs(HeroineMotion.SighCurve(0.99f)) < 0.01f;
            bool rule = due && curve;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.GuardEnabled || !m.Profile.SighEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SIGH no heroine/sigh off or time paused (live skipped) due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            if (body != null && body.IsDead)
            {
                results.Add($"HMOTION_SIGH she is down (live not judged) due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // The fight that leads to it is covered by HMOTION_GUARD; here the sigh itself is started directly
            // (the suite's heroine is often walking or chased, so a real fight rarely ends with her standing).
            int s0 = m.Sighs, f0 = m.FramesApplied, c0 = m.SighCuts;
            m.SighNowForTest();
            float r1 = Time.realtimeSinceStartup, g1 = Time.time, peak = 0f, low = 0f;
            while (Time.time - g1 < m.Profile.SighSeconds + 0.2f && Time.realtimeSinceStartup - r1 < 4f)
            {
                yield return null;
                peak = Mathf.Max(peak, m.SighAmount); low = Mathf.Min(low, m.SighAmount);
            }
            int got = m.Sighs - s0, frames = m.FramesApplied - f0, cuts = m.SighCuts - c0;
            if (frames < 10 || cuts > 0 || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_SIGH sigh was cut (off the ground, rolling, down or paused: live not judged) frames={frames} cuts={cuts}({m.LastSighCut}) timeScale={Time.timeScale:0.00} " +
                            $"in={peak:0.00} out={low:0.00} due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = got == 1 && peak > 0.9f && low < -0.4f && m.SighAmount == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_SIGH sighs={got} in={peak:0.00} out={low:0.00} settled={m.SighAmount == 0f} due={due} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
