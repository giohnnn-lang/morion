using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class FallenFlinchTests
    {
        // MMOTION_FALLEN: due only for a live, non-attacking monster inside the radius; the pose starts and ends at
        // rest and squashes at the jolt; live: a calm monster told a packmate fell beside it squashes once, turns
        // toward the spot and returns to rest.
        [AddonSelfTest]
        static IEnumerator FallenFlinchTest(List<string> results)
        {
            bool rule = MonsterAI.FallenFlinchDue(true, true, false, 3f, 5f) && !MonsterAI.FallenFlinchDue(false, true, false, 3f, 5f)
                && !MonsterAI.FallenFlinchDue(true, false, false, 3f, 5f) && !MonsterAI.FallenFlinchDue(true, true, true, 3f, 5f)
                && !MonsterAI.FallenFlinchDue(true, true, false, 6f, 5f);
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            MonsterAI.FallenPose(M, 0f, out var s0, out var t0);
            MonsterAI.FallenPose(M, 0.25f, out var sj, out var tj);
            MonsterAI.FallenPose(M, 1f, out var s1, out var t1);
            bool pose = (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-3f
                && sj.y < 1f - M.FallenFlinchSquash * 0.95f && tj < -M.FallenFlinchTiltDeg * 0.95f
                && (s1 - Vector3.one).magnitude < 1e-3f && Mathf.Abs(t1) < 1e-2f;
            Object.Destroy(M);

            string live = "no calm monster (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.FallenFlinchEnabled || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Provoked) continue;
                    pick = ai; break;
                }
            if (pick != null)
            {
                int n0 = pick.FallenFlinches;
                Vector3 side = pick.transform.position + pick.transform.right * 2f;
                pick.FallenFlinchForTest(side);
                float lo = 1f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
                float dur = pick.Motion.FallenFlinchSeconds;
                while (Time.time - g0 < dur + 0.3f && Time.realtimeSinceStartup - r0 < 4f)
                {
                    lo = Mathf.Min(lo, pick.PoseScale.y);
                    yield return null;
                }
                bool interrupted = pick.GetComponent<Combatant>().IsDead || pick.Attacking || pick.Provoked || pick.Noticing || pick.GivingUp;
                int got = pick.FallenFlinches - n0;
                bool rest = (pick.PoseScale - Vector3.one).magnitude < 0.02f;
                liveOk = interrupted || (got == 1 && lo < 1f - pick.Motion.FallenFlinchSquash * 0.5f && !pick.FallenFlinching && rest);
                live = interrupted ? "interrupted (not judged)" : $"{pick.Data.Id} flinches={got} squash={lo:0.00} over={!pick.FallenFlinching} rest={rest}";
            }
            bool ok = rule && pose && liveOk;
            results.Add($"MMOTION_FALLEN rule={rule} pose={pose} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
