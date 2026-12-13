using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class WindBraceTests
    {
        // HMOTION_WINDBRACE: the brace follows the gust past its threshold and gives way to her ready stance; live:
        // with nearby monsters ignored she is told a full gust until the brace is full, then a calm, and it fades out.
        [AddonSelfTest]
        static IEnumerator WindBraceTest(List<string> results)
        {
            bool rule = Mathf.Approximately(HeroineMotion.WindBraceTarget(true, 1f, 0.6f, 0f), 1f) && HeroineMotion.WindBraceTarget(false, 1f, 0.6f, 0f) == 0f
                && HeroineMotion.WindBraceTarget(true, 0.6f, 0.6f, 0f) == 0f && Mathf.Abs(HeroineMotion.WindBraceTarget(true, 0.8f, 0.6f, 0f) - 0.5f) < 1e-4f
                && HeroineMotion.WindBraceTarget(true, 1f, 0.6f, 1f) == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.WindBraceEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_WINDBRACE no heroine/brace off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float rate = Mathf.Max(0.1f, m.Profile.WindBraceRate), fullW = 0f, calmW = 1f, guardMax = 0f;
            bool ignored = m.GuardIgnoreSceneForTest;
            try
            {
                m.GuardIgnoreSceneForTest = true;   // monsters near her keep her on guard, which rightly cancels the brace
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (m.GuardWeight > 0.02f && Time.time - g0 < 5f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                m.WindGustOverride = 1f;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r1 < 5f) { yield return null; guardMax = Mathf.Max(guardMax, m.GuardWeight); }
                fullW = m.WindBraceNow;
                m.WindGustOverride = 0f;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                calmW = m.WindBraceNow;
            }
            finally { m.WindGustOverride = null; m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"gust={fullW:0.00} calm={calmW:0.00} guard={guardMax:0.00}";
            if (guardMax > 0.1f)
            {
                results.Add($"HMOTION_WINDBRACE on guard meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool ok = rule && fullW > 0.85f && calmW < 0.05f;
            results.Add($"HMOTION_WINDBRACE {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
