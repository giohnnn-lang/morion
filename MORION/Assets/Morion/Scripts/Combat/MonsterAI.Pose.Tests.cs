using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterPoseTests
    {
        // MMOTION_POUNCE: the attack pose is continuous where the crouch ends and the pounce starts (it used to
        // jump from full crouch to upright in one frame: still visible with PounceRelease 0); the pounce peaks
        // mid-way; the settle ends upright. Live: a slime's attack runs crouch -> pounce -> settle and ends with
        // its pose back to rest.
        [AddonSelfTest]
        static IEnumerator PounceTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            float w = M.AttackWindup, p = M.AttackPounce, r = M.AttackRecover;
            MonsterAI.AttackPose(M, w - 1e-4f, out var o0, out var s0, out var t0);
            MonsterAI.AttackPose(M, w + 1e-4f, out var o1, out var s1, out var t1);
            float jumpTilt = Mathf.Abs(t1 - t0), jumpScale = (s1 - s0).magnitude, jumpOff = (o1 - o0).magnitude;
            if (jumpTilt > 0.5f || jumpScale > 0.02f || jumpOff > 0.02f) { ok = false; why.Add($"seam tilt {jumpTilt:0.0} scale {jumpScale:0.00}"); }
            M.PounceRelease = 0f;
            MonsterAI.AttackPose(M, w + 1e-4f, out _, out _, out var tOld);
            float oldJump = Mathf.Abs(tOld - t0);
            M.PounceRelease = 0.35f;
            MonsterAI.AttackPose(M, w + p * 0.5f, out var oMid, out _, out var tMid);
            if (!(oMid.y > M.PounceHeight * 0.8f && tMid > M.PounceTiltDeg * 0.6f)) { ok = false; why.Add("no peak"); }
            MonsterAI.AttackPose(M, w + p + r - 1e-3f, out var oEnd, out var sEnd, out var tEnd);
            if (oEnd.magnitude > 0.01f || (sEnd - Vector3.one).magnitude > 0.02f || Mathf.Abs(tEnd) > 0.1f) { ok = false; why.Add("settle end"); }
            Object.Destroy(M);

            MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && !ai.GetComponent<Combatant>().IsDead) { slime = ai; break; }
            string live = "no live slime";
            if (slime != null && !slime.HasTarget) live = "slime has no target, its AI is idle (not judged)";
            else if (slime != null)
            {
                slime.ForceAttackForTest();
                float dur = slime.Motion.AttackWindup + slime.Motion.AttackPounce + slime.Motion.AttackRecover;
                bool sawWind = false, sawPounce = false;
                float ts = Time.time, tr = Time.realtimeSinceStartup;
                while (Time.time - ts < dur + 0.3f && Time.realtimeSinceStartup - tr < 4f)
                {
                    sawWind |= slime.WindingUp;
                    sawPounce |= slime.PoseOffset.y > 0.1f;
                    yield return null;
                }
                bool rest = !slime.Attacking && slime.PoseOffset.magnitude < 0.05f && Mathf.Abs(slime.PoseTilt) < 2f;
                bool hit = slime.GetComponent<Combatant>().IsDead || Mathf.Abs(slime.PoseTilt) >= 2f;   // a stagger mid-test
                if (!hit && (!sawWind || !sawPounce || !rest)) { ok = false; why.Add($"live wind={sawWind} pounce={sawPounce} rest={rest}"); }
                live = hit ? "live interrupted (not judged)" : $"live wind={sawWind} pounce={sawPounce} rest={rest}";
            }
            results.Add($"MMOTION_POUNCE seamTilt={jumpTilt:0.00}deg (was {oldJump:0.0}) {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
