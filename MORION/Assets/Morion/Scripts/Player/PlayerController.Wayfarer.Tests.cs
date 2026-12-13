using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_WAYFARER self-test: rules (the traveler's tunic is road gear, the jelly vest is not; no rhythm before the
    // quiet time, half way through the build half, full after; the speed is 1 + share x bonus). Live on her
    // (pretending the tunic, the calm stepped by hand): a short walk gives no speed; a long walk gives the full bonus
    // with the test flag on and none with it off; standing still drains it; a swing ends it at once; in another body
    // gear nothing builds. No heroine or the feature off: reported, not judged.
    public static class WayfarerTests
    {
        [AddonSelfTest]
        static IEnumerator WayfarerTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsWayfarerGear(P, "traveler_tunic") && !PlayerController.IsWayfarerGear(P, "slime_jelly_vest") && !PlayerController.IsWayfarerGear(P, null);
            Object.Destroy(P);
            bool rule = PlayerController.WayfarerShare(2f, 3f, 4f) == 0f && Mathf.Abs(PlayerController.WayfarerShare(5f, 3f, 4f) - 0.5f) < 1e-4f
                        && PlayerController.WayfarerShare(20f, 3f, 4f) == 1f
                        && Mathf.Abs(PlayerController.WayfarerMul(1f, 0.12f) - 1.12f) < 1e-4f && PlayerController.WayfarerMul(0f, 0.12f) == 1f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.WayfarerEnabledForTest || ctl.WayfarerBonusForTest <= 0f)) live = "(not judged: wayfarer off)";
            else if (ctl != null)
            {
                bool shortWalk = false, full = false, flagOff = false, drained = false, broke = false, other = false;
                var v0 = new Vector3(3f, -1f, 4f);
                try
                {
                    PlayerController.TorsoOverrideForTest = "traveler_tunic";
                    PlayerController.WayfarerLiveForTest = true;
                    ctl.WayfarerClearForTest();
                    float quiet = ctl.WayfarerQuietForTest, build = ctl.WayfarerBuildForTest, bonus = ctl.WayfarerBonusForTest;
                    ctl.WayfarerStepForTest(quiet * 0.5f, true, false);
                    var vs = ctl.WayfarerVelForTest(v0);
                    shortWalk = vs == v0;
                    ctl.WayfarerStepForTest(quiet + build + 1f, true, false);
                    var vf = ctl.WayfarerVelForTest(v0);
                    full = Mathf.Abs(vf.x - v0.x * (1f + bonus)) < 1e-3f && Mathf.Abs(vf.z - v0.z * (1f + bonus)) < 1e-3f && vf.y == v0.y;
                    PlayerController.WayfarerLiveForTest = false;
                    flagOff = ctl.WayfarerVelForTest(v0) == v0 && ctl.WayfarerShareNow >= 0.999f;
                    PlayerController.WayfarerLiveForTest = true;
                    float before = ctl.WayfarerShareNow;
                    ctl.WayfarerStepForTest(build * 0.25f, false, false);
                    drained = ctl.WayfarerShareNow < before - 0.1f;
                    int breaks = ctl.WayfarerBreaks;
                    ctl.WayfarerStepForTest(0.1f, true, true);
                    broke = ctl.WayfarerShareNow == 0f && ctl.WayfarerBreaks == breaks + 1 && ctl.WayfarerVelForTest(v0) == v0;
                    PlayerController.TorsoOverrideForTest = "slime_jelly_vest";
                    ctl.WayfarerClearForTest();
                    ctl.WayfarerStepForTest(quiet + build + 1f, true, false);
                    other = ctl.WayfarerVelForTest(v0) == v0;
                }
                finally
                {
                    PlayerController.WayfarerLiveForTest = false;
                    PlayerController.TorsoOverrideForTest = null;
                    if (ctl != null) ctl.WayfarerClearForTest();
                }
                liveOk = shortWalk && full && flagOff && drained && broke && other;
                live = $"short={shortWalk} full={full} flagOff={flagOff} drained={drained} broke={broke} other={other}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_WAYFARER who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
