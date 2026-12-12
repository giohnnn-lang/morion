using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterEnrageTests
    {
        // MMOTION_ENRAGE: rules (only the boss, only once, only at or below its health share; the roar rears up and
        // back, then settles to rest). Live on the boss (or, with no boss, on a slime or fox standing in for it):
        // made to enrage it roars (pose 12, holds still), then stays enraged with faster moves and shorter bite and
        // slam waits; the steam puffs. Its calm is put back afterwards. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterEnrageTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float h = M.EnrageHpShare;
            bool due = MonsterAI.EnrageDue(M, true, false, h) && MonsterAI.EnrageDue(M, true, false, h * 0.5f)
                       && !MonsterAI.EnrageDue(M, false, false, h * 0.5f) && !MonsterAI.EnrageDue(M, true, true, h * 0.5f)
                       && !MonsterAI.EnrageDue(M, true, false, h + 0.05f) && !MonsterAI.EnrageDue(M, true, false, 0f);
            MonsterAI.RoarPose(M, 0f, 0f, out var o0, out var s0, out var t0);
            MonsterAI.RoarPose(M, 0.4f, 0f, out _, out var sr, out var tr);
            MonsterAI.RoarPose(M, 1f, 0.37f, out var o1, out var s1, out var t1);
            bool pose = o0.magnitude < 1e-4f && Mathf.Abs(s0.y - 1f) < 1e-4f && Mathf.Abs(t0) < 1e-4f
                        && sr.y > 1f + M.EnrageRear * 0.9f && tr < -M.EnrageRearTilt * 0.9f
                        && o1.magnitude < 1e-4f && Mathf.Abs(s1.y - 1f) < 1e-3f && Mathf.Abs(t1) < 1e-3f;
            Object.Destroy(M);
            bool rules = due && pose;
            string ruleText = $"due={due} pose={pose}";

            string live = "no creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.EnrageEnabled || ai.Vanished || ai.GetComponent<Combatant>().IsDead
                        || ai.Attacking || ai.Enraged) continue;
                    bool boss = ai.GetComponent<BossPulse>() != null || ai.Data.XPReward >= 100;
                    if (pick == null || boss) pick = ai;
                    if (boss) break;
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                bool isBoss = pick.GetComponent<BossPulse>() != null || pick.Data.XPReward >= 100;
                int n0 = pick.Enrages;
                pick.ForceEnrageForTest();
                bool roaring = pick.Roaring && pick.Enraged && pick.Enrages == n0 + 1;
                bool fast = pick.EnrageSpeed > 1f && pick.EnrageAttackCd < 1f && pick.EnrageSlamCd < 1f;
                bool sawPose = false;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup, dur = pick.Motion.EnrageRoarSeconds;
                while (Time.time - g0 < dur + 0.4f && Time.realtimeSinceStartup - r0 < 5f)
                {
                    if (pick.Roaring && pick.PoseSource == 12) sawPose = true;
                    if (!pick.Roaring && Time.time - g0 > dur) break;
                    yield return null;
                }
                bool interrupted = body.IsDead || pick.Vanished;
                bool after = !pick.Roaring && pick.Enraged;
                liveOk = interrupted || (roaring && fast && sawPose && after);
                live = interrupted ? "interrupted (not judged)"
                    : $"on={(isBoss ? "boss" : pick.Data.Id)} roared={roaring} pose={sawPose} after={after} speed={pick.EnrageSpeed:0.00} biteWait={pick.EnrageAttackCd:0.00} slamWait={pick.EnrageSlamCd:0.00}";
                pick.CalmForTest();
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_ENRAGE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
