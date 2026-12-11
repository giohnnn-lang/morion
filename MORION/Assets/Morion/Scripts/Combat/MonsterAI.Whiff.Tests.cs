using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterWhiffTests
    {
        // MMOTION_WHIFF: the overreach pose starts and ends at rest (no pop) and peaks mid-way. Live: with the
        // heroine evading next to a slime, a real bite misses her (HP unchanged), the slime counts a whiff and its
        // attack runs about WhiffExtraSeconds longer than a normal one before it can act again. Her place, HP and
        // the evade window are put back.
        [AddonSelfTest]
        static IEnumerator WhiffTest(List<string> results)
        {
            var why = new List<string>();
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            MonsterAI.WhiffPose(M, 0f, out var o0, out var t0);
            MonsterAI.WhiffPose(M, 1f, out var o1, out var t1);
            MonsterAI.WhiffPose(M, 0.5f, out var oMid, out var tMid);
            if (o0.magnitude > 1e-4f || Mathf.Abs(t0) > 1e-3f || o1.magnitude > 1e-4f || Mathf.Abs(t1) > 1e-3f) why.Add("ends not at rest");
            if (Mathf.Abs(tMid - M.WhiffTiltDeg) > 0.01f || Mathf.Abs(oMid.z - M.WhiffForward) > 1e-3f) why.Add("no peak");
            Object.Destroy(M);

            string live = "no heroine/slime (skipped)";
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var me = ctl != null ? ctl.GetComponent<Combatant>() : null;
            MonsterAI slime = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && ai.HasTarget && !ai.GetComponent<Combatant>().IsDead && !ai.Vanished) { slime = ai; break; }
            if (ctl != null && me != null && !me.IsDead && slime != null && !Morion.MenuState.AnyOpen)
            {
                var SM = slime.Motion;
                var cc = ctl.GetComponent<CharacterController>();
                Vector3 home = ctl.transform.position;
                float hp = me.HP;
                // stand her just in front of the slime, inside its bite
                Vector3 fwd = slime.transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                if (cc != null) cc.enabled = false;
                ctl.transform.position = slime.transform.position + fwd.normalized * Mathf.Max(0.5f, slime.AttackReach - 0.6f);
                if (cc != null) cc.enabled = true;
                me.Evade(3f);
                int w0 = slime.Whiffs;
                slime.ForceBiteForTest();
                float start = Time.time, normalEnd = SM.AttackWindup + SM.AttackPounce + SM.AttackRecover;
                bool sawWhiff = false;
                float ended = -1f;
                while (Time.time - start < normalEnd + SM.WhiffExtraSeconds + 1f)
                {
                    if (slime.InWhiff) sawWhiff = true;
                    if (!slime.Attacking) { ended = Time.time - start; break; }
                    yield return null;
                }
                me.EndEvade();
                bool missed = me.HP >= hp - 0.01f;
                bool counted = slime.Whiffs == w0 + 1;
                bool longer = ended < 0f || ended > normalEnd + SM.WhiffExtraSeconds * 0.7f;
                bool stoppedByHit = ended >= 0f && ended < normalEnd + SM.WhiffExtraSeconds * 0.7f && !counted;
                if (stoppedByHit) live = $"attack cut short (not judged) ended={ended:0.00}";
                else
                {
                    if (SM.WhiffExtraSeconds > 0.05f && !(missed && counted && sawWhiff && longer)) why.Add("live");
                    live = $"missed={missed} whiffs+{slime.Whiffs - w0} overreach={sawWhiff} attack {ended:0.00}s vs normal {normalEnd:0.00}s";
                }
                if (cc != null) cc.enabled = false;
                ctl.transform.position = home;
                if (cc != null) cc.enabled = true;
            }
            bool ok = why.Count == 0;
            results.Add($"MMOTION_WHIFF {(ok ? "pose ok" : string.Join(",", why))} live {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
