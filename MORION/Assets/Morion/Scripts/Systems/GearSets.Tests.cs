using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Systems
{
    public static class GearSetTests
    {
        // GEAR_SETS: rules on a fresh profile (pieces are counted; one piece adds nothing, two add the first tier,
        // three add both; a two-piece set has no second tier; switched off, nothing; an item in two sets is listed
        // under both). In a game state: wearing the leaf circlet and the traveller's tunic adds exactly the forest
        // wanderer's first tier on top of the items' own bonuses, the fox charm adds the second, taking one off takes
        // the second away again; the inventory text names the set with its count. The game's own profile is untouched.
        [AddonSelfTest]
        static IEnumerator GearSetTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<GearSetProfile>();
            GearSet fw = null, vg = null;
            foreach (var s in P.Sets) { if (s.Id == "forest_wanderer") fw = s; if (s.Id == "village_guard") vg = s; }
            var ids = new HashSet<string> { "leaf_circlet", "traveler_tunic", "fox_charm", "iron_longsword" };
            bool count = fw != null && vg != null && GearSets.Worn(fw, ids) == 3 && GearSets.Worn(vg, ids) == 1;
            bool tiers = fw != null && Same(GearSets.BonusOf(fw, 1), default) && Same(GearSets.BonusOf(fw, 2), fw.TwoBonus)
                         && Same(GearSets.BonusOf(fw, 3), fw.TwoBonus + fw.FullBonus)
                         && vg != null && Same(GearSets.BonusOf(vg, 2), vg.TwoBonus) && !GearSets.FullOn(vg, 3);
            bool both = GearSets.SetsWith(P, "leaf_circlet").Count == 2 && GearSets.SetsWith(P, "no_such_item").Count == 0;
            P.SetsEnabled = false;
            bool off = Same(GearSets.Bonus(P, ids), default) && GearSets.SetsWith(P, "leaf_circlet").Count == 0;
            P.SetsEnabled = true;
            bool text = GearSets.Describe(new StatBlock { Attack = 3f, CritChance = 0.04f }) == "공격 +3, 치명 +4%";
            bool rules = count && tiers && both && off && text;
            string ruleText = $"count={count} tiers={tiers} both={both} off={off} text={text}";

            string game; bool gameOk;
            try
            {
                GearSets.ProfileForTest = P;
                var cat = ItemCatalog.Load();
                var st = new GameState { Level = 10 };
                st.Equip(cat.Create("leaf_circlet", 50), out _);
                st.Equip(cat.Create("traveler_tunic", 50), out _);
                float extra2 = SetExtra(st, P).MoveSpeed;
                st.Equip(cat.Create("fox_charm", 50), out _);
                var e3 = SetExtra(st, P);
                string lines = GearSets.Lines(st, "fox_charm");
                st.Unequip(ItemSlot.Accessory);
                var e2b = SetExtra(st, P);
                bool two = Mathf.Abs(extra2 - fw.TwoBonus.MoveSpeed) < 1e-4f;
                bool full = Same(e3, fw.TwoBonus + fw.FullBonus);
                bool back = Same(e2b, fw.TwoBonus);
                bool shown = lines.Contains(fw.DisplayName + " (3/3)");
                gameOk = two && full && back && shown;
                game = $"two={two}({extra2:0.##}) full={full}(atk {e3.Attack:0.#} crit {e3.CritChance:0.##}) back={back} shown={shown}";
            }
            finally
            {
                GearSets.ProfileForTest = null;
                Object.Destroy(P);
            }
            yield return null;
            bool ok = rules && gameOk;
            results.Add($"GEAR_SETS {ruleText} {game} {(ok ? "PASS" : "FAIL")}");
        }

        // What the sets add to `st`'s stats: with them minus without them.
        static StatBlock SetExtra(GameState st, GearSetProfile p)
        {
            var withSets = st.ComputeStats();
            p.SetsEnabled = false;
            var without = st.ComputeStats();
            p.SetsEnabled = true;
            return new StatBlock
            {
                MaxHP = withSets.MaxHP - without.MaxHP, MaxMP = withSets.MaxMP - without.MaxMP, Attack = withSets.Attack - without.Attack,
                Defense = withSets.Defense - without.Defense, CritChance = withSets.CritChance - without.CritChance,
                MoveSpeed = withSets.MoveSpeed - without.MoveSpeed, AttackSpeed = withSets.AttackSpeed - without.AttackSpeed
            };
        }

        static bool Same(StatBlock a, StatBlock b)
            => Mathf.Abs(a.MaxHP - b.MaxHP) < 1e-3f && Mathf.Abs(a.MaxMP - b.MaxMP) < 1e-3f && Mathf.Abs(a.Attack - b.Attack) < 1e-3f
               && Mathf.Abs(a.Defense - b.Defense) < 1e-3f && Mathf.Abs(a.CritChance - b.CritChance) < 1e-3f
               && Mathf.Abs(a.MoveSpeed - b.MoveSpeed) < 1e-3f && Mathf.Abs(a.AttackSpeed - b.AttackSpeed) < 1e-3f;
    }
}
