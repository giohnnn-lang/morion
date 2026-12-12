using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_FIRESPREAD: a creature that falls while it is still burning (Combat/Burning) bursts into flame: a ring of
    // fire, a flash of light, a puff of sparks and "불길 번짐", and the creatures nearest to it (FireSpreadRadius, at most
    // FireSpreadMax) catch fire as if hit for FireSpreadShare of the hit that lit it. One that falls while burning that
    // way spreads it on again, so a pack can go up in a chain. Numbers: HitFeelData.FireSpread*.
    public static class FireSpread
    {
        public static int Spreads { get; private set; }
        public static int Caught { get; private set; }

        static HitFeelData F
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_fallback == null) _fallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _fallback;
            }
        }
        static HitFeelData _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Combatant.AnyDamaged -= OnAnyDamaged;
            Combatant.AnyDamaged += OnAnyDamaged;
        }

        // Pure rules.
        public static bool InReach(Vector3 from, Vector3 to, float radius) => radius > 0f && (to - from).sqrMagnitude <= radius * radius;
        public static float SpreadHeat(float heat, float share) => Mathf.Max(1f, heat * Mathf.Max(0f, share));

        internal static void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (!killed || c == null || c.IsPlayer) return;
            var b = c.GetComponent<Burning>();
            if (b == null || !b.Lit) return;
            Spread(c, b.Heat, F);
        }

        // `fallen` went down burning with `heat`: set the ones near it alight. Returns how many caught.
        internal static int Spread(Combatant fallen, float heat, HitFeelData D)
        {
            if (!D.FireSpreadEnabled || fallen == null) return 0;
            Spreads++;
            Vector3 at = fallen.transform.position;
            Vector3 mid = HitFeedback.HitPoint(fallen);
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (D.FireSpreadSparks > 0) hf.Burst(mid, D.FireSpreadSparks, D.FireSpreadColor);
                if (D.FireSpreadShake > 0f) hf.ShakeCamera(D.FireSpreadShake);
            }
            CombatFx.Ring(at, D.FireSpreadColor, Mathf.Max(0.5f, D.FireSpreadRadius));
            if (D.FireSpreadLight > 0f) CombatFx.ImpactLight(mid, D.FireSpreadColor, D.FireSpreadLight);
            if (!string.IsNullOrEmpty(D.FireSpreadText))
                DamageNumber.Show(mid + Vector3.up * 1.2f, D.FireSpreadText, DamageNumber.NumberKind.Crit)?.Tint(D.FireSpreadColor, 1f);

            var near = new List<Combatant>();
            foreach (var o in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (o != fallen && o != null && !o.IsDead && !o.IsPlayer && InReach(at, o.transform.position, D.FireSpreadRadius)) near.Add(o);
            near.Sort((p, q) => (p.transform.position - at).sqrMagnitude.CompareTo((q.transform.position - at).sqrMagnitude));
            int caught = 0, most = Mathf.Max(0, D.FireSpreadMax);
            float h = SpreadHeat(heat, D.FireSpreadShare);
            foreach (var o in near)
            {
                if (caught >= most) break;
                if (Burning.Ignite(o, h) == null) continue;
                caught++; Caught++;
                if (hf != null && D.FireSpreadCatchSparks > 0) hf.Burst(HitFeedback.HitPoint(o), D.FireSpreadCatchSparks, D.FireSpreadColor);
            }
            return caught;
        }
    }
}
