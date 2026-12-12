using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterEliteTests
    {
        // COMBAT_ELITE: rules (rolls under the chance make an elite, over it do not; never the boss; off in data
        // means never). Live on a slime or fox: made elite it grows by its scale, gets its health (full) and
        // defence, its attack and reward multipliers, its name prefix, and a visible golden aura that throws
        // motes; made plain again everything is back and the aura is hidden. Its health fraction is put back.
        [AddonSelfTest]
        static IEnumerator EliteTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            float ch = M.EliteChance;
            bool roll = MonsterAI.RollElite(M, false, ch * 0.5f) && !MonsterAI.RollElite(M, false, Mathf.Min(0.999f, ch + 0.01f))
                        && !MonsterAI.RollElite(M, true, 0f);
            M.EliteEnabled = false;
            roll &= !MonsterAI.RollElite(M, false, 0f);
            Object.Destroy(M);
            string ruleText = $"roll={roll}";

            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || (ai.Data.Id != "slime" && ai.Data.Id != "fox")) continue;
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead || ai.Vanished || ai.IsElite || !ai.Motion.EliteEnabled) continue;
                pick = ai; break;
            }
            if (pick == null)
            {
                results.Add($"COMBAT_ELITE {ruleText} (live skipped: no slime/fox) {(roll ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = pick.GetComponent<Combatant>();
            var P = pick.Motion;
            float frac = body.MaxHP > 0f ? body.HP / body.MaxHP : 1f;
            Vector3 scale0 = pick.transform.localScale;
            float hp0 = body.MaxHP, def0 = body.DefenseStat;
            bool grew = false, tough = false, muls = false, named = false, aura = false, motes = false, back = false;
            string nums = "";
            try
            {
                pick.MakeEliteForTest(true);
                yield return null;
                grew = Mathf.Abs(pick.transform.localScale.x - scale0.x * P.EliteScale) < 0.01f * Mathf.Max(1f, scale0.x);
                tough = Mathf.Abs(body.MaxHP - pick.Data.MaxHP * P.EliteHpMul) < 0.01f && Mathf.Abs(body.HP - body.MaxHP) < 0.01f
                        && Mathf.Abs(body.DefenseStat - (pick.Data.Defense + P.EliteDefenseAdd)) < 0.01f;
                muls = Mathf.Abs(pick.AttackMul - P.EliteAttackMul) < 1e-4f && Mathf.Abs(pick.RewardMul - P.EliteRewardMul) < 1e-4f;
                named = pick.ShownName.StartsWith(P.ElitePrefix) && pick.ShownName.EndsWith(pick.Data.DisplayName);
                EliteAura a = null;
                foreach (var x in Object.FindObjectsByType<EliteAura>(FindObjectsInactive.Exclude))
                {
                    Vector3 d = x.transform.position - pick.transform.position; d.y = 0f;
                    if (d.magnitude < 0.05f && x.Visible) a = x;
                }
                aura = a != null && a.BrightShown > 0f;
                if (a != null)
                {
                    int m0 = a.Motes;
                    float t0 = Time.time;
                    while (Time.time - t0 < Mathf.Max(0.2f, P.EliteMoteEvery * 3f)) yield return null;
                    motes = a.Motes > m0;
                }
                nums = $"hp {hp0:0}->{body.MaxHP:0} scale {scale0.x:0.00}->{pick.transform.localScale.x:0.00}";
                pick.MakeEliteForTest(false);
                yield return null;
                bool auraOff = a == null || !a.Visible;
                back = !pick.IsElite && Mathf.Abs(pick.transform.localScale.x - scale0.x) < 0.01f * Mathf.Max(1f, scale0.x)
                       && Mathf.Abs(body.MaxHP - hp0) < 0.01f && Mathf.Abs(body.DefenseStat - def0) < 0.01f
                       && pick.AttackMul == 1f && pick.RewardMul == 1f && pick.ShownName == pick.Data.DisplayName && auraOff;
            }
            finally
            {
                if (pick != null && pick.IsElite) pick.MakeEliteForTest(false);
                if (body != null && !body.IsDead) body.SetHealth(body.MaxHP * frac, body.MaxHP);
            }
            bool ok = roll && grew && tough && muls && named && aura && motes && back;
            results.Add($"COMBAT_ELITE {ruleText} grew={grew} tough={tough} muls={muls} named={named} aura={aura} motes={motes} back={back} [{nums}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
