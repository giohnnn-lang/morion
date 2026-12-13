using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_BARRIERREBUFF: a bite that her barrier (Shield skill) takes without breaking throws the biter back: it
    // slides away from her with a little dust, light ones reel in a short stagger, and sparks in the barrier colour fly
    // from where the teeth met the shell. A heavy one is only nudged. The blow that breaks the barrier already bursts
    // outward (Combatant.BarrierBurst). It changes a fight, so it runs in play (MonsterAI.AutoRuns) or when a test asks.
    // Numbers: HitFeelData.BarrierRebuff*.
    public partial class MonsterAI
    {
        public int Rebuffs { get; private set; }
        internal static bool BarrierRebuffLiveForTest;
        static bool BarrierRebuffLive => AutoRuns || BarrierRebuffLiveForTest;

        // Rule: thrown back when the barrier took the bite and held.
        public static bool RebuffDue(bool enabled, bool isHer, bool shellTook, bool shellBroke) => enabled && isHer && shellTook && !shellBroke;

        // Rule: slide speed (heavy ones get a share).
        public static float RebuffSpeed(float speed, bool heavy, float heavyShare) => Mathf.Max(0f, speed) * (heavy ? Mathf.Clamp01(heavyShare) : 1f);

        partial void BarrierRebuff(Combatant victim, int blowsBefore, int breaksBefore)
        {
            if (victim == null) return;
            var F = Feel;
            if (F == null || !BarrierRebuffLive) return;
            if (!RebuffDue(F.BarrierRebuffEnabled, victim.IsPlayer, victim.ShieldBlows > blowsBefore, victim.ShieldBreaks > breaksBefore)) return;
            RebuffFrom(victim.transform.position, F);
        }

        // Thrown back from her at `her`.
        internal void RebuffFrom(Vector3 her, HitFeelData F)
        {
            if (F == null || _body == null || _body.IsDead) return;
            Vector3 away = transform.position - her; away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
            away.Normalize();
            _body.Shove(away * RebuffSpeed(F.BarrierRebuffSpeed, Heavy, F.BarrierRebuffHeavyShare));
            if (!Heavy && F.BarrierRebuffStagger > 0f)
            {
                _staggerUntil = Mathf.Max(_staggerUntil, Time.time + F.BarrierRebuffStagger);
                _attackStart = -1f;
            }
            Rebuffs++;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null && F.BarrierRebuffSparks > 0)
                    hf.Burst(her + Vector3.up * F.BarrierCenter + away * F.BarrierRadius, F.BarrierRebuffSparks, F.BarrierColor);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop a fight
        }
    }
}
