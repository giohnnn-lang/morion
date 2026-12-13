using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterLeaderFallTests
    {
        // MMOTION_LEADERFALL: rules (out of reach, dead, sturdy or switched off: nothing; a low roll runs, a high roll or a
        // busy one holds back). Live, on one real light creature and only on it: a leader falling beside it with a sure
        // roll sets it running, a failed roll holds its next bite back; then its state is put back.
        [AddonSelfTest]
        static IEnumerator MonsterLeaderFallTest(List<string> results)
        {
            var K = MonsterAI.LeaderFallKind.None;
            bool rule = MonsterAI.LeaderFallFor(true, true, false, false, 3f, 7f, 0.1f, 0.5f) == MonsterAI.LeaderFallKind.Flee
                        && MonsterAI.LeaderFallFor(true, true, false, false, 3f, 7f, 0.9f, 0.5f) == MonsterAI.LeaderFallKind.Hold
                        && MonsterAI.LeaderFallFor(true, true, false, true, 3f, 7f, 0.1f, 0.5f) == MonsterAI.LeaderFallKind.Hold
                        && MonsterAI.LeaderFallFor(true, true, false, false, 8f, 7f, 0.1f, 0.5f) == K
                        && MonsterAI.LeaderFallFor(true, true, true, false, 3f, 7f, 0.1f, 0.5f) == K
                        && MonsterAI.LeaderFallFor(true, false, false, false, 3f, 7f, 0.1f, 0.5f) == K
                        && MonsterAI.LeaderFallFor(false, true, false, false, 3f, 7f, 0.1f, 0.5f) == K;

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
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
                    float cd0 = pick.AttackCdForTest; bool rolled0 = pick.FleeRolledForTest;
                    int f0 = pick.LeaderFallFlees, h0 = pick.LeaderFallHolds, runs0 = pick.Flees;
                    Vector3 at = pick.transform.position + pick.transform.right * 2f;
                    try
                    {
                        MonsterAI.LeaderFallLiveForTest = true;
                        int n1 = MonsterAI.RoutAround(at, 7f, null, pick, 0f);
                        bool ran = n1 == 1 && pick.LeaderFallFlees == f0 + 1 && pick.Flees == runs0 + 1 && pick.Fleeing;
                        pick.FleeStopForTest();
                        pick.AttackCdSetForTest(0f);
                        int n2 = MonsterAI.RoutAround(at, 7f, null, pick, 0.999f);
                        bool held = n2 == 1 && pick.LeaderFallHolds == h0 + 1 && !pick.Fleeing && pick.AttackCdForTest >= pick.Motion.LeaderFallDelay - 0.05f;
                        int n3 = MonsterAI.RoutAround(pick.transform.position + pick.transform.right * 50f, 7f, null, pick, 0f);
                        bool far = n3 == 0;
                        liveOk = ran && held && far;
                        live = $"ran={ran} held={held}({pick.AttackCdForTest:0.00}) far={far}";
                    }
                    finally
                    {
                        MonsterAI.LeaderFallLiveForTest = false;
                        pick.FleeStopForTest();
                        pick.FleeRolledForTest = rolled0;
                        pick.AttackCdSetForTest(cd0);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_LEADERFALL rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
