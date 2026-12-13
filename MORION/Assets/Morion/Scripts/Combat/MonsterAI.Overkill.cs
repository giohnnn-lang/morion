using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_OVERKILL: when her killing blow deals far more than the creature had left, it is blasted off: it flies
    // further, hops higher and spins harder on its way out, with a burst of sparks, a ring, a flash and a word where
    // it was struck. The boss never flies. Purely visual. Numbers: LookProfile.Overkill*.
    public partial class MonsterAI
    {
        public float LastOverkillWeight { get; private set; }
        public static int Overkills { get; private set; }

        // 0 below the threshold, 1 at full, eased in between (shares of its full health past zero).
        public static float OverkillWeight(LookProfile L, float overkill, float maxHp)
        {
            if (L == null || !L.OverkillEnabled || maxHp <= 0f || overkill <= 0f) return 0f;
            float s = overkill / maxHp, a = Mathf.Max(0f, L.OverkillShare), b = Mathf.Max(a + 0.01f, L.OverkillFull);
            if (s < a) return 0f;
            float k = Mathf.Clamp01((s - a) / (b - a));
            return k * k * (3f - 2f * k);
        }

        public static void OverkillScale(LookProfile L, float k, ref float travel, ref float hop, ref float spin)
        {
            if (L == null || k <= 0f) return;
            travel *= Mathf.Lerp(1f, Mathf.Max(1f, L.OverkillTravelMul), k);
            hop *= Mathf.Lerp(1f, Mathf.Max(1f, L.OverkillHopMul), k);
            spin += Mathf.Max(0f, L.OverkillSpin) * k;
        }

        partial void OverkillDeath(bool boss, ref float travel, ref float hop, ref float spin)
        {
            var L = Morion.UiSkin.Look;
            float k = boss || _body == null ? 0f : OverkillWeight(L, _body.LastOverkill, _body.MaxHP);
            LastOverkillWeight = k;
            if (k <= 0f) return;
            OverkillScale(L, k, ref travel, ref hop, ref spin);
            Overkills++;
            Vector3 at = transform.position;
            var hf = HitFeedback.Instance;
            if (hf != null && L.OverkillSparks > 0) hf.Burst(at + Vector3.up * 0.5f, Mathf.RoundToInt(L.OverkillSparks * Mathf.Lerp(0.5f, 1f, k)), L.OverkillColor);
            if (L.OverkillRing > 0f) CombatFx.Ring(at, L.OverkillColor, L.OverkillRing * Mathf.Lerp(0.6f, 1f, k));
            if (L.OverkillLight > 0f) CombatFx.ImpactLight(at + Vector3.up * 0.6f, L.OverkillColor, L.OverkillLight * k);
            if (k >= 0.5f && !string.IsNullOrEmpty(L.OverkillText))
                DamageNumber.Show(at + Vector3.up * 1.6f, L.OverkillText, DamageNumber.NumberKind.Crit);
        }
    }
}
