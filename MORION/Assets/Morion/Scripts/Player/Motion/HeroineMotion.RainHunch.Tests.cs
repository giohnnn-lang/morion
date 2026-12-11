using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class RainHunchTests
    {
        // HMOTION_RAINHUNCH: the hunch follows the wetness and gives way to her ready stance; live: with nearby
        // monsters ignored she is told it pours until the hunch is full, then that it is dry, and the hunch fades out.
        [AddonSelfTest]
        static IEnumerator RainHunchTest(List<string> results)
        {
            bool rule = Mathf.Approximately(HeroineMotion.RainHunchTarget(true, 1f, 0f), 1f) && HeroineMotion.RainHunchTarget(false, 1f, 0f) == 0f
                && Mathf.Approximately(HeroineMotion.RainHunchTarget(true, 0.5f, 0f), 0.5f) && HeroineMotion.RainHunchTarget(true, 1f, 1f) == 0f
                && HeroineMotion.RainHunchTarget(true, 0f, 0f) == 0f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.RainHunchEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_RAINHUNCH no heroine/hunch off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float rate = Mathf.Max(0.1f, m.Profile.RainHunchRate), wetW = 0f, dryW = 1f, guardMax = 0f;
            bool ignored = m.GuardIgnoreSceneForTest;
            try
            {
                // monsters near her keep her on guard, which rightly cancels the hunch: let the guard go first
                m.GuardIgnoreSceneForTest = true;
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (m.GuardWeight > 0.02f && Time.time - g0 < 5f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                m.RainWetOverride = 1f;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r1 < 5f) { yield return null; guardMax = Mathf.Max(guardMax, m.GuardWeight); }
                wetW = m.RainHunchNow;
                m.RainWetOverride = 0f;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                dryW = m.RainHunchNow;
            }
            finally { m.RainWetOverride = null; m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"wet={wetW:0.00} dry={dryW:0.00} guard={guardMax:0.00}";
            if (guardMax > 0.1f)
            {
                results.Add($"HMOTION_RAINHUNCH on guard meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = wetW > 0.85f && dryW < 0.05f;
            bool ok = rule && live;
            results.Add($"HMOTION_RAINHUNCH {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
