using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargeLaunchTests
    {
        // COMBAT_CHARGELAUNCH: rule (only while the charged slash lands, only a living target). On a real creature:
        // an ordinary blade hit does not launch it; the charged slash landing does (once), and it comes down again.
        [AddonSelfTest]
        static IEnumerator ChargeLaunchTest(List<string> results)
        {
            bool rule = PlayerController.ChargeLaunchDue(true, true, true) && !PlayerController.ChargeLaunchDue(false, true, true)
                        && !PlayerController.ChargeLaunchDue(true, false, true) && !PlayerController.ChargeLaunchDue(true, true, false);

            string live = "no creature (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl == null || P == null || !P.ChargeLaunchEnabled) live = "(not judged)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading || ai.Motion == null || !ai.Motion.LaunchEnabled) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    var c = pick.GetComponent<Combatant>();
                    try
                    {
                        pick.ClearLaunchForTest();
                        int l0 = pick.Launches, cl0 = ctl.ChargeLaunched;
                        ctl.BladeLandedForTest(c);
                        bool plainStays = pick.Launches == l0 && !pick.Launching;
                        ctl.ChargeLandForTest(c);
                        bool up = pick.Launching && pick.Launches == l0 + 1 && ctl.ChargeLaunched == cl0 + 1;
                        float span = MonsterAI.LaunchSeconds(pick.Motion) + 0.4f;
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (pick.Launching && Time.time - g0 < span && Time.realtimeSinceStartup - r0 < span + 3f && pick.RunsForTest) yield return null;
                        bool down = !pick.Launching;
                        liveOk = plainStays && up && down;
                        live = $"plainStays={plainStays} up={up} down={down}";
                    }
                    finally
                    {
                        pick.ClearLaunchForTest();
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_CHARGELAUNCH rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
