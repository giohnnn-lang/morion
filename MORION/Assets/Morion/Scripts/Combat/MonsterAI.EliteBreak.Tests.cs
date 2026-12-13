using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class EliteBreakTests
    {
        // COMBAT_ELITEBREAK: an elite's gauge fills at EliteBreakFillMul of the boss's rule, its groggy spell lasts
        // EliteBreakSecondsMul of BreakSeconds and its break is EliteBreakFxMul the size; the boss keeps its own. Live:
        // a creature made elite for the test is breakable, a hit fills its gauge by the elite rule, a full gauge makes it
        // reel groggy for the elite's shorter spell, and the gauge shows under its HP bar; then it is put back.
        [AddonSelfTest]
        static IEnumerator EliteBreakTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool rules = Mathf.Approximately(MonsterAI.BreakGainMulFor(M, true), M.EliteBreakFillMul) && MonsterAI.BreakGainMulFor(M, false) == 1f
                && Mathf.Approximately(MonsterAI.BreakSecondsFor(M, true), M.BreakSeconds * M.EliteBreakSecondsMul)
                && Mathf.Approximately(MonsterAI.BreakSecondsFor(M, false), M.BreakSeconds)
                && Mathf.Approximately(MonsterAI.BreakFxMulFor(M, true), M.EliteBreakFxMul) && MonsterAI.BreakFxMulFor(M, false) == 1f
                && Mathf.Approximately(MonsterBars.BreakStripShown(false, 0.4f, 0.9f), 0.4f) && Mathf.Approximately(MonsterBars.BreakStripShown(true, 1f, 0.3f), 0.3f)
                && MonsterBars.BreakFlashOn(0.05f, 5f) && !MonsterBars.BreakFlashOn(0.15f, 5f);
            Object.Destroy(M);

            float w0 = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || ai.Vanished || ai.IsElite || ai.Heavy || ai.GetComponent<BossPulse>() != null) continue;
                    if (!ai.Motion.EliteEnabled || !ai.Motion.BreakEnabled || !ai.Motion.EliteBreakEnabled) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead || ai.FrozenNow || ai.KnockedDown) continue;
                    pick = ai; break;
                }
            if (pick == null) { results.Add($"COMBAT_ELITEBREAK rules={rules} no plain creature (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var body = pick.GetComponent<Combatant>();
            bool liveWas = MonsterAI.EliteBreakLiveForTest;
            float frac = body.MaxHP > 0f ? body.HP / body.MaxHP : 1f;
            bool breakable = false, fills = false, broke = false, shorter = false, strip = true;
            string nums = "";
            try
            {
                MonsterAI.EliteBreakLiveForTest = true;
                pick.MakeEliteForTest(true);
                yield return null;
                breakable = pick.Breakable && pick.EliteBreakable;
                pick.ClearBreakForTest();
                float raw = body.MaxHP * 0.05f;
                body.TakeDamage(raw, Vector3.zero, 0f, false);
                float want = MonsterAI.BreakGain(pick.Motion, raw * Combatant.LastComboMul, body.MaxHP, false) * pick.Motion.EliteBreakFillMul;
                fills = Mathf.Abs(pick.BreakFill - want) < Mathf.Max(1e-3f, want * 0.02f);
                nums = $"fill={pick.BreakFill:0.000}/{want:0.000}";
                yield return null;
                var bars = MonsterBars.Instance;
                bool stripFill = bars == null || !UiSkin.Look.EliteBreakBarEnabled || (bars.BreakStrip(body, out float sf) && sf > 0f) || !bars.BarShown(body);

                int b0 = pick.Breaks;
                pick.FillBreakForTest(1f);
                float r0 = Time.realtimeSinceStartup;
                while (!pick.BreakGroggy && Time.realtimeSinceStartup - r0 < 4f && !body.IsDead) yield return null;
                broke = pick.BreakGroggy && pick.Breaks == b0 + 1;
                if (broke)
                {
                    float g0 = Time.time, len = MonsterAI.BreakSecondsFor(pick.Motion, true);
                    yield return null;
                    bool stripGroggy = bars == null || !UiSkin.Look.EliteBreakBarEnabled || bars.BreakStrip(body, out _) || !bars.BarShown(body);
                    strip = stripFill && stripGroggy;
                    float r1 = Time.realtimeSinceStartup;
                    while (pick.BreakGroggy && Time.realtimeSinceStartup - r1 < len + 2f && !body.IsDead) yield return null;
                    float took = Time.time - g0;
                    shorter = !pick.BreakGroggy && took > len * 0.8f && took < len + 0.5f && len < pick.Motion.BreakSeconds;
                    nums += $" groggy={took:0.00}s/{len:0.00}s";
                }
            }
            finally
            {
                pick.ClearBreakForTest();
                if (pick.IsElite) pick.MakeEliteForTest(false);
                MonsterAI.EliteBreakLiveForTest = liveWas;
                if (body != null && !body.IsDead) body.SetHealth(body.MaxHP * frac, body.MaxHP);
            }
            bool ok = rules && breakable && fills && broke && shorter && strip;
            results.Add($"COMBAT_ELITEBREAK rules={rules} breakable={breakable} fills={fills} broke={broke} shorter={shorter} strip={strip} {nums} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
