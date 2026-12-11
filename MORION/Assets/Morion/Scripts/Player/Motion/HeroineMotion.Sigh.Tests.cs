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
            // Real monsters chasing her in the suite would keep her on guard: only the test fight counts here.
            m.GuardIgnoreSceneForTest = true;
            int s0 = m.Sighs;
            m.GuardEngagedForTest = true;
            float r0 = Time.realtimeSinceStartup;
            while (m.GuardWeight < 0.95f && Time.realtimeSinceStartup - r0 < 1.5f) yield return null;
            float reachedW = m.GuardWeight;
            m.GuardEngagedForTest = false;
            float r1 = Time.realtimeSinceStartup, peak = 0f, low = 0f, endSpeed = 0f;
            bool ended = false;
            while (Time.realtimeSinceStartup - r1 < m.Profile.GuardLinger + m.Profile.SighSeconds + 1.5f)
            {
                yield return null;
                if (!ended && !m.GuardEngaged) { ended = true; endSpeed = m.PlanarSpeed; }
                peak = Mathf.Max(peak, m.SighAmount); low = Mathf.Min(low, m.SighAmount);
                if (ended && m.Sighs > s0 && m.SighAmount == 0f && peak > 0.9f) break;
            }
            m.GuardIgnoreSceneForTest = false;
            int got = m.Sighs - s0;
            if (!ended || endSpeed > m.Profile.GuardStandSpeed || reachedW < m.Profile.SighMinGuard)
            {
                results.Add($"HMOTION_SIGH fight did not end while standing (live not judged) ended={ended} speed={endSpeed:0.00} guard={reachedW:0.00} dead={(body != null && body.IsDead)} nowSpeed={m.PlanarSpeed:0.00} dodging={ctl.IsDodging} due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = got == 1 && peak > 0.9f && low < -0.4f && m.SighAmount == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_SIGH sighs={got} in={peak:0.00} out={low:0.00} settled={m.SighAmount == 0f} due={due} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
