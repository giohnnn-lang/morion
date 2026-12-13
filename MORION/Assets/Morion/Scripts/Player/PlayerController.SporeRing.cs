using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_SPORERING: the mushroom ring grows healing spores. With it worn, a blow that leaves her at or below
    // SporeRingBelow of her HP looses a puff of rosy spores around her, and they heal SporeRingHeal of her max HP
    // over SporeRingSeconds in even steps, a few more spores rising with each. Then the ring rests for
    // SporeRingCooldown. The healing is gameplay, so it is off in automated runs unless a test turns it on; the
    // puff always shows. Numbers: HeroineMotionProfile.SporeRing*.
    public partial class PlayerController
    {
        internal static bool SporeLiveForTest;
        internal static bool SporeLive => MonsterAI.AutoRuns || SporeLiveForTest;
        internal static float? SporeHpForTest;   // self-tests: pretend her HP is at this share
        float _sporeReadyAt = -1f;
        Coroutine _sporeHeal;
        public int SporePuffs { get; private set; }
        public int SporeHeals { get; private set; }
        public int SporeTicks { get; private set; }
        public int SporeSneezed { get; private set; }

        public static bool IsSporeGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.SporeRingItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var r in P.SporeRingItems) if (r == id) return true;
            return false;
        }

        // Rule: does this wound set the spores off?
        public static bool SporeDue(bool enabled, bool worn, float hpShare, float below, bool resting)
            => enabled && worn && !resting && hpShare > 0f && hpShare <= Mathf.Clamp01(below);

        // Rule: HP healed on each of `ticks` steps.
        public static float SporeTickHeal(float maxHp, float share, int ticks) => ticks <= 0 ? 0f : Mathf.Max(0f, maxHp) * Mathf.Max(0f, share) / ticks;

        public bool SporeResting => Time.time < _sporeReadyAt;
        public float SporeRestShare => MP.SporeRingCooldown > 0f ? Mathf.Clamp01((_sporeReadyAt - Time.time) / MP.SporeRingCooldown) : 0f;

        internal void SporeRingHurt()
        {
            var P = MP;
            if (_body == null) return;
            float share = SporeHpForTest ?? (_body.MaxHP > 0f ? _body.HP / _body.MaxHP : 1f);
            if (!SporeDue(P.SporeRingEnabled, IsSporeGear(P, WornAccessoryId()), share, P.SporeRingBelow, SporeResting)) return;
            _sporeReadyAt = Time.time + Mathf.Max(0f, P.SporeRingCooldown);
            SporePuffs++;
            var hf = HitFeedback.Instance;
            if (hf != null && P.SporeRingPuff > 0) hf.Burst(transform.position + Vector3.up * 0.6f, P.SporeRingPuff, P.SporeRingColor);
            SporeSneezed = MonsterBounce.SneezeAround(transform.position);   // MonsterBounce.SporeSneeze: the creatures close by sneeze
            if (!SporeLive) return;
            int ticks = Mathf.Clamp(P.SporeRingTicks, 1, 30);
            float each = SporeTickHeal(_body.MaxHP, P.SporeRingHeal, ticks);
            if (each <= 0f) return;
            if (_sporeHeal != null) StopCoroutine(_sporeHeal);
            _sporeHeal = StartCoroutine(SporeHealOver(each, ticks, Mathf.Max(0.05f, P.SporeRingSeconds) / ticks, P));
            SporeHeals++;
        }

        System.Collections.IEnumerator SporeHealOver(float each, int ticks, float gap, HeroineMotionProfile P)
        {
            for (int i = 0; i < ticks; i++)
            {
                yield return new WaitForSeconds(gap);
                if (_body == null || _body.IsDead) break;
                _body.Heal(each);
                SporeTicks++;
                var hf = HitFeedback.Instance;
                if (hf != null && P.SporeRingTickPuff > 0) hf.Burst(transform.position + Vector3.up * 0.4f, P.SporeRingTickPuff, P.SporeRingColor);
            }
            _sporeHeal = null;
        }

        internal void SporeClearForTest()
        {
            _sporeReadyAt = -1f;
            if (_sporeHeal != null) { StopCoroutine(_sporeHeal); _sporeHeal = null; }
        }
        internal bool SporeEnabledForTest => MP.SporeRingEnabled;
        internal float SporeBelowForTest => MP.SporeRingBelow;
        internal float SporeGapForTest => Mathf.Max(0.05f, MP.SporeRingSeconds) / Mathf.Clamp(MP.SporeRingTicks, 1, 30);
    }
}
