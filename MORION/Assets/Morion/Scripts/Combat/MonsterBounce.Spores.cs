using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Spores: a hit mushroom puffs a little cloud of pale spores off the top of its cap. They burst outward, slow to
    // a drift and fade, hanging in the air for a moment behind the fight; more on a crit, a big puff on the kill.
    // Own particle system (no gravity pull like the hit sparks), drawn with the spark material. Only for species
    // with ShroomDetails on. Numbers: CreatureMotionProfile.Spores.
    public partial class MonsterBounce
    {
        static ParticleSystem _spores;
        Renderer[] _sporeBody;

        public static int SporesEmitted { get; private set; }
        public static ParticleSystem SporeSystem => _spores;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootSpores()
        {
            Combatant.AnyDamaged -= SporesOnHit;
            Combatant.AnyDamaged += SporesOnHit;
        }

        // How many spores a hit throws.
        public static int SporeCountFor(CreatureMotionProfile P, bool crit, bool killed)
        {
            if (P == null || !P.ShroomDetails || !P.SporesEnabled) return 0;
            float mul = killed ? Mathf.Max(P.SporeKillMul, crit ? P.SporeCritMul : 1f) : crit ? P.SporeCritMul : 1f;
            return Mathf.Max(0, Mathf.RoundToInt(P.SporeCount * mul));
        }

        static void SporesOnHit(Combatant victim, float dmg, bool crit, bool killed)
        {
            if (victim == null || victim.IsPlayer || dmg <= 0f) return;
            var b = victim.GetComponent<MonsterBounce>();
            if (b != null && b.isActiveAndEnabled) b.SporePuff(crit, killed);
        }

        // Puff spores off the top of the body; returns how many.
        public int SporePuff(bool crit, bool killed)
        {
            var P = Profile;
            int n = SporeCountFor(P, crit, killed);
            if (n <= 0 || Visual == null) return 0;
            var ps = EnsureSpores();
            if (ps == null) return 0;
            SporeMaterial(ps);
            if (!ps.isPlaying) ps.Play();   // before Emit: Play() on a stopped system clears it
            Vector3 from = SporeOrigin(P);
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector2 flat = Random.insideUnitCircle.normalized;
                ep.position = from + new Vector3(flat.x, 0f, flat.y) * 0.05f;
                ep.velocity = new Vector3(flat.x, 0f, flat.y) * P.SporeSpeed * Random.Range(0.5f, 1.2f)
                              + Vector3.up * P.SporeRise * Random.Range(0.6f, 1.3f);
                ep.startLifetime = P.SporeLife * Random.Range(0.7f, 1.3f);
                ep.startSize = P.SporeSize * Random.Range(0.7f, 1.3f);
                ep.startColor = P.SporeColor;
                ps.Emit(ep, 1);
            }
            SporesEmitted += n;
            var main = ps.main; main.gravityModifier = P.SporeGravity;
            var drag = ps.limitVelocityOverLifetime; drag.drag = P.SporeDrag;
            return n;
        }

        // Near the top of the body: the bounds of its renderers, SporeFromHeight of the way up.
        Vector3 SporeOrigin(CreatureMotionProfile P)
        {
            if (_sporeBody == null) _sporeBody = Visual.GetComponentsInChildren<Renderer>();
            bool any = false; Bounds b = default;
            foreach (var r in _sporeBody)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return Visual.position + Vector3.up * 0.4f;
            return new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, P.SporeFromHeight), b.center.z);
        }

        static ParticleSystem EnsureSpores()
        {
            if (_spores != null) return _spores;
            var go = new GameObject("ShroomSpores");
            Object.DontDestroyOnLoad(go);
            _spores = go.AddComponent<ParticleSystem>();
            _spores.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _spores.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 256;
            var emission = _spores.emission; emission.enabled = false;
            var shape = _spores.shape; shape.enabled = false;
            var drag = _spores.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 100f; drag.drag = 1.6f;
            drag.multiplyDragByParticleSize = false;       // on by default: tiny spores would get next to no drag
            drag.multiplyDragByParticleVelocity = false;   // plain drag, so the slow-down follows SporeDrag
            var fade = _spores.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(g);
            go.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            return _spores;
        }

        // The hit sparks' soft round dot material, once HitFeedback has made it.
        static void SporeMaterial(ParticleSystem ps)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r == null || r.sharedMaterial != null) return;
            var sparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null
                ? HitFeedback.Instance.Sparks.GetComponent<ParticleSystemRenderer>() : null;
            if (sparks != null && sparks.sharedMaterial != null) r.sharedMaterial = sparks.sharedMaterial;
        }
    }
}
