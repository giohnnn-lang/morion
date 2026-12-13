using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RiposteTests
    {
        // COMBAT_RIPOSTE: rule (open for RiposteSeconds when on, not at all when off). On a real creature, opened as
        // if just parried: it shows exposed; her first blow lands as a counter (critical, harder by CounterMul) and
        // closes it; a second blow is plain. Its health is put back after.
        [AddonSelfTest]
        static IEnumerator RiposteTest(List<string> results)
        {
            bool rule = MonsterAI.RiposteOpenFor(true, 1.1f) == 1.1f && MonsterAI.RiposteOpenFor(false, 1.1f) == 0f && MonsterAI.RiposteOpenFor(true, -1f) == 0f;

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.DizzyExposed || ai.Motion == null || !ai.Motion.RiposteEnabled || !ai.Motion.CounterEnabled) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead || b.HP < 30f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var c = pick.GetComponent<Combatant>();
                    float hp0 = c.HP, max0 = c.MaxHP, def0 = c.DefenseStat;
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    try
                    {
                        c.DefenseStat = 0f;
                        pick.RiposteOpenForTest(1f);
                        bool exposed = pick.DizzyExposed && pick.ParryExposed;
                        int t0 = pick.RipostesTaken, k0 = c.CountersTaken;
                        float raw = 4f;
                        float first = c.TakeDamage(raw, Vector3.forward, 0f, false);
                        bool counter = pick.RipostesTaken == t0 + 1 && c.CountersTaken == k0 + 1 && first >= raw * Mathf.Max(1f, pick.Motion.CounterMul) * 0.99f;
                        bool closed = !pick.ParryExposed;
                        float second = c.TakeDamage(raw, Vector3.forward, 0f, false);
                        bool plain = c.CountersTaken == k0 + 1 && second < first;
                        liveOk = exposed && counter && closed && plain;
                        live = $"exposed={exposed} counter={counter}({first:0.0}) closed={closed} plain={plain}({second:0.0})";
                    }
                    finally
                    {
                        pick.RiposteClearForTest();
                        c.DefenseStat = def0;
                        if (!c.IsDead) c.SetHealth(hp0, max0);
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_RIPOSTE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
