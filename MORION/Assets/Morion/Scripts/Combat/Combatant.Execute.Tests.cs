using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ExecuteTests
    {
        // COMBAT_EXECUTE: only her finisher on a creature at or below the health share counts (not a boss unless
        // allowed); it lands ExecuteBonus harder; a kill with it bursts gold (ExecuteFx), a survived one sparks; a
        // creature that low pulses the cue ring while she is near. Live on a stand-in far above the map, and the
        // cue on a live creature whose health is lowered for a moment and put back.
        [AddonSelfTest]
        static IEnumerator ExecuteTest(List<string> results)
        {
            var F = ScriptableObject.CreateInstance<HitFeelData>();
            bool due = Combatant.ExecuteDue(F, true, false, 15f, 100f) && Combatant.ExecuteDue(F, true, false, 20f, 100f)
                && !Combatant.ExecuteDue(F, true, false, 21f, 100f) && !Combatant.ExecuteDue(F, false, false, 10f, 100f)
                && !Combatant.ExecuteDue(F, true, true, 10f, 100f) && !Combatant.ExecuteDue(F, true, false, 0f, 100f);
            F.ExecuteBossAllowed = true;
            bool boss = Combatant.ExecuteDue(F, true, true, 10f, 100f);
            F.ExecuteBossAllowed = false;
            bool mul = Mathf.Approximately(Combatant.ExecuteMul(F), 1f + F.ExecuteBonus);
            bool cue = MonsterAI.ExecuteCueFor(F, false, 10f, 100f, F.ExecuteCueRange - 0.1f)
                && !MonsterAI.ExecuteCueFor(F, false, 10f, 100f, F.ExecuteCueRange + 0.1f)
                && !MonsterAI.ExecuteCueFor(F, false, 50f, 100f, 1f);
            float bonus = Combatant.ExecuteMul(F);
            Object.Destroy(F);
            bool rule = due && boss && mul && cue;

            var fx = ExecuteFx.EnsureForTest();
            var go = new GameObject("ExecuteStandIn");
            go.transform.position = new Vector3(-330f, 64f, 330f);
            bool liveWas = Combatant.ExecuteLiveForTest;
            string live = "", cueLive = "";
            bool liveOk = false, cueOk = true;
            try
            {
                Combatant.ExecuteLiveForTest = true;
                var c = go.AddComponent<Combatant>();
                c.Init(1000f, 0f);
                yield return null;
                Vector3 from = Vector3.forward;
                // 1) finisher on a low creature that survives: +bonus, a few sparks
                c.SetHealth(150f, 1000f);
                int e0 = Combatant.Executes, s0 = fx.Survived, k0 = fx.Kills;
                Combatant.FinisherBlow = true;
                float d1;
                try { d1 = c.TakeDamage(20f, from, 0f); } finally { Combatant.FinisherBlow = false; }
                float want1 = 20f * Combatant.LastComboMul * bonus;
                bool low = Mathf.Abs(d1 - want1) < 0.05f && Combatant.Executes - e0 == 1 && fx.Survived - s0 == 1 && !c.IsDead;
                // 2) finisher on a healthy creature: plain
                c.SetHealth(500f, 1000f);
                Combatant.FinisherBlow = true;
                float d2;
                try { d2 = c.TakeDamage(20f, from, 0f); } finally { Combatant.FinisherBlow = false; }
                bool healthy = Mathf.Abs(d2 - 20f * Combatant.LastComboMul) < 0.05f && Combatant.Executes - e0 == 1;
                // 3) a plain swing on a low creature: plain
                c.SetHealth(100f, 1000f);
                float d3 = c.TakeDamage(20f, from, 0f);
                bool plain = Mathf.Abs(d3 - 20f * Combatant.LastComboMul) < 0.05f && Combatant.Executes - e0 == 1;
                // 4) finisher kill on a low creature: gold burst
                c.SetHealth(30f, 1000f);
                Combatant.FinisherBlow = true;
                try { c.TakeDamage(200f, from, 0f); } finally { Combatant.FinisherBlow = false; }
                bool kill = c.IsDead && Combatant.Executes - e0 == 2 && fx.Kills - k0 == 1 && !Combatant.ExecutePending;
                liveOk = low && healthy && plain && kill;
                live = $"low={d1:0.0}/{want1:0.0}({low}) healthy={d2:0.0}({healthy}) plain={d3:0.0}({plain}) kill={kill}";

                // cue: a live non-boss creature lowered for a moment
                MonsterAI pick = null; Combatant body = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead || ai.Vanished || Combatant.BossForExecute(b)) continue;
                    pick = ai; body = b; break;
                }
                if (pick == null) cueLive = "no creature (cue live not judged)";
                else
                {
                    float hp = body.HP, max = body.MaxHP;
                    try
                    {
                        body.SetHealth(max * 0.1f, max);
                        int n = fx.CueNowForTest(pick.transform.position);
                        body.SetHealth(max, max);
                        int n2 = fx.CueNowForTest(pick.transform.position + Vector3.right * 500f);
                        cueOk = n >= 1 && n2 == 0;
                        cueLive = $"cue={n} far={n2}";
                    }
                    finally { body.SetHealth(hp, max); }
                }
            }
            finally
            {
                Combatant.ExecuteLiveForTest = liveWas;
                Combatant.FinisherBlow = false;
                if (go != null) Object.Destroy(go);
            }
            bool ok = rule && liveOk && cueOk;
            results.Add($"COMBAT_EXECUTE {live} {cueLive} due={due} boss={boss} mul={mul} cueRule={cue} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
