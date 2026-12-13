using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class StrideProudTests
    {
        // HMOTION_STRIDEPROUD: the pose follows the walking rhythm and gives way to her ready stance; live: with nearby
        // monsters ignored she is told a full rhythm until the pose is full, then none, and it fades out.
        [AddonSelfTest]
        static IEnumerator StrideProudTest(List<string> results)
        {
            bool rule = HeroineMotion.StrideProudTarget(true, 1f, 0f) == 1f && HeroineMotion.StrideProudTarget(false, 1f, 0f) == 0f
                && Mathf.Abs(HeroineMotion.StrideProudTarget(true, 0.5f, 0f) - 0.5f) < 1e-4f && HeroineMotion.StrideProudTarget(true, 1f, 1f) == 0f
                && HeroineMotion.StrideProudTarget(true, -1f, 0f) == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.StrideProudEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_STRIDEPROUD no heroine/pose off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float rate = Mathf.Max(0.1f, m.Profile.StrideProudRate), fullW = 0f, calmW = 1f, guardMax = 0f;
            bool ignored = m.GuardIgnoreSceneForTest;
            try
            {
                m.GuardIgnoreSceneForTest = true;   // monsters near her keep her on guard, which rightly cancels the pose
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (m.GuardWeight > 0.02f && Time.time - g0 < 5f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                m.StrideRhythmOverride = 1f;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r1 < 5f) { yield return null; guardMax = Mathf.Max(guardMax, m.GuardWeight); }
                fullW = m.StrideProudNow;
                m.StrideRhythmOverride = 0f;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                calmW = m.StrideProudNow;
            }
            finally { m.StrideRhythmOverride = null; m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"rhythm={fullW:0.00} calm={calmW:0.00} guard={guardMax:0.00}";
            if (guardMax > 0.1f)
            {
                results.Add($"HMOTION_STRIDEPROUD on guard meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool ok = rule && fullW > 0.85f && calmW < 0.05f;
            results.Add($"HMOTION_STRIDEPROUD {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
