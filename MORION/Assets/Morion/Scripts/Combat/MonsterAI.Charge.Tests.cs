using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterChargeTests
    {
        // COMBAT_CHARGE: rules (only from mid range while chasing, not on cooldown, one at a time, not the boss
        // unless its profile says so; the wind-up crouches back, the run leans in, the dizzy wobble starts and ends
        // at rest). Live on a slime or fox with the heroine 5 m in front: (1) she is evading: it paws (lane shown,
        // filling), runs, skids and stands dizzy; it missed and she lost no HP. (2) not evading: the run hits her
        // (HP down, a hit counted) and it only recovers briefly. Her place and HP and its place are put back.
        // Another creature hurting her during a run (counted from AnyDamaged against the charge's own hits), or her
        // being shoved off her mark before the run reaches her, is interference: not judged.
        [AddonSelfTest]
        static IEnumerator ChargeTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            bool gate = MonsterAI.WantCharge(M, 5f, true, 0f, 0, false)
                        && !MonsterAI.WantCharge(M, 2f, true, 0f, 0, false)
                        && !MonsterAI.WantCharge(M, 12f, true, 0f, 0, false)
                        && !MonsterAI.WantCharge(M, 5f, false, 0f, 0, false)
                        && !MonsterAI.WantCharge(M, 5f, true, 1f, 0, false)
                        && !MonsterAI.WantCharge(M, 5f, true, 0f, 1, false)
                        && !MonsterAI.WantCharge(M, 5f, true, 0f, 0, true);
            MonsterAI.ChargePose(M, MonsterAI.ChargePhase.Wind, 0f, 0f, 1f, out var w0, out var ws0, out var wt0);
            MonsterAI.ChargePose(M, MonsterAI.ChargePhase.Wind, 1f, 0f, 1f, out var w1, out _, out var wt1);
            MonsterAI.ChargePose(M, MonsterAI.ChargePhase.Run, 0f, 0.5f, 1f, out _, out _, out var rt);
            MonsterAI.ChargePose(M, MonsterAI.ChargePhase.Dizzy, 0f, 0f, 1f, out _, out _, out var dt0);
            MonsterAI.ChargePose(M, MonsterAI.ChargePhase.Dizzy, 1f, 0.37f, 1f, out _, out _, out var dt1);
            bool pose = w0.magnitude < 1e-4f && (ws0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(wt0) < 1e-3f
                        && w1.z < 0f && wt1 < 0f && Mathf.Abs(rt - M.ChargeLeanDeg) < 0.01f
                        && Mathf.Abs(dt0) < 1e-3f && Mathf.Abs(dt1) < 0.05f;
            Object.Destroy(M);
            bool rules = gate && pose;
            string ruleText = $"gate={gate} pose={pose}";

            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var me = ctl != null ? ctl.GetComponent<Combatant>() : null;
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (!ai.HasTarget || b == null || b.IsDead || ai.Vanished || ai.Attacking || ai.Noticing || ai.GivingUp) continue;
                if (!ai.Motion.ChargeEnabled) continue;
                pick = ai; break;
            }
            if (ctl == null || me == null || me.IsDead || pick == null || Morion.MenuState.AnyOpen)
            {
                results.Add($"COMBAT_CHARGE {ruleText} (live skipped: no heroine/slime/fox) {(rules ? "PASS" : "FAIL")}");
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
                // (1) she evades: it misses and gets dizzy
                var one = RunOne(pick, ctl, cc, me, true, r => miss = r, ok => missOk = ok, bad => interfered |= bad);
                while (one.MoveNext()) yield return one.Current;
                // (2) she does not: it hits her (reset creature to its start so the same clear lane is tested)
                if (!interfered)
                {
                    if (mcc != null) mcc.enabled = false;
                    pick.transform.position = itHome;
                    if (mcc != null) mcc.enabled = true;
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
                results.Add($"COMBAT_CHARGE {ruleText} miss[{miss}] hit[{hit}] (live not judged: interrupted) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            bool all = rules && missOk && hitOk;
            results.Add($"COMBAT_CHARGE {ruleText} miss[{miss}] hit[{hit}] {(all ? "PASS" : "FAIL")}");
        }

        static IEnumerator RunOne(MonsterAI pick, Morion.Player.PlayerController ctl, CharacterController cc, Combatant me, bool evade,
            System.Action<string> report, System.Action<bool> okOut, System.Action<bool> badOut)
        {
            var mBody = pick.GetComponent<Combatant>();
            Vector3 fwd = (pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation)) * Vector3.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            if (cc != null) cc.enabled = false;
            ctl.transform.position = pick.transform.position + fwd * 5f;
            if (cc != null) cc.enabled = true;
            if (evade) me.Evade(8f); else me.EndEvade();
            yield return null;
            float hp = me.HP;
            int misses = pick.ChargeMisses, hits = pick.ChargeHits;
            Vector3 start = pick.transform.position;
            if (!pick.ForceChargeForTest()) { badOut(true); report("no start"); yield break; }
            bool wind = false, lane = false, run = false, skid = false, dizzy = false;
            float laneFill = 0f, dizzyFor = 0f, t0 = Time.time, shoved = 0f;
            Vector3 mark = ctl.transform.position;
            int herHits = 0;
            System.Action<Combatant, float, bool, bool> watch = (hc, hd, hcr, hk) => { if (hc == me && hd > 0.01f) herHits++; };
            Combatant.AnyDamaged += watch;
            try
            {
            while (pick.ChargeNow != MonsterAI.ChargePhase.None && Time.time - t0 < 6f)
            {
                if (pick.ChargeHits == hits)   // before its own hit, she should stay where she was put
                {
                    Vector3 sh = ctl.transform.position - mark; sh.y = 0f;
                    shoved = Mathf.Max(shoved, sh.magnitude);
                }
                if (mBody.IsDead || pick.Vanished) { badOut(true); break; }
                switch (pick.ChargeNow)
                {
                    case MonsterAI.ChargePhase.Wind:
                        wind = true;
                        foreach (var l in Object.FindObjectsByType<ChargeLane>(FindObjectsInactive.Exclude))
                            if (l.Visible) { lane = true; laneFill = Mathf.Max(laneFill, l.FillShown); }
                        break;
                    case MonsterAI.ChargePhase.Run: run = true; break;
                    case MonsterAI.ChargePhase.Skid: skid = true; break;
                    case MonsterAI.ChargePhase.Dizzy: dizzy = true; dizzyFor += Time.deltaTime; break;
                }
                yield return null;
            }
            }
            finally { Combatant.AnyDamaged -= watch; }
            int others = Mathf.Max(0, herHits - (pick.ChargeHits - hits));
            if (others > 0 || shoved > 0.6f) badOut(true);
            bool ended = pick.ChargeNow == MonsterAI.ChargePhase.None;
            Vector3 moved = pick.transform.position - start; moved.y = 0f;
            bool forward = Vector3.Dot(moved, fwd) > 2f;
            // a stagger cancels the charge early: that is someone else's hit, not judged
            bool cut = ended && !(run && skid && dizzy);
            if (cut) badOut(true);
            if (evade)
            {
                bool missed = pick.ChargeMisses == misses + 1 && pick.ChargeHits == hits && me.HP >= hp - 0.01f;
                bool longDizzy = dizzyFor > pick.Motion.ChargeDizzySeconds * 0.6f;
                okOut(wind && lane && laneFill > 0.8f && run && skid && dizzy && ended && missed && longDizzy && forward);
                report($"wind={wind} lane={lane}({laneFill:0.00}) run={run} skid={skid} dizzy={dizzy}({dizzyFor:0.00}s) missed={missed} forward={forward}({moved.magnitude:0.0}m) ended={ended} others={others} shoved={shoved:0.0}m");
            }
            else
            {
                bool hurt = me.HP < hp - 0.01f && pick.ChargeHits == hits + 1;
                bool shortRecover = dizzyFor < pick.Motion.ChargeDizzySeconds * 0.6f;
                okOut(run && skid && dizzy && ended && hurt && shortRecover);
                report($"run={run} skid={skid} hurt={hurt}({hp - me.HP:0.0}) recover={dizzyFor:0.00}s ended={ended} on={pick.Data.Id} hits={pick.ChargeHits - hits} misses={pick.ChargeMisses - misses} evading={me.Evading} shield={me.Shield:0.0} others={others} shoved={shoved:0.0}m");
            }
        }
    }
}
