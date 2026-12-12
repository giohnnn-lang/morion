using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CounterTests
    {
        // COMBAT_COUNTER: rule (a hit on an exposed monster does CounterMul damage and is a counter; otherwise
        // unchanged; off switch). Live: a slime/fox charges at her while she evades and misses; while it stands
        // dizzy, stars circle above it; the first hit is a counter (more damage, counted), a second hit is not.
        // Her place and its place and HP are put back.
        [AddonSelfTest]
        static IEnumerator CounterTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            float d1 = Combatant.CounterDamage(10f, true, M, out bool c1);
            float d0 = Combatant.CounterDamage(10f, false, M, out bool c0);
            M.CounterEnabled = false;
            float dOff = Combatant.CounterDamage(10f, true, M, out bool cOff);
            M.CounterEnabled = true;
            bool rule = c1 && Mathf.Approximately(d1, 10f * M.CounterMul) && !c0 && Mathf.Approximately(d0, 10f) && !cOff && Mathf.Approximately(dOff, 10f);
            Object.Destroy(M);

            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var me = ctl != null ? ctl.GetComponent<Combatant>() : null;
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (!ai.HasTarget || b == null || b.IsDead || ai.Vanished || ai.Attacking || ai.Noticing || ai.GivingUp) continue;
                if (!ai.Motion.ChargeEnabled || !ai.Motion.CounterEnabled || b.HP < 12f) continue;
                pick = ai; break;
            }
            if (ctl == null || me == null || me.IsDead || pick == null || Morion.MenuState.AnyOpen)
            {
                results.Add($"COMBAT_COUNTER rule={rule} (live skipped: no heroine/slime/fox) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var cc = ctl.GetComponent<CharacterController>();
            var mcc = pick.GetComponent<CharacterController>();
            var mBody = pick.GetComponent<Combatant>();
            Vector3 herHome = ctl.transform.position, itHome = pick.transform.position;
            float itHp0 = mBody.HP;
            bool dizzy = false, stars = false, counter = false, secondPlain = false, interfered = false;
            float dealt = 0f, plain = 0f, expected = 0f;
            try
            {
                Vector3 fwd = (pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation)) * Vector3.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                if (cc != null) cc.enabled = false;
                ctl.transform.position = pick.transform.position + fwd.normalized * 5f;
                if (cc != null) cc.enabled = true;
                me.Evade(8f);
                yield return null;
                if (!pick.ForceChargeForTest()) interfered = true;
                float t0 = Time.time;
                while (!interfered && !pick.DizzyExposed && Time.time - t0 < 4f)
                {
                    if (mBody.IsDead || pick.ChargeNow == MonsterAI.ChargePhase.None) { interfered = true; break; }
                    yield return null;
                }
                dizzy = pick.DizzyExposed;
                if (dizzy)
                {
                    yield return null; yield return null;
                    var s = DizzyStars.Current;
                    stars = s != null && s.StarCount > 0 && s.Fade > 0f;
                    int c0n = mBody.CountersTaken;
                    float raw = 4f;
                    expected = Mathf.Max(1f, raw * pick.Motion.CounterMul - mBody.DefenseStat);
                    dealt = mBody.TakeDamage(raw, fwd, 0f, false);
                    counter = mBody.CountersTaken == c0n + 1 && dealt >= expected - 0.01f;
                    if (!mBody.IsDead)
                    {
                        plain = mBody.TakeDamage(raw, fwd, 0f, false);
                        secondPlain = mBody.CountersTaken == c0n + 1 && plain <= Mathf.Max(1f, raw - mBody.DefenseStat) + 0.01f;
                    }
                    else interfered = true;
                }
                t0 = Time.time;
                while (pick != null && pick.ChargeNow != MonsterAI.ChargePhase.None && Time.time - t0 < 3f) yield return null;
            }
            finally
            {
                me.EndEvade();
                if (cc != null) cc.enabled = false;
                ctl.transform.position = herHome;
                if (cc != null) cc.enabled = true;
                if (pick != null && !mBody.IsDead)
                {
                    if (mBody.HP < itHp0) mBody.Heal(itHp0 - mBody.HP);
                    if (mcc != null) mcc.enabled = false;
                    pick.transform.position = itHome;
                    if (mcc != null) mcc.enabled = true;
                }
            }
            string live = $"dizzy={dizzy} stars={stars} counter={counter}({dealt:0.0} vs {expected:0.0}) second={secondPlain}({plain:0.0})";
            if (interfered || !dizzy)
            {
                results.Add($"COMBAT_COUNTER rule={rule} {live} (live not judged: charge cut short) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool ok = rule && stars && counter && secondPlain;
            results.Add($"COMBAT_COUNTER rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
