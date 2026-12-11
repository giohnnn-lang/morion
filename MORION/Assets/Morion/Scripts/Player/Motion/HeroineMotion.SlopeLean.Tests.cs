using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SlopeLeanTests
    {
        // HMOTION_SLOPE: the grade is rise over ground covered (none in the air or when standing); the lean follows
        // the grade within its limits, only while moving and on the ground, and gives way to her ready stance; live:
        // with nearby monsters ignored she is told she walks up a 20 deg slope, then down it, then stands, and the
        // lean settles forward, back, then upright.
        [AddonSelfTest]
        static IEnumerator SlopeLeanTest(List<string> results)
        {
            bool grade = Mathf.Abs(HeroineMotion.SlopeGradeOf(new Vector3(1f, 1f, 0f), true) - 45f) < 0.01f
                && Mathf.Abs(HeroineMotion.SlopeGradeOf(new Vector3(0f, -0.5f, 0.866f), true) + 30f) < 0.05f
                && HeroineMotion.SlopeGradeOf(new Vector3(1f, 1f, 0f), false) == 0f
                && HeroineMotion.SlopeGradeOf(new Vector3(0.01f, 0.2f, 0f), true) == 0f;
            bool rule = Mathf.Approximately(HeroineMotion.SlopeLeanTarget(true, 20f, 3f, 0.4f, 0.35f, 7f, 4f, true, 0f), 7f)
                && Mathf.Approximately(HeroineMotion.SlopeLeanTarget(true, 10f, 3f, 0.4f, 0.35f, 7f, 4f, true, 0f), 3.5f)
                && Mathf.Approximately(HeroineMotion.SlopeLeanTarget(true, -20f, 3f, 0.4f, 0.35f, 7f, 4f, true, 0f), -4f)
                && HeroineMotion.SlopeLeanTarget(false, 20f, 3f, 0.4f, 0.35f, 7f, 4f, true, 0f) == 0f
                && HeroineMotion.SlopeLeanTarget(true, 20f, 0.2f, 0.4f, 0.35f, 7f, 4f, true, 0f) == 0f
                && HeroineMotion.SlopeLeanTarget(true, 20f, 3f, 0.4f, 0.35f, 7f, 4f, false, 0f) == 0f
                && HeroineMotion.SlopeLeanTarget(true, 20f, 3f, 0.4f, 0.35f, 7f, 4f, true, 1f) == 0f
                && Mathf.Approximately(HeroineMotion.SlopeLeanTarget(true, 20f, 0.6f, 0.4f, 0.35f, 7f, 4f, true, 0f), 3.5f);
            rule &= grade;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.SlopeLeanEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SLOPE no heroine/lean off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float want = Mathf.Min(20f * P.SlopeLeanShare, P.SlopeLeanMaxUp), wantDown = -Mathf.Min(20f * P.SlopeLeanShare, P.SlopeLeanMaxDown);
            float hold = 3f / Mathf.Max(0.1f, P.SlopeLeanSmoothing) + 0.2f;   // three time constants: within 5 %
            float up = 0f, down = 0f, flat = 1f, guardMax = 0f; bool air = false;
            bool ignored = m.GuardIgnoreSceneForTest;
            try
            {
                m.GuardIgnoreSceneForTest = true;
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (m.GuardWeight > 0.02f && Time.time - g0 < 5f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                m.SlopeSpeedOverride = 3f;
                foreach (float g in new[] { 20f, -20f })
                {
                    m.SlopeGradeOverride = g;
                    float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                    while (Time.time - g1 < hold && Time.realtimeSinceStartup - r1 < 5f)
                    { yield return null; guardMax = Mathf.Max(guardMax, m.GuardWeight); air |= !m.Grounded; }
                    if (g > 0f) up = m.SlopeLeanDeg; else down = m.SlopeLeanDeg;
                }
                m.SlopeSpeedOverride = 0f;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < hold && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                flat = m.SlopeLeanDeg;
            }
            finally { m.SlopeGradeOverride = null; m.SlopeSpeedOverride = null; m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"up={up:0.00}/{want:0.00} down={down:0.00}/{wantDown:0.00} still={flat:0.00} guard={guardMax:0.00}";
            if (guardMax > 0.1f || air)
            {
                results.Add($"HMOTION_SLOPE on guard or in the air meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = Mathf.Abs(up - want) < want * 0.1f + 0.05f && Mathf.Abs(down - wantDown) < -wantDown * 0.1f + 0.05f && Mathf.Abs(flat) < 0.3f;
            bool ok = rule && live;
            results.Add($"HMOTION_SLOPE {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
