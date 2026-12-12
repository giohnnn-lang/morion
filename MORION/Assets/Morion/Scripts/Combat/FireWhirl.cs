using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_FIREWHIRL: the whirlwind (AoE skill) catching a creature that is still burning (Combat/Burning) fans the
    // flames: the whirl's ribbons turn to fire (SkillCaster.FireWhirl tints the WindVortex), sparks fly round her,
    // "불꽃 회오리" pops, and every creature the whirl caught catches fire as if hit for FireWhirlShare of the hottest
    // burning one's hit. Numbers: HitFeelData.FireWhirl*.
    public static class FireWhirl
    {
        public static int Kindles { get; private set; }
        public static int Caught { get; private set; }

        // Pure rule: the heat of the hottest one still burning among those caught (0 when none is).
        public static float HottestHeat(IList<Combatant> hits)
        {
            float best = 0f;
            if (hits == null) return best;
            foreach (var c in hits)
            {
                if (c == null) continue;
                var b = c.GetComponent<Burning>();
                if (b != null && b.Lit) best = Mathf.Max(best, b.Heat);
            }
            return best;
        }

        // The whirl at `center` caught `hits`. When one of them burns, all the others catch fire. Returns how many caught.
        public static int Kindle(IList<Combatant> hits, Vector3 center, HitFeelData D)
        {
            if (D == null || !D.FireWhirlEnabled) return -1;
            float heat = HottestHeat(hits);
            if (heat <= 0f) return -1;
            Kindles++;
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (D.FireWhirlSparks > 0) hf.Burst(center + Vector3.up * 0.8f, D.FireWhirlSparks, D.FireWhirlColor);
                if (D.FireWhirlShake > 0f) hf.ShakeCamera(D.FireWhirlShake);
            }
            if (D.FireWhirlLight > 0f) CombatFx.ImpactLight(center + Vector3.up * 1f, D.FireWhirlColor, D.FireWhirlLight);
            if (!string.IsNullOrEmpty(D.FireWhirlText))
                DamageNumber.Show(center + Vector3.up * 2.3f, D.FireWhirlText, DamageNumber.NumberKind.Crit)?.Tint(D.FireWhirlColor, 1.1f);
            float h = FireSpread.SpreadHeat(heat, D.FireWhirlShare);
            int caught = 0;
            foreach (var c in hits)
            {
                if (c == null || c.IsDead || c.IsPlayer) continue;
                var b = c.GetComponent<Burning>();
                if (b != null && b.Lit && b.Heat >= h) continue;   // already burning at least as hot
                if (Burning.Ignite(c, h) == null) continue;
                caught++; Caught++;
                if (hf != null && D.FireWhirlCatchSparks > 0) hf.Burst(HitFeedback.HitPoint(c), D.FireWhirlCatchSparks, D.FireWhirlColor);
            }
            return caught;
        }
    }
}
