using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Systems
{
    // GEAR_SETS: wearing pieces of the same set adds its bonus: the first tier at 2 pieces, the second (if the set has
    // one) at 3. GameState.ComputeStats adds it after the items' own bonuses; the inventory shows each set an item
    // belongs to, how many of its pieces are worn and which tiers are on. Sets: Data/GearSetProfile.
    public static class GearSets
    {
        public static GearSetProfile ProfileForTest;   // self-tests: use this profile in place of the game's
        static GearSetProfile P => ProfileForTest != null ? ProfileForTest : GearSetProfile.Load();

        // ---- pure rules -------------------------------------------------------------------------------------------
        public static int Worn(GearSet s, ICollection<string> wornIds)
        {
            if (s == null || s.Pieces == null || wornIds == null) return 0;
            int n = 0;
            foreach (var id in s.Pieces) if (!string.IsNullOrEmpty(id) && wornIds.Contains(id)) n++;
            return n;
        }

        public static bool TwoOn(GearSet s, int worn) => s != null && s.TwoCount > 0 && worn >= s.TwoCount;
        public static bool FullOn(GearSet s, int worn) => s != null && s.FullCount > 0 && worn >= s.FullCount;
        // 0 = no bonus, 1 = two-piece bonus, 2 = full set.
        public static int TierOf(GearSet s, int worn) => FullOn(s, worn) ? 2 : TwoOn(s, worn) ? 1 : 0;
        public static GearSetProfile Profile => P;

        public static StatBlock BonusOf(GearSet s, int worn)
        {
            StatBlock b = default;
            if (TwoOn(s, worn)) b += s.TwoBonus;
            if (FullOn(s, worn)) b += s.FullBonus;
            return b;
        }

        public static StatBlock Bonus(GearSetProfile p, ICollection<string> wornIds)
        {
            StatBlock b = default;
            if (p == null || !p.SetsEnabled || p.Sets == null) return b;
            foreach (var s in p.Sets) b += BonusOf(s, Worn(s, wornIds));
            return b;
        }

        public static List<GearSet> SetsWith(GearSetProfile p, string itemId)
        {
            var list = new List<GearSet>();
            if (p == null || !p.SetsEnabled || p.Sets == null || string.IsNullOrEmpty(itemId)) return list;
            foreach (var s in p.Sets)
                if (s != null && s.Pieces != null && System.Array.IndexOf(s.Pieces, itemId) >= 0) list.Add(s);
            return list;
        }

        // ---- game -------------------------------------------------------------------------------------------------
        public static HashSet<string> WornIds(GameState st)
        {
            var ids = new HashSet<string>();
            if (st == null) return ids;
            foreach (var kv in st.Equipped) if (kv.Value?.Data != null) ids.Add(kv.Value.Data.Id);
            return ids;
        }

        public static StatBlock BonusFor(GameState st) => Bonus(P, WornIds(st));

        // The inventory's lines for the sets `itemId` belongs to.
        public static string Lines(GameState st, string itemId)
        {
            var p = P;
            var sets = SetsWith(p, itemId);
            if (sets.Count == 0) return "";
            var worn = WornIds(st);
            var sb = new StringBuilder();
            string off = "#" + ColorUtility.ToHtmlStringRGB(p.OffColor);
            foreach (var s in sets)
            {
                int n = Worn(s, worn), total = s.Pieces != null ? s.Pieces.Length : 0;
                string on = "#" + ColorUtility.ToHtmlStringRGB(s.Color);
                sb.Append($"<color={on}>세트 · {s.DisplayName} ({n}/{total})</color>\n");
                if (s.TwoCount > 0) sb.Append($"<color={(TwoOn(s, n) ? on : off)}>  {s.TwoCount}세트: {Describe(s.TwoBonus)}</color>\n");
                if (s.FullCount > 0) sb.Append($"<color={(FullOn(s, n) ? on : off)}>  {s.FullCount}세트: {Describe(s.FullBonus)}</color>\n");
            }
            return sb.ToString();
        }

        public static string Describe(StatBlock b)
        {
            var parts = new List<string>();
            if (Mathf.Abs(b.Attack) > 1e-4f) parts.Add($"공격 +{b.Attack:0.#}");
            if (Mathf.Abs(b.Defense) > 1e-4f) parts.Add($"방어 +{b.Defense:0.#}");
            if (Mathf.Abs(b.MaxHP) > 1e-4f) parts.Add($"HP +{b.MaxHP:0.#}");
            if (Mathf.Abs(b.MaxMP) > 1e-4f) parts.Add($"MP +{b.MaxMP:0.#}");
            if (Mathf.Abs(b.CritChance) > 1e-4f) parts.Add($"치명 +{b.CritChance * 100f:0.#}%");
            if (Mathf.Abs(b.MoveSpeed) > 1e-4f) parts.Add($"이동 +{b.MoveSpeed:0.##}");
            if (Mathf.Abs(b.AttackSpeed) > 1e-4f) parts.Add($"공속 +{b.AttackSpeed * 100f:0.#}%");
            return parts.Count > 0 ? string.Join(", ", parts) : "-";
        }
    }
}
