using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBO_POWER: while she keeps a hit chain going (ComboCounter), her hits on creatures land a little harder:
    // every ComboPowerEvery hits add ComboPowerStep, up to ComboPowerMax. Her own hurt is unchanged.
    // Numbers: HitFeelData.ComboPower*.
    public partial class Combatant
    {
        public static float LastComboMul { get; private set; } = 1f;
        internal static bool LiveForTest;
        internal static bool ComboPowerLive => MonsterAI.AutoRuns || LiveForTest;

        // Pure rule: damage multiplier for a chain of `count` hits.
        public static float ComboPowerMul(HitFeelData F, int count)
        {
            if (F == null || !F.ComboPowerEnabled || count <= 0) return 1f;
            int steps = count / Mathf.Max(1, F.ComboPowerEvery);
            return 1f + Mathf.Min(Mathf.Max(0f, F.ComboPowerMax), steps * Mathf.Max(0f, F.ComboPowerStep));
        }

        partial void ComboPower(ref float raw)
        {
            if (IsPlayer) return;
            var cc = Morion.ComboCounter.Instance;
            // Off in the automated runs (any damage to a creature counts as her hit there, so the self-tests' own
            // hits would build a chain and throw off their exact damage checks); the COMBO_POWER test turns it on.
            float mul = ComboPowerLive ? ComboPowerMul(Feel, cc != null ? cc.ActiveCount : 0) : 1f;
            LastComboMul = mul;
            raw *= mul;
        }
    }
}
