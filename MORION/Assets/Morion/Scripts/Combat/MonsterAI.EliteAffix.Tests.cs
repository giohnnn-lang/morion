using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class EliteAffixTests
    {
        // ELITE_AFFIX: rules (only an elite gets a trait, the roll splits evenly into swift / ironhide / vampiric, the
        // switch off gives none; swift is faster and bites sooner, ironhide has more defence and takes less knockback,
        // vampiric heals its share of a bite; each has its own name and aura colour). Live on a plain slime or fox
        // made elite: ironhide raises its defence and shows in its name, vampiric heals a bite's share and tints the
        // aura, swift speeds it. It is made plain again afterwards.
        [AddonSelfTest]
        static IEnumerator EliteAffixTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool roll = MonsterAI.RollAffix(M, false, 0.5f) == MonsterAI.EliteAffix.None
                     && MonsterAI.RollAffix(M, true, 0f) == MonsterAI.EliteAffix.Swift
                     && MonsterAI.RollAffix(M, true, 0.5f) == MonsterAI.EliteAffix.Stone
                     && MonsterAI.RollAffix(M, true, 0.99f) == MonsterAI.EliteAffix.Vampiric
                     && MonsterAI.RollAffix(M, true, 1f) == MonsterAI.EliteAffix.Vampiric;
            var N = MonsterAI.EliteAffix.None; var Sw = MonsterAI.EliteAffix.Swift; var St = MonsterAI.EliteAffix.Stone; var Va = MonsterAI.EliteAffix.Vampiric;
            bool traits = MonsterAI.AffixSpeedOf(M, Sw) > 1f && MonsterAI.AffixAttackCdOf(M, Sw) < 1f && MonsterAI.AffixSpeedOf(M, St) == 1f
                       && MonsterAI.AffixKnockOf(M, St) < 1f && MonsterAI.AffixKnockOf(M, Va) == 1f && MonsterAI.AffixDefenseOf(M, St) > 0f
                       && MonsterAI.AffixDefenseOf(M, N) == 0f
                       && Mathf.Abs(MonsterAI.AffixHealOf(M, Va, 10f) - 10f * M.VampHealShare) < 1e-4f && MonsterAI.AffixHealOf(M, Sw, 10f) == 0f
                       && MonsterAI.AffixName(M, N) == "" && MonsterAI.AffixName(M, St) == M.StoneName
                       && MonsterAI.AffixColor(M, Va, Color.black) == M.VampColor && MonsterAI.AffixColor(M, N, Color.black) == Color.black;
            M.AffixEnabled = false;
            roll &= MonsterAI.RollAffix(M, true, 0.5f) == MonsterAI.EliteAffix.None;
            Object.Destroy(M);
            bool rules = roll && traits;

            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead || ai.Vanished || ai.IsElite || ai.Motion == null || !ai.Motion.AffixEnabled) continue;
                pick = ai; break;
            }
            if (pick == null) { results.Add($"ELITE_AFFIX roll={roll} traits={traits} no plain slime/fox (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var body = pick.GetComponent<Combatant>();
            var P = pick.Motion;
            bool stone = false, vamp = false, swift = false;
            float hp0 = body.HP;
            try
            {
                pick.MakeEliteForTest(true);
                pick.SetAffixForTest(St);
                stone = Mathf.Abs(body.DefenseStat - (pick.Data.Defense + P.EliteDefenseAdd + P.StoneDefenseAdd)) < 1e-3f
                     && Mathf.Abs(pick.AffixKnock - Mathf.Clamp01(P.StoneKnockMul)) < 1e-4f
                     && pick.ShownName.Contains(P.StoneName) && pick.AuraColor == P.StoneColor;

                pick.SetAffixForTest(Va);
                body.SetHealth(body.MaxHP * 0.5f, body.MaxHP);
                float before = body.HP;
                pick.AffixBiteForTest(10f);
                float want = Mathf.Min(10f * P.VampHealShare, body.MaxHP - before);
                vamp = Mathf.Abs((body.HP - before) - want) < 1e-3f && Mathf.Abs(pick.AffixHealed - want) < 1e-3f && pick.AuraColor == P.VampColor
                    && Mathf.Abs(body.DefenseStat - (pick.Data.Defense + P.EliteDefenseAdd)) < 1e-3f;

                pick.SetAffixForTest(Sw);
                swift = Mathf.Abs(pick.AffixSpeed - Mathf.Max(0.1f, P.SwiftSpeedMul)) < 1e-4f && pick.AffixAttackCd < 1f && pick.AffixKnock == 1f;
            }
            finally
            {
                pick.SetAffixForTest(N);
                pick.MakeEliteForTest(false);
                if (!body.IsDead) body.SetHealth(Mathf.Min(hp0, body.MaxHP), body.MaxHP);
            }
            yield return null;
            bool ok = rules && stone && vamp && swift;
            results.Add($"ELITE_AFFIX roll={roll} traits={traits} stone={stone} vamp={vamp} swift={swift} on={pick.Data.Id} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
