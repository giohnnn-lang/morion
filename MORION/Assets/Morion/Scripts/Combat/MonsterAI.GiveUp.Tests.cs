using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class GiveUpTests
    {
        // MMOTION_GIVEUP: due only on the frame a calm monster stops being aware of her, and a hit cuts it; the pose starts and ends
        // at rest, stretches up while peering and squashes for the huff; live: a monster far from her gives up
        // once: it peers, huffs and returns to rest.
        [AddonSelfTest]
        static IEnumerator GiveUpTest(List<string> results)
        {
            bool rule = MonsterAI.GiveUpDue(true, false, false) && !MonsterAI.GiveUpDue(false, false, false)
                && !MonsterAI.GiveUpDue(true, true, false) && !MonsterAI.GiveUpDue(true, false, true)
                && MonsterAI.GiveUpHolds(true, false) && !MonsterAI.GiveUpHolds(true, true) && !MonsterAI.GiveUpHolds(false, false);
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            MonsterAI.GiveUpPose(M, 0f, out var o0, out var s0, out var t0);
            MonsterAI.GiveUpPose(M, 0.175f, out _, out var sp, out var tp);
            MonsterAI.GiveUpPose(M, 0.475f, out _, out var sh, out var th);
            MonsterAI.GiveUpPose(M, 1f, out var o1, out var s1, out var t1);
            bool pose = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-3f
                && sp.y > 1f + M.GiveUpPeer * 0.8f && tp < -M.GiveUpPeerTilt * 0.8f
                && sh.y < 1f - M.GiveUpHuff * 0.8f && th > M.GiveUpHuffTilt * 0.8f
                && o1.magnitude < 1e-3f && (s1 - Vector3.one).magnitude < 1e-3f && Mathf.Abs(t1) < 1e-2f;
            Object.Destroy(M);

            string live = "no calm monster far from her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.GiveUpEnabled || !ai.HasTarget || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Provoked) continue;
                    Vector3 g = ctl.transform.position - ai.transform.position; g.y = 0f;
                    if (g.magnitude > ai.Data.SightRange * Mathf.Max(1f, ai.Motion.NoticeForgetMul) + 1f) { pick = ai; break; }
                }
            if (pick != null)
            {
                int n0 = pick.GiveUps;
                pick.GiveUpNowForTest();
                float hi = 1f, lo = 1f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
                float dur = pick.Motion.GiveUpSeconds;
                while (Time.time - g0 < dur + 0.3f && Time.realtimeSinceStartup - r0 < 4f)
                {
                    hi = Mathf.Max(hi, pick.PoseScale.y); lo = Mathf.Min(lo, pick.PoseScale.y);
                    yield return null;
                }
                bool interrupted = pick.GetComponent<Combatant>().IsDead || pick.Attacking || pick.Provoked || pick.Noticing;
                int got = pick.GiveUps - n0;
                bool rest = (pick.PoseScale - Vector3.one).magnitude < 0.02f;
                liveOk = interrupted || (got == 1 && hi > 1f + pick.Motion.GiveUpPeer * 0.5f && lo < 1f - pick.Motion.GiveUpHuff * 0.5f && !pick.GivingUp && rest);
                live = interrupted ? "interrupted (not judged)" : $"{pick.Data.Id} giveUps={got} peer={hi:0.00} huff={lo:0.00} over={!pick.GivingUp} rest={rest}";
            }
            bool ok = rule && pose && liveOk;
            results.Add($"MMOTION_GIVEUP rule={rule} pose={pose} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
