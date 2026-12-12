using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Reward for dodging a charge: while a monster stands dizzy after a charge that missed (MonsterAI.Charge),
    // the first hit on it is a counter: more damage (CounterMul), counted as critical so every critical-hit
    // effect plays, a little extra hit stop and a "반격!" pop. The stagger it causes ends the dizziness.
    public partial class Combatant
    {
        public int CountersTaken { get; private set; }
        public static int CountersLanded { get; private set; }

        // Pure rule: damage of a hit, and whether it is a counter.
        public static float CounterDamage(float raw, bool exposed, CreatureMotionProfile M, out bool counter)
        {
            counter = exposed && M != null && M.CounterEnabled && M.CounterMul > 0f;
            return counter ? raw * M.CounterMul : raw;
        }

        partial void ModifyIncoming(ref float raw, ref bool crit)
        {
            if (IsPlayer) return;
            var ai = GetComponent<MonsterAI>();
            if (ai == null || !ai.DizzyExposed) return;
            var M = ai.Motion;
            raw = CounterDamage(raw, true, M, out bool counter);
            if (!counter) return;
            crit = true;
            CountersTaken++; CountersLanded++;
            ai.CounterTaken();
            var hf = HitFeedback.Instance;
            if (hf != null && M.CounterHitStop > 0f) hf.HitStop(M.CounterHitStop);
            if (!string.IsNullOrEmpty(M.CounterText))
                DamageNumber.Show(transform.position + Vector3.up * 2.2f, M.CounterText, DamageNumber.NumberKind.Crit);
        }
    }
}
