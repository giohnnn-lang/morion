using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // COMBAT_FIREARROW: an arrow of her multi-shot that flies past a burning creature catches its flame: it turns to
    // fire (glow, trail and embers), and the next creature it strikes bursts into flame and starts burning, as if hit
    // for the larger of the arrow's damage and a share of the source's heat. The burning creature it caught from is
    // not lit again by it. The burn it lights is off in the automated runs (tests turn it on).
    // Numbers: HitFeelData.FireArrow*.
    public partial class SkillCaster
    {
        public int FireArrowsCaught { get; private set; }
        public int FireArrowsLit { get; private set; }
        internal static bool FireArrowLiveForTest;
        internal static bool FireArrowLive => MonsterAI.AutoRuns || FireArrowLiveForTest;

        Burning[] _faBurning = new Burning[0];
        int _faFrame = -1;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool ArrowCatches(HitFeelData D, bool multiShot, bool alreadyFire, Vector3 arrow, Vector3 burningChest)
            => D != null && D.FireArrowEnabled && multiShot && !alreadyFire && Vector3.Distance(arrow, burningChest) <= Mathf.Max(0f, D.FireArrowCatchRadius);

        public static float ArrowBurnHit(HitFeelData D, float arrowDealt, float sourceHeat)
            => Mathf.Max(arrowDealt, sourceHeat * Mathf.Max(0f, D != null ? D.FireArrowHeatShare : 0f));

        // ---- running ------------------------------------------------------------------------------------------
        partial void ArrowCatchFire(Proj p)
        {
            var D = MonsterAI.Feel;
            if (p == null || p.Fire || p.T == null || p.Skill == null || p.Skill.Kind != SkillKind.MultiProjectile || !D.FireArrowEnabled) return;
            if (_faFrame != Time.frameCount) { _faFrame = Time.frameCount; _faBurning = FindObjectsByType<Burning>(FindObjectsInactive.Exclude); }
            foreach (var b in _faBurning)
            {
                if (b == null || !b.Lit) continue;
                var c = b.GetComponent<Combatant>();
                if (c == null || c.IsDead) continue;
                if (!ArrowCatches(D, true, false, p.T.position, c.transform.position + Vector3.up * 0.8f)) continue;
                LightArrow(p, c, b.Heat, D);
                return;
            }
        }

        void LightArrow(Proj p, Combatant from, float heat, HitFeelData D)
        {
            p.Fire = true; p.FireFrom = from; p.Heat = heat; p.Col = D.FireArrowColor;
            FireArrowsCaught++;
            foreach (var r in p.T.GetComponentsInChildren<Renderer>())
            {
                if (r is TrailRenderer tr) { tr.material = TrailMat(D.FireArrowColor); tr.time *= 1.6f; }
                else if (!(r is ParticleSystemRenderer)) r.sharedMaterial = GlowMat(D.FireArrowColor, 2.6f);
            }
            var em = p.T.GetComponent<ProjectileEmbers>();
            if (em != null) em.Tint = D.FireArrowColor;
            if (D.FireArrowCatchSparks > 0 && HitFeedback.Instance != null) HitFeedback.Instance.Burst(p.T.position, D.FireArrowCatchSparks, D.FireArrowColor);
        }

        partial void FireArrowHit(Proj p, Combatant c, float dealt)
        {
            if (p == null || !p.Fire || c == null) return;
            var D = MonsterAI.Feel;
            Vector3 at = p.T != null ? p.T.position : c.transform.position + Vector3.up * 0.8f;
            if (D.FireArrowHitSparks > 0 && HitFeedback.Instance != null) HitFeedback.Instance.Burst(at, D.FireArrowHitSparks, D.FireArrowColor);
            CombatFx.ImpactLight(at, D.FireArrowColor, 1.6f);
            if (c == p.FireFrom || c.IsDead || !FireArrowLive) return;
            bool was = c.GetComponent<Burning>() is Burning b0 && b0.Lit;
            if (Burning.Ignite(c, ArrowBurnHit(D, dealt, p.Heat)) == null) return;
            FireArrowsLit++;
            if (!was && !string.IsNullOrEmpty(D.FireArrowText))
                DamageNumber.Show(c.transform.position + Vector3.up * 2f, D.FireArrowText, DamageNumber.NumberKind.Crit);
        }

        // Self-tests: fly an arrow of `s` from `from` along `dir`, already on fire from `source` if given.
        internal void FireArrowForTest(SkillData s, Vector3 from, Vector3 dir, float dmg, Combatant source, float heat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FireArrowTest";
            go.transform.position = from; go.transform.localScale = Vector3.one * 0.15f;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            var p = new Proj { T = go.transform, Vel = dir.normalized * 18f, Dmg = dmg, LifeEnd = Time.time + 1f, Born = Time.time, Col = s != null ? s.EffectColor : Color.white, Skill = s };
            if (source != null) LightArrow(p, source, heat, MonsterAI.Feel);
            _projs.Add(p);
        }
        internal int ProjectilesInFlightForTest => _projs.Count;
    }
}
