using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterSlamTests
    {
        // COMBAT_BOSSSLAM: rules (only the boss, only from mid range while chasing and off cooldown; the landing
        // spot is her spot but never farther than the longest jump; the squat squashes, the jump arcs up and comes
        // back to the ground, the splat recovers to rest). Live on the scene boss (or a slime or fox when no boss is around) with her 5 m in front:
        // (1) she is dodging: it squats (landing circle shown and filling), leaps above its own height, lands next
        // to her spot (jelly splat counted), sits splatted; it missed and she lost no HP. (2) not dodging: the
        // landing hurts her. Her place and HP and its place are put back; skipped when neither is around.
        [AddonSelfTest]
        static IEnumerator BossSlamTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            bool gate = MonsterAI.WantSlam(M, true, 5f, true, 0f)
                        && !MonsterAI.WantSlam(M, false, 5f, true, 0f)
                        && !MonsterAI.WantSlam(M, true, 1f, true, 0f)
                        && !MonsterAI.WantSlam(M, true, 15f, true, 0f)
                        && !MonsterAI.WantSlam(M, true, 5f, false, 0f)
                        && !MonsterAI.WantSlam(M, true, 5f, true, 2f);
            Vector3 near = MonsterAI.SlamTarget(Vector3.zero, new Vector3(3f, 0f, 4f), 9f);
            Vector3 far = MonsterAI.SlamTarget(Vector3.zero, new Vector3(0f, 0f, 20f), 9f);
            bool reach = (near - new Vector3(3f, 0f, 4f)).magnitude < 1e-3f && Mathf.Abs(far.z - 9f) < 1e-3f && Mathf.Abs(far.x) < 1e-3f;
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Crouch, 0f, 0f, out _, out var c0, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Crouch, 1f, 0f, out _, out var c1, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Air, 0f, 0f, out var a0, out _, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Air, 0.5f, 0f, out var aMid, out _, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Air, 1f, 0f, out var a1, out _, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Stuck, 0f, 0f, out _, out var s0, out _);
            MonsterAI.SlamPose(M, MonsterAI.SlamPhase.Stuck, 1f, 0.5f, out _, out var s1, out _);
            bool pose = (c0 - Vector3.one).magnitude < 0.03f && c1.y < 0.8f && c1.x > 1.1f
                        && a0.magnitude < 1e-3f && Mathf.Abs(aMid.y - M.SlamHeight) < 0.01f && a1.magnitude < 1e-3f
                        && s0.y < 0.8f && (s1 - Vector3.one).magnitude < 1e-3f;
            Object.Destroy(M);
            bool rules = gate && reach && pose;
            string ruleText = $"gate={gate} reach={reach} pose={pose}";

            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var me = ctl != null ? ctl.GetComponent<Combatant>() : null;
            MonsterAI pick = null;
            foreach (var bp in Object.FindObjectsByType<BossPulse>(FindObjectsSortMode.None))
            {
                var ai = bp.GetComponent<MonsterAI>();
                var b = bp.GetComponent<Combatant>();
                if (ai == null || b == null || b.IsDead || !bp.isActiveAndEnabled || !ai.isActiveAndEnabled) continue;
                if (!ai.HasTarget || ai.Vanished || ai.Attacking || ai.Noticing || ai.GivingUp || !ai.Motion.SlamEnabled) continue;
                pick = ai; break;
            }
            // The automated scene may have no live boss within reach: the move itself works on any creature (only
            // choosing it is boss-only), so run it on a slime or fox then.
            string on = pick != null ? "boss" : "none";
            if (pick == null)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (!ai.HasTarget || b == null || b.IsDead || ai.Vanished || ai.Attacking || ai.Noticing || ai.GivingUp) continue;
                    pick = ai; on = ai.Data.Id; break;
                }
            if (ctl == null || me == null || me.IsDead || pick == null || Morion.MenuState.AnyOpen)
            {
                results.Add($"COMBAT_BOSSSLAM {ruleText} (live skipped: no heroine/creature) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            var cc = ctl.GetComponent<CharacterController>();
            var mcc = pick.GetComponent<CharacterController>();
            var mBody = pick.GetComponent<Combatant>();
            Vector3 herHome = ctl.transform.position, itHome = pick.transform.position;
            float hp0 = me.HP;
            string miss = "", hit = "";
            bool missOk = false, hitOk = false, interfered = false;
            try
            {
                var one = RunOne(pick, ctl, cc, me, true, r => miss = r, ok => missOk = ok, bad => interfered |= bad);
                while (one.MoveNext()) yield return one.Current;
                if (!interfered)
                {
                    if (me.HP < me.MaxHP) me.Heal(me.MaxHP - me.HP);   // the landing hits hard: never let the test fell her
                    var two = RunOne(pick, ctl, cc, me, false, r => hit = r, ok => hitOk = ok, bad => interfered |= bad);
                    while (two.MoveNext()) yield return two.Current;
                }
            }
            finally
            {
                me.EndEvade();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = herHome;
                if (cc != null) cc.enabled = true;
                if (me.HP < hp0 && !me.IsDead) me.Heal(hp0 - me.HP);
                if (pick != null && !mBody.IsDead)
                {
                    if (mcc != null) mcc.enabled = false;
                    pick.transform.position = itHome;
                    if (mcc != null) mcc.enabled = true;
                }
            }
            if (interfered)
            {
                results.Add($"COMBAT_BOSSSLAM {ruleText} on={on} miss[{miss}] hit[{hit}] (live not judged: interrupted) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            bool all = rules && missOk && hitOk;
            results.Add($"COMBAT_BOSSSLAM {ruleText} on={on} miss[{miss}] hit[{hit}] {(all ? "PASS" : "FAIL")}");
        }

        static IEnumerator RunOne(MonsterAI pick, Morion.Player.PlayerController ctl, CharacterController cc, Combatant me, bool evade,
            System.Action<string> report, System.Action<bool> okOut, System.Action<bool> badOut)
        {
            var mBody = pick.GetComponent<Combatant>();
            var pulse = pick.GetComponent<BossPulse>();
            Vector3 fwd = (pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation)) * Vector3.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            if (cc != null) cc.enabled = false;
            ctl.transform.position = pick.transform.position + fwd * 5f;
            if (cc != null) cc.enabled = true;
            if (evade) me.Evade(8f); else me.EndEvade();
            yield return null;
            float hp = me.HP;
            int misses = pick.SlamMisses, hits = pick.SlamHits, landings = pulse != null ? pulse.SlamLandings : 0;
            Vector3 start = pick.transform.position, her = ctl.transform.position;
            if (!pick.ForceSlamForTest()) { badOut(true); report("no start"); yield break; }
            bool crouch = false, mark = false, air = false, stuck = false;
            float markFill = 0f, peak = 0f, t0 = Time.time;
            while (pick.SlamNow != MonsterAI.SlamPhase.None && Time.time - t0 < 6f)
            {
                if (mBody.IsDead || pick.Vanished) { badOut(true); break; }
                switch (pick.SlamNow)
                {
                    case MonsterAI.SlamPhase.Crouch: crouch = true; break;
                    case MonsterAI.SlamPhase.Air: air = true; peak = Mathf.Max(peak, pick.transform.position.y - start.y); break;
                    case MonsterAI.SlamPhase.Stuck: stuck = true; break;
                }
                foreach (var m in Object.FindObjectsByType<SlamMark>(FindObjectsInactive.Exclude))
                    if (m.Visible && pick.SlamNow != MonsterAI.SlamPhase.Stuck) { mark = true; markFill = Mathf.Max(markFill, m.FillShown); }
                yield return null;
            }
            bool ended = pick.SlamNow == MonsterAI.SlamPhase.None;
            bool cut = ended && !(crouch && air && stuck);   // a staggering hit during the squat cancels it: not judged
            if (cut) badOut(true);
            Vector3 gap = pick.transform.position - her; gap.y = 0f;
            bool landedNear = gap.magnitude < 1.5f;
            bool high = peak > pick.Motion.SlamHeight * 0.8f;
            bool splat = pulse == null || pulse.SlamLandings == landings + 1;
            string common = $"crouch={crouch} mark={mark}({markFill:0.00}) peak={peak:0.0}m near={landedNear}({gap.magnitude:0.0}m) splat={splat} stuck={stuck} ended={ended}";
            if (evade)
            {
                bool missed = pick.SlamMisses == misses + 1 && pick.SlamHits == hits && me.HP >= hp - 0.01f;
                okOut(crouch && mark && markFill > 0.8f && air && high && landedNear && splat && stuck && ended && missed);
                report($"{common} missed={missed}");
            }
            else
            {
                bool hurt = me.HP < hp - 0.01f && pick.SlamHits == hits + 1;
                okOut(air && stuck && ended && hurt);
                report($"hurt={hurt}({hp - me.HP:0.0}) stuck={stuck} ended={ended}");
            }
        }
    }
}
