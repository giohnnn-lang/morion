using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class AffixFxTests
    {
        // ELITE_AFFIXFX: rules (streaks come at their rate with the fraction carried over; only a swift elite
        // running fast enough trails them; only an ironhide elite that lost health sheds chips; a drained mote
        // reaches the elite at the end of its life; the switch turns all of it off). Live on a plain slime or fox
        // made elite: ironhide sheds its chips on a hit, swift trails streaks when fast and none when slow, a
        // vampiric bite draws its motes. It is made plain again afterwards.
        [AddonSelfTest]
        static IEnumerator AffixFxTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float carry = 0f;
            int n1 = MonsterAI.StreaksDue(10f, 0.05f, ref carry), n2 = MonsterAI.StreaksDue(10f, 0.05f, ref carry), n3 = MonsterAI.StreaksDue(10f, 1f, ref carry);
            bool rate = n1 == 0 && n2 == 1 && n3 == 10 && carry < 1e-3f;
            var Sw = MonsterAI.EliteAffix.Swift; var St = MonsterAI.EliteAffix.Stone; var Va = MonsterAI.EliteAffix.Vampiric;
            bool gates = MonsterAI.StreaksOn(M, Sw, M.SwiftStreakMinSpeed + 0.1f) && !MonsterAI.StreaksOn(M, Sw, M.SwiftStreakMinSpeed * 0.5f)
                      && !MonsterAI.StreaksOn(M, St, 10f)
                      && MonsterAI.ChipsFor(M, St, 3f) == M.StoneChips && MonsterAI.ChipsFor(M, St, 0f) == 0 && MonsterAI.ChipsFor(M, Va, 3f) == 0;
            Vector3 from = new Vector3(1f, 2f, 3f), to = new Vector3(4f, 2f, -1f);
            bool drain = (from + MonsterAI.DrainVelocity(from, to, 0.5f) * 0.5f - to).sqrMagnitude < 1e-6f;
            M.AffixFxEnabled = false;
            bool off = !MonsterAI.StreaksOn(M, Sw, 10f) && MonsterAI.ChipsFor(M, St, 3f) == 0;
            Object.Destroy(M);
            bool rules = rate && gates && drain && off;

            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead || ai.Vanished || ai.IsElite || ai.Motion == null || !ai.Motion.AffixEnabled || !ai.Motion.AffixFxEnabled) continue;
                pick = ai; break;
            }
            if (pick == null || HitFeedback.Instance == null)
            {
                results.Add($"ELITE_AFFIXFX rate={rate} gates={gates} drain={drain} off={off} no plain slime/fox (live not judged) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            var body = pick.GetComponent<Combatant>();
            var P = pick.Motion;
            bool chips = false, streaks = false, calm = false, motes = false;
            float hp0 = body.HP;
            try
            {
                pick.MakeEliteForTest(true);
                pick.SetAffixForTest(St);
                int c0 = pick.AffixChips;
                pick.AffixChipsForTest(5f);
                chips = pick.AffixChips == c0 + Mathf.Max(0, P.StoneChips);

                pick.SetAffixForTest(Sw);
                int s0 = pick.AffixStreaks;
                pick.AffixStreaksForTest(Vector3.forward * (P.SwiftStreakMinSpeed + 1f), 0.5f);
                int want = Mathf.FloorToInt(P.SwiftStreakRate * 0.5f);
                streaks = pick.AffixStreaks - s0 >= want && want > 0;
                int s1 = pick.AffixStreaks;
                pick.AffixStreaksForTest(Vector3.forward * (P.SwiftStreakMinSpeed * 0.4f), 0.5f);
                calm = pick.AffixStreaks == s1;

                pick.SetAffixForTest(Va);
                body.SetHealth(body.MaxHP * 0.5f, body.MaxHP);
                int m0 = pick.AffixDrainMotes;
                pick.AffixBiteForTest(10f);
                motes = pick.AffixDrainMotes == m0 + Mathf.Max(0, P.VampDrainMotes);
            }
            finally
            {
                pick.SetAffixForTest(MonsterAI.EliteAffix.None);
                pick.MakeEliteForTest(false);
                if (!body.IsDead) body.SetHealth(Mathf.Min(hp0, body.MaxHP), body.MaxHP);
            }
            yield return null;
            bool ok = rules && chips && streaks && calm && motes;
            results.Add($"ELITE_AFFIXFX rate={rate} gates={gates} drain={drain} off={off} chips={chips} streaks={streaks} calm={calm} motes={motes} on={pick.Data.Id} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
