using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class StartleTests
    {
        // HMOTION_STARTLE: due only for a close notice while she is off guard and not just startled; the curve snaps
        // up and eases back to 0; live: with scene monsters ignored and her guard down, a monster noticing her 3 m
        // in front startles her once and she settles.
        [AddonSelfTest]
        static IEnumerator StartleTest(List<string> results)
        {
            bool due = HeroineMotion.StartleDue(true, 3f, 6f, 0f, 0.3f, 10f, 4f) && !HeroineMotion.StartleDue(false, 3f, 6f, 0f, 0.3f, 10f, 4f)
                && !HeroineMotion.StartleDue(true, 8f, 6f, 0f, 0.3f, 10f, 4f) && !HeroineMotion.StartleDue(true, 3f, 6f, 0.8f, 0.3f, 10f, 4f)
                && !HeroineMotion.StartleDue(true, 3f, 6f, 0f, 0.3f, 1f, 4f);
            bool curve = HeroineMotion.StartleCurve(0f) == 0f && Mathf.Approximately(HeroineMotion.StartleCurve(0.2f), 1f)
                && HeroineMotion.StartleCurve(1f) == 0f && HeroineMotion.StartleCurve(0.99f) < 0.01f;
            bool rule = due && curve;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.StartleEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_STARTLE no heroine/startle off or time paused (live skipped) due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool ignored = m.GuardIgnoreSceneForTest;
            int s0 = 0, got = 0; float peak = 0f, guard = 0f, since = 0f;
            try
            {
                m.GuardIgnoreSceneForTest = true;
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while ((m.GuardWeight > 0.02f || m.SinceStartle < m.Profile.StartleCooldown) && Time.time - g0 < 6f && Time.realtimeSinceStartup - r0 < 9f) yield return null;
                guard = m.GuardWeight; since = m.SinceStartle;
                yield return null;
                s0 = m.Startles;
                Morion.Combat.MonsterAI.FakeNoticeForTest(ctl.transform.position + ctl.transform.forward * 3f);
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < m.Profile.StartleSeconds + 0.2f && Time.realtimeSinceStartup - r1 < 4f)
                {
                    yield return null;
                    peak = Mathf.Max(peak, m.StartleAmount);
                }
                got = m.Startles - s0;
            }
            finally { m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"startles={got} peak={peak:0.00} settled={m.StartleAmount == 0f} guard={guard:0.00}";
            if (guard > 0.3f || since < m.Profile.StartleCooldown)
            {
                results.Add($"HMOTION_STARTLE guard or cooldown did not clear (live not judged) {vals} due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = got == 1 && peak > 0.8f && m.StartleAmount == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_STARTLE {vals} due={due} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
