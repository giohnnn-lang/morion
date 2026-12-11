using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookFlyTests
    {
        // HMOTION_LOOKFLY: a butterfly is lookable only when shown, close and not cooling down; she looks away after
        // LookFlyMaxSeconds; live: the gaze probe follows a butterfly she is told to watch.
        [AddonSelfTest]
        static IEnumerator LookFlyTest(List<string> results)
        {
            bool rule = HeroineMotion.FlyLookable(true, 10f, 5f, 1f, 3f, 6f) && !HeroineMotion.FlyLookable(false, 10f, 5f, 1f, 3f, 6f)
                && !HeroineMotion.FlyLookable(true, 4f, 5f, 1f, 3f, 6f) && !HeroineMotion.FlyLookable(true, 10f, 5f, 0f, 3f, 6f)
                && !HeroineMotion.FlyLookable(true, 10f, 5f, 1f, 7f, 6f)
                && HeroineMotion.FlyLookDone(12.6f, 10f, 2.5f) && !HeroineMotion.FlyLookDone(11f, 10f, 2.5f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.LookFlyEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_LOOKFLY no heroine/look off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (!m.WatchFlyForTest())
            {
                results.Add($"HMOTION_LOOKFLY no butterflies shown (live not judged) looks={m.FlyLooks} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float worst = 0f, travel = 0f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
            Vector3 start = m.FlyProbePos;
            int f0 = m.FramesApplied;
            yield return null;
            while (Time.time - g0 < 0.6f && Time.realtimeSinceStartup - r0 < 3f)
            {
                yield return null;
                if (m.WatchedFlyPos == Vector3.zero) break;   // the butterfly went away
                worst = Mathf.Max(worst, Vector3.Distance(m.FlyProbePos, m.WatchedFlyPos));
                travel = Mathf.Max(travel, Vector3.Distance(start, m.FlyProbePos));
            }
            int frames = m.FramesApplied - f0;
            if (frames < 5 || m.WatchedFlyPos == Vector3.zero)
            {
                results.Add($"HMOTION_LOOKFLY butterfly gone or no frames (live not judged) frames={frames} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = worst < 0.15f && travel > 0.02f;
            bool ok = rule && live;
            results.Add($"HMOTION_LOOKFLY probeLag={worst:0.000}m probeTravel={travel:0.00}m looks={m.FlyLooks} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
