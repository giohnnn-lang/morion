using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterBreakTests
    {
        // BOSS_BREAK: rules (a fifth of its health fills the gauge, crits fill more; the gauge waits, then drains and
        // never goes below empty; the groggy pose slumps and droops, then comes back to rest). Live on the boss: a hit
        // fills the gauge; a full gauge breaks it (groggy, pose 22, holds still); a hit while groggy lands harder;
        // afterwards the gauge is empty and a hit does not refill it during the cooldown. Its health, calm and place
        // are put back. With no boss in the world the live part is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterBreakTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float fifth = 1f / Mathf.Max(0.01f, M.BreakFillPerHp);
            bool gain = Mathf.Abs(MonsterAI.BreakGain(M, 100f * fifth, 100f, false) - 1f) < 1e-3f
                     && MonsterAI.BreakGain(M, 10f, 100f, true) > MonsterAI.BreakGain(M, 10f, 100f, false)
                     && MonsterAI.BreakGain(M, 10f, 0f, false) == 0f;
            bool drain = MonsterAI.BreakDrain(M, 0.5f, M.BreakDecayDelay * 0.5f, 1f) == 0.5f
                      && MonsterAI.BreakDrain(M, 0.5f, M.BreakDecayDelay + 1f, 1f) < 0.5f
                      && MonsterAI.BreakDrain(M, 0.01f, M.BreakDecayDelay + 1f, 10f) == 0f;
            MonsterAI.BreakPose(M, M.BreakSeconds * 0.5f, out _, out var sm, out var tm);
            MonsterAI.BreakPose(M, M.BreakSeconds, out var oe, out var se, out var te);
            bool pose = sm.y < 1f - M.BreakSlump * 0.8f && tm > M.BreakDroopDeg * 0.5f
                     && oe.magnitude < 1e-4f && Mathf.Abs(se.y - 1f) < 1e-3f && Mathf.Abs(te) < 1e-3f;
            Object.Destroy(M);
            bool rules = gain && drain && pose;
            string ruleText = $"gain={gain} drain={drain} pose={pose}";

            float w0 = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.BreakEnabled || ai.Vanished || !ai.Breakable) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead) continue;
                    pick = ai; break;
                }
            if (pick == null) { results.Add($"BOSS_BREAK {ruleText} no boss (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var body = pick.GetComponent<Combatant>();
            float hp0 = body.HP;
            bool enraged0 = pick.Enraged, aware0 = pick.AwareForTest;
            var at0 = pick.transform.position;
            bool filled = false, broke = false, still = false, sawPose = false, harder = false, ended = false, cooled = false, interrupted = false;
            float fill = 0f, bonus = 0f;
            try
            {
                pick.ClearBreakForTest();
                body.TakeDamage(body.MaxHP * 0.05f, Vector3.zero, 0f, false);
                fill = pick.BreakFill;
                filled = fill > 0.1f && fill < 0.5f;

                int b0 = pick.Breaks, d0 = pick.BreaksDone;
                pick.FillBreakForTest(1f);
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (!pick.BreakGroggy && Time.realtimeSinceStartup - r0 < 4f && !body.IsDead) yield return null;
                broke = pick.BreakGroggy && pick.Breaks == b0 + 1;
                if (broke)
                {
                    var p0 = pick.transform.position;
                    float r1 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r1 < 0.5f) { if (pick.PoseSource == 22) sawPose = true; yield return null; }
                    Vector3 moved = pick.transform.position - p0; moved.y = 0f;
                    still = moved.magnitude < 0.3f;
                    float bb = pick.BreakBonusDealt;
                    body.TakeDamage(10f, Vector3.zero, 0f, false);
                    bonus = pick.BreakBonusDealt - bb;
                    harder = bonus > 0.1f;
                    float r2 = Time.realtimeSinceStartup, len = pick.Motion.BreakSeconds;
                    while (pick.BreakGroggy && Time.realtimeSinceStartup - r2 < len + 2f && !body.IsDead) yield return null;
                    ended = !pick.BreakGroggy && pick.BreaksDone == d0 + 1 && pick.BreakFill == 0f;
                    body.TakeDamage(body.MaxHP * 0.05f, Vector3.zero, 0f, false);
                    cooled = pick.BreakFill == 0f;
                }
                interrupted = body.IsDead || pick.Vanished;
            }
            finally
            {
                pick.ClearBreakForTest();
                if (!body.IsDead) body.SetHealth(hp0, body.MaxHP);
                if (!enraged0 && pick.Enraged) pick.CalmForTest();
                pick.ResetForTest(at0, aware0);
            }

            bool liveOk = interrupted || (filled && broke && sawPose && still && harder && ended && cooled);
            string live = interrupted ? "interrupted (not judged)"
                : $"on={pick.Data.Id} filled={filled}({fill:0.00}) broke={broke} pose={sawPose} still={still} harder={harder}(+{bonus:0.0}) ended={ended} cooled={cooled}";
            bool ok = rules && liveOk;
            results.Add($"BOSS_BREAK {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
