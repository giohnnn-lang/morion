using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LookAroundTests
    {
        // MMOTION_LOOKAROUND: each look turns between the min and max angle, left or right; live: a calm monster
        // far from her, made to rest where it stands, turns to look somewhere else at least once.
        [AddonSelfTest]
        static IEnumerator LookAroundTest(List<string> results)
        {
            bool rule = Mathf.Approximately(MonsterAI.LookAroundTurn(0f, 0f, 30f, 80f), -30f)
                && Mathf.Approximately(MonsterAI.LookAroundTurn(1f, 1f, 30f, 80f), 80f)
                && Mathf.Approximately(MonsterAI.LookAroundTurn(0.5f, 0.7f, 30f, 80f), 55f);

            string live = "no calm monster far from her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.LookAroundEnabled || ai.Vanished || ai.GetComponent<Combatant>().IsDead
                        || ai.Attacking || ai.Provoked || ai.Noticing || ai.GivingUp) continue;
                    Vector3 g = ctl.transform.position - ai.transform.position; g.y = 0f;
                    if (g.magnitude > ai.Data.SightRange * Mathf.Max(1f, ai.Motion.NoticeForgetMul) + 1f) { pick = ai; break; }
                }
            if (pick != null)
            {
                int n0 = pick.LookArounds;
                float wait = pick.Motion.LookAroundEveryMax + 1f;
                pick.RestHereForTest(wait + 1f);
                Quaternion q0 = pick.transform.rotation;   // whatever the mesh's own axes, only its yaw changes here
                float maxTurn = 0f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < wait && Time.realtimeSinceStartup - r0 < 6f)
                {
                    maxTurn = Mathf.Max(maxTurn, Quaternion.Angle(q0, pick.transform.rotation));
                    yield return null;
                }
                bool interrupted = pick.GetComponent<Combatant>().IsDead || pick.Attacking || pick.Provoked || pick.Noticing;
                int got = pick.LookArounds - n0;
                liveOk = interrupted || (got >= 1 && maxTurn > pick.Motion.LookAroundMinDeg * 0.5f);
                live = interrupted ? "interrupted (not judged)" : $"{pick.Data.Id} looks={got} turned={maxTurn:0}deg";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_LOOKAROUND rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
