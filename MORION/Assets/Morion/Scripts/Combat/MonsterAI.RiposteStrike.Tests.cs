using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RiposteStrikeTests
    {
        // COMBAT_RIPOSTESTRIKE: rule (sweep runs from her to the creature, flat; falls back when on top). On a real
        // creature opened as if just parried: her counter blow fires the finish once (a sweep is spawned when sweeps
        // are on); a second, plain blow fires nothing. Health and state go back after.
        [AddonSelfTest]
        static IEnumerator RiposteStrikeTest(List<string> results)
        {
            Vector3 d1 = MonsterAI.RiposteSweepDir(new Vector3(0, 0, 0), new Vector3(3, 2, 0), Vector3.forward);
            Vector3 d2 = MonsterAI.RiposteSweepDir(Vector3.one, Vector3.one, new Vector3(0, 0, -2));
            Vector3 d3 = MonsterAI.RiposteSweepDir(Vector3.one, Vector3.one, Vector3.zero);
            bool rule = (d1 - Vector3.right).sqrMagnitude < 1e-6f && (d2 - Vector3.back).sqrMagnitude < 1e-6f && d3 == Vector3.forward;

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var M = ai.Motion;
                    if (!ai.RunsForTest || ai.Heavy || ai.DizzyExposed || M == null || !M.RiposteEnabled || !M.CounterEnabled || !M.RiposteStrikeEnabled) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead || b.HP < 30f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var c = pick.GetComponent<Combatant>();
                    var M = pick.Motion;
                    float hp0 = c.HP, max0 = c.MaxHP, def0 = c.DefenseStat;
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    try
                    {
                        c.DefenseStat = 0f;
                        pick.RiposteOpenForTest(1f);
                        int s0 = pick.RiposteStrikes, w0 = SlashWave.Spawned;
                        c.TakeDamage(4f, Vector3.forward, 0f, false);
                        bool fired = pick.RiposteStrikes == s0 + 1;
                        var hf = HitFeedback.Instance;
                        bool waveOn = M.RiposteStrikeWave && hf != null && hf.Data != null && hf.Data.WaveEnabled;
                        bool wave = !waveOn || (pick.LastRiposteWave && SlashWave.Spawned > w0);
                        c.TakeDamage(4f, Vector3.forward, 0f, false);
                        bool once = pick.RiposteStrikes == s0 + 1;
                        liveOk = fired && wave && once;
                        live = $"live {pick.name} fired={fired} wave={wave} once={once}";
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
            results.Add($"COMBAT_RIPOSTESTRIKE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
