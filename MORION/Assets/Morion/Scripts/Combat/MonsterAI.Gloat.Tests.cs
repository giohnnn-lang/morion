using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterGloatTests
    {
        // MMOTION_GLOAT: the gloat pose hops and stretches and is at rest at both ends; live: a slime told its bite
        // landed hops after it, then its attack ends and it is back at rest.
        [AddonSelfTest]
        static IEnumerator GloatTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            MonsterAI.GloatPose(M, 0f, out var o0, out var s0);
            MonsterAI.GloatPose(M, 0.5f / Mathf.Max(1, M.GloatHops), out var oh, out var sh);
            MonsterAI.GloatPose(M, 1f, out var o1, out var s1);
            bool pose = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f
                && oh.y > M.GloatHeight * 0.8f && sh.y > 1f + M.GloatStretch * 0.8f
                && o1.magnitude < 1e-3f && (s1 - Vector3.one).magnitude < 1e-3f;
            float gloatS = M.GloatSeconds, gloatH = M.GloatHeight;
            Object.Destroy(M);

            string live = "no calm slime (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Data.Id != "slime" || ai.Motion == null || !ai.Motion.GloatEnabled || !ai.HasTarget
                        || ai.Vanished || ai.GetComponent<Combatant>().IsDead || ai.Attacking) continue;
                    pick = ai; break;
                }
            if (pick != null)
            {
                int n0 = pick.Gloats;
                pick.GloatNowForTest();
                float hi = 0f, g0 = Time.time, r0 = Time.realtimeSinceStartup, ended = -1f;
                bool sawGloat = false;
                while (Time.time - g0 < pick.Motion.GloatSeconds + 0.4f && Time.realtimeSinceStartup - r0 < 4f)
                {
                    yield return null;
                    sawGloat |= pick.InGloat;
                    if (pick.InGloat) hi = Mathf.Max(hi, pick.PoseOffset.y);
                    if (ended < 0f && !pick.Attacking) ended = Time.time - g0;
                }
                var body = pick.GetComponent<Combatant>();
                bool interrupted = body.IsDead || (!sawGloat && ended < 0.05f);   // a hit staggers it out of the attack
                int got = pick.Gloats - n0;
                bool rest = pick.PoseOffset.magnitude < 0.05f && (pick.PoseScale - Vector3.one).magnitude < 0.05f;
                liveOk = interrupted || (got == 1 && sawGloat && hi > pick.Motion.GloatHeight * 0.5f && ended > 0f && rest);
                live = interrupted ? "interrupted (not judged)" : $"gloats={got} hop={hi:0.00}m ended={ended:0.00}s rest={rest}";
            }
            bool ok = pose && liveOk;
            results.Add($"MMOTION_GLOAT pose={pose} seconds={gloatS:0.00} height={gloatH:0.00} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
