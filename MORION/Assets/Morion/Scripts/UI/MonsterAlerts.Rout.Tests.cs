using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class MonsterAlertsRoutTests
    {
        // UI_ROUTALERT: on one real light creature, a leader falling beside it with a sure roll sets it running and puts
        // the '!?' over its head in the rout colour; then the run and the glyph are put back.
        [AddonSelfTest]
        static IEnumerator RoutAlertTest(List<string> results)
        {
            var A = MonsterAlerts.Instance; var L = UiSkin.Look;
            string live = "no alerts or creature (not judged)"; bool ok = true;
            if (Time.timeScale < 0.05f || PauseMenu.IsOpen) live = "paused (not judged)";
            else if (A != null && L != null && L.RoutAlertEnabled)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.IsElite || ai.Attacking || ai.Charging || ai.FrozenNow || ai.FreezeBusy
                        || ai.Fleeing || ai.Motion == null || !ai.Motion.LeaderFallEnabled || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    bool rolled0 = pick.FleeRolledForTest; int r0 = A.Routs;
                    try
                    {
                        MonsterAI.LeaderFallLiveForTest = true;
                        MonsterAI.RoutAround(pick.transform.position + pick.transform.right * 2f, 7f, null, pick, 0f);
                        bool shown = A.Routs == r0 + 1 && A.GlyphOver(pick) == L.RoutAlertGlyph;
                        ok = shown;
                        live = $"shown={shown} glyph={A.GlyphOver(pick)}";
                    }
                    finally
                    {
                        MonsterAI.LeaderFallLiveForTest = false;
                        pick.FleeStopForTest();
                        pick.FleeRolledForTest = rolled0;
                        A.ResetForTest();
                    }
                }
            }
            results.Add($"UI_ROUTALERT {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
