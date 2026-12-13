using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterBarrierRebuffTests
    {
        // COMBAT_BARRIERREBUFF: rules (only on her, only when the shell took the bite and held; heavy ones get a share of
        // the slide). Live, on one real light creature: thrown back from her it slides away and reels; then its slide,
        // stagger and place are put back.
        [AddonSelfTest]
        static IEnumerator MonsterBarrierRebuffTest(List<string> results)
        {
            bool rule = MonsterAI.RebuffDue(true, true, true, false) && !MonsterAI.RebuffDue(true, true, true, true)
                        && !MonsterAI.RebuffDue(true, true, false, false) && !MonsterAI.RebuffDue(true, false, true, false)
                        && !MonsterAI.RebuffDue(false, true, true, false)
                        && Mathf.Abs(MonsterAI.RebuffSpeed(8f, false, 0.25f) - 8f) < 1e-4f && Mathf.Abs(MonsterAI.RebuffSpeed(8f, true, 0.25f) - 2f) < 1e-4f;

            string live = "no creature (not judged)"; bool liveOk = true;
            var F = MonsterAI.Feel;
            var her = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (F != null && her != null && F.BarrierRebuffSpeed > 0.5f)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.Motion == null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var body = pick.GetComponent<Combatant>();
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    int r0 = pick.Rebuffs;
                    try
                    {
                        MonsterAI.BarrierRebuffLiveForTest = true;
                        Vector3 from = home - pick.transform.forward * 1.5f;
                        pick.RebuffFrom(from, F);
                        Vector3 away = home - from; away.y = 0f; away.Normalize();
                        float push = body != null ? Vector3.Dot(body.KnockVelocity, away) : 0f;
                        bool thrown = pick.Rebuffs == r0 + 1 && push > F.BarrierRebuffSpeed * 0.5f;
                        bool reeled = F.BarrierRebuffStagger <= 0f || pick.Staggered;
                        liveOk = thrown && reeled;
                        live = $"thrown={thrown}({push:0.0}) reeled={reeled}";
                    }
                    finally
                    {
                        MonsterAI.BarrierRebuffLiveForTest = false;
                        if (body != null) body.Shove(Vector3.zero);
                        pick.StaggerClearForTest();
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_BARRIERREBUFF rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
