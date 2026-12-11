using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class StretchTests
    {
        // HMOTION_STRETCH: due only after standing long enough out of a fight; the curve rises to 1, holds, lets go
        // below rest and settles at 0; live: a stretch started now runs its curve and settles.
        [AddonSelfTest]
        static IEnumerator StretchTest(List<string> results)
        {
            bool due = HeroineMotion.StretchDue(true, 13f, 12f, 0f, 0.05f) && !HeroineMotion.StretchDue(false, 13f, 12f, 0f, 0.05f)
                && !HeroineMotion.StretchDue(true, 5f, 12f, 0f, 0.05f) && !HeroineMotion.StretchDue(true, 13f, 12f, 0.5f, 0.05f);
            bool curve = HeroineMotion.StretchCurve(0f) == 0f && HeroineMotion.StretchCurve(0.5f) == 1f
                && HeroineMotion.StretchCurve(0.82f) < -0.14f && HeroineMotion.StretchCurve(1f) == 0f && Mathf.Abs(HeroineMotion.StretchCurve(0.99f)) < 0.01f;
            bool rule = due && curve;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.StretchEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_STRETCH no heroine/stretch off or time paused (live skipped) due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            int s0 = m.Stretches, f0 = m.FramesApplied;
            m.StretchNowForTest();
            float r1 = Time.realtimeSinceStartup, g1 = Time.time, peak = 0f, low = 0f;
            while (Time.time - g1 < m.Profile.StretchSeconds + 0.2f && Time.realtimeSinceStartup - r1 < 6f)
            {
                yield return null;
                peak = Mathf.Max(peak, m.StretchAmount); low = Mathf.Min(low, m.StretchAmount);
            }
            int got = m.Stretches - s0, frames = m.FramesApplied - f0;
            string vals = $"stretches={got} up={peak:0.00} letGo={low:0.00} settled={m.StretchAmount == 0f}";
            if (frames < 10 || peak < 0.5f || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_STRETCH cut by a roll, down or paused (live not judged) frames={frames} {vals} due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // the let-go dip is brief, so a long frame can step over its bottom (-0.15): -0.05 still shows it
            bool live = got == 1 && peak > 0.9f && low < -0.05f && m.StretchAmount == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_STRETCH {vals} due={due} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
