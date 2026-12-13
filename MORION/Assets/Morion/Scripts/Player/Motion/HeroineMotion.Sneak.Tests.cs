using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class SneakTests
    {
        // HMOTION_SNEAK: behind an unaware creature within range counts, in front of it, off to its side or too far
        // does not; the creep weight is full only when near and off in her ready stance. Live: with real monsters
        // ignored she is told she is behind one until the creep is full (her hips drop), then that she is not, and it
        // fades out.
        [AddonSelfTest]
        static IEnumerator SneakTest(List<string> results)
        {
            Vector3 it = Vector3.zero, f = Vector3.forward;
            bool where = HeroineMotion.BehindUnaware(new Vector3(0f, 0f, -2f), it, f, 4.5f, 70f) && !HeroineMotion.BehindUnaware(new Vector3(0f, 0f, 2f), it, f, 4.5f, 70f)
                         && !HeroineMotion.BehindUnaware(new Vector3(3f, 0f, 0f), it, f, 4.5f, 70f) && !HeroineMotion.BehindUnaware(new Vector3(0f, 0f, -6f), it, f, 4.5f, 70f);
            bool weight = HeroineMotion.SneakTarget(true, true, 0f) == 1f && HeroineMotion.SneakTarget(true, false, 0f) == 0f
                          && HeroineMotion.SneakTarget(false, true, 0f) == 0f && HeroineMotion.SneakTarget(true, true, 1f) == 0f;
            bool rule = where && weight;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.SneakEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_SNEAK no heroine/sneak off or time paused (live skipped) where={where} weight={weight} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float rate = Mathf.Max(0.1f, m.Profile.SneakRate), inW = 0f, outW = 1f, drop = 0f, guardMax = 0f;
            bool ignored = m.GuardIgnoreSceneForTest;
            try
            {
                m.GuardIgnoreSceneForTest = true;
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (m.GuardWeight > 0.02f && Time.time - g0 < 5f && Time.realtimeSinceStartup - r0 < 8f) yield return null;
                m.SneakNearOverride = true;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r1 < 5f) { yield return null; guardMax = Mathf.Max(guardMax, m.GuardWeight); drop = Mathf.Max(drop, m.SneakDrop); }
                inW = m.SneakNow;
                m.SneakNearOverride = false;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < 1f / rate + 0.3f && Time.realtimeSinceStartup - r2 < 5f) yield return null;
                outW = m.SneakNow;
            }
            finally { m.SneakNearOverride = null; m.GuardIgnoreSceneForTest = ignored; }
            string vals = $"in={inW:0.00} out={outW:0.00} drop={drop:0.000} guard={guardMax:0.00}";
            if (guardMax > 0.1f)
            {
                results.Add($"HMOTION_SNEAK on guard meanwhile (live not judged) {vals} where={where} weight={weight} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool dropped = m.Profile.SneakDrop <= 0f || drop > 0f || m.FootIKWeight < 0.05f;   // no foot IK: the hips rightly stay
            bool ok = rule && inW > 0.85f && outW < 0.05f && dropped;
            results.Add($"HMOTION_SNEAK {vals} where={where} weight={weight} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
