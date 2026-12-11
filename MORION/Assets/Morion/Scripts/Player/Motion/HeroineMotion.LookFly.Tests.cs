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
            // The probe is moved after the butterflies each frame, so when the test looks (after Update) it should sit
            // exactly where that butterfly was last frame. Comparing with its position now would count a fast,
            // fleeing butterfly's one-frame step as lag.
            // Only frames where her motion ran exactly once since the last look are judged (a skipped LateUpdate leaves
            // the probe where it was). A butterfly resting on a flower does not move, so the probe need not either.
            float worst = 0f, travel = 0f, flyTravel = 0f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
            Vector3 start = m.FlyProbePos;
            int f0 = m.FramesApplied, judged = 0;
            yield return null;
            var fly = m.WatchedFly;
            Vector3 prev = m.WatchedFlyPos, flyStart = prev;
            int lastApplied = m.FramesApplied;
            var hb = ctl.GetComponent<Morion.Combat.Combatant>();
            while (Time.time - g0 < 0.6f && Time.realtimeSinceStartup - r0 < 3f)
            {
                yield return null;
                if (m.WatchedFly == null) break;   // the butterfly went away or she looked away
                bool ranOnce = m.FramesApplied == lastApplied + 1 && (hb == null || !hb.IsDead);
                lastApplied = m.FramesApplied;
                if (m.WatchedFly == fly && ranOnce) { worst = Mathf.Max(worst, Vector3.Distance(m.FlyProbePos, prev)); judged++; }
                if (m.WatchedFly != fly) flyStart = m.WatchedFlyPos;
                fly = m.WatchedFly; prev = m.WatchedFlyPos;
                travel = Mathf.Max(travel, Vector3.Distance(start, m.FlyProbePos));
                flyTravel = Mathf.Max(flyTravel, Vector3.Distance(flyStart, prev));
            }
            int frames = m.FramesApplied - f0;
            if (frames < 5 || judged < 5 || m.WatchedFly == null)
            {
                results.Add($"HMOTION_LOOKFLY butterfly gone or no frames (live not judged) frames={frames} judged={judged} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = worst < 0.02f && (travel > 0.02f || flyTravel < 0.05f);
            bool ok = rule && live;
            results.Add($"HMOTION_LOOKFLY probeLag={worst:0.000}m probeTravel={travel:0.00}m flyTravel={flyTravel:0.00}m judged={judged} looks={m.FlyLooks} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
