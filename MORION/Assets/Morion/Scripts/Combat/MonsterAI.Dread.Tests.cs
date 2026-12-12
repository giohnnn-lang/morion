using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDreadTests
    {
        // MMOTION_ULTDREAD: rules (reach is a share of the ultimate's radius, flat on the ground; cowed fully by the onset
        // share, eased). On a real creature, as if her ultimate gathered 2 m from it: it starts cowering once, crouches
        // and leans back, turns to face the point; when the gather ends it straightens up again.
        [AddonSelfTest]
        static IEnumerator MonsterDreadTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool reach = MonsterAI.DreadInReach(new Vector3(7f, 3f, 0f), Vector3.zero, 7f, 1f) && !MonsterAI.DreadInReach(new Vector3(7.1f, 0f, 0f), Vector3.zero, 7f, 1f)
                         && MonsterAI.DreadInReach(new Vector3(8f, 0f, 0f), Vector3.zero, 7f, 1.15f) && !MonsterAI.DreadInReach(Vector3.zero, Vector3.zero, 0f, 1f);
            bool amount = MonsterAI.DreadAmount(0f, 0.25f) == 0f && MonsterAI.DreadAmount(0.25f, 0.25f) == 1f && MonsterAI.DreadAmount(0.9f, 0.25f) == 1f
                          && Mathf.Abs(MonsterAI.DreadAmount(0.125f, 0.25f) - 0.5f) < 1e-4f && MonsterAI.DreadAmount(0.1f, 0f) == 1f;
            bool rules = reach && amount && M0.DreadEnabled;
            string ruleText = $"reach={reach} amount={amount}";
            Object.Destroy(M0);

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            var ult = Morion.Player.UltimateStrike.Instance;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (ult != null && ult.Now != Morion.Player.UltimateStrike.Phase.Ready) live = "ultimate running (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading || ai.Motion == null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    var M = pick.Motion;
                    int d0 = pick.Dreads;
                    try
                    {
                        // the point sits off its side, so it has to turn to face it
                        Vector3 side = rot * Quaternion.Inverse(pick.ModelRotation) * Vector3.right;
                        Vector3 center = home + side * 2f;
                        pick.DreadShareForTest = 1f;
                        pick.DreadCenterForTest = center;
                        float r0 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - r0 < 0.8f && pick.RunsForTest) yield return null;
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else
                        {
                            bool started = pick.Dreading && pick.Dreads == d0 + 1;
                            bool crouched = pick.PoseScale.y < 1f - M.DreadCrouch * 0.7f && pick.PoseTilt < -M.DreadLeanDeg * 0.7f;
                            Vector3 fwd = pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation) * Vector3.forward; fwd.y = 0f;
                            Vector3 to = center - pick.transform.position; to.y = 0f;
                            float angle = Vector3.Angle(fwd, to);
                            bool faced = angle < 25f;
                            pick.DreadCenterForTest = null;
                            r0 = Time.realtimeSinceStartup;
                            while (Time.realtimeSinceStartup - r0 < 0.5f && pick.Dreading) yield return null;
                            bool released = !pick.Dreading && pick.Dreads == d0 + 1;
                            liveOk = started && crouched && faced && released;
                            live = $"started={started} crouched={crouched}({pick.PoseScale.y:0.##}) faced={faced}({angle:0}) released={released}";
                        }
                    }
                    finally
                    {
                        pick.DreadCenterForTest = null;
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_ULTDREAD {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
