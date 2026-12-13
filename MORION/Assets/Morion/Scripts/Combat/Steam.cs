using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_STEAM: fire meeting frost. A fireball on a creature chilled by the ice nova (MonsterAI.ChillShare) bursts
    // into steam: a bonus critical hit of SteamBurstShare of the fireball's hit, a cloud of steam, a ring on the
    // ground, a camera shake and "증기 폭발"; the chill ends. The ice nova on a burning creature (Combat/Burning)
    // puts the fire out with a hiss of steam ("치익"). Numbers: HitFeelData.Steam*.
    public class Steam : MonoBehaviour
    {
        public static int Bursts { get; private set; }
        public static int Douses { get; private set; }
        public static int PuffsMade { get; private set; }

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

        // Pure rules.
        public static bool BurstDue(bool enabled, float chillShare, bool alive) => enabled && alive && chillShare > 0f;
        public static float BurstDamage(float hit, float share) => Mathf.Max(1f, hit * Mathf.Max(0f, share));

        // Fireball reached `c` (already hit for `hit`): burst into steam if it is chilled. True when it burst.
        public static bool TryBurst(Combatant c, float hit)
        {
            var D = F;
            if (c == null || c.IsPlayer) return false;
            var ai = c.GetComponent<MonsterAI>();
            if (!BurstDue(D.SteamEnabled, ai != null ? ai.ChillShare : 0f, !c.IsDead)) return false;
            if (ai != null) ai.SlowUntil = Time.time;   // the frost boils off
            Burst(c, hit, D);
            return true;
        }

        internal static void Burst(Combatant c, float hit, HitFeelData D)
        {
            Bursts++;
            Vector3 mid = HitFeedback.HitPoint(c);
            Puff(mid, D.SteamBurstPuffs, D, 1.6f);
            CombatFx.Ring(c.transform.position, D.SteamColor, D.SteamRingRadius);
            var hf = HitFeedback.Instance;
            if (hf != null && D.SteamBurstShake > 0f) hf.ShakeCamera(D.SteamBurstShake);
            if (!string.IsNullOrEmpty(D.SteamBurstText)) DamageNumber.Show(mid + Vector3.up * 1.3f, D.SteamBurstText, DamageNumber.NumberKind.Crit);
            var her = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            Vector3 from = her != null ? c.transform.position - her.transform.position : Vector3.zero;
            float dealt = c.TakeDamage(BurstDamage(hit, D.SteamBurstShare), from, D.SteamBurstKnock, true);
            DamageNumber.Show(mid + Vector3.up * 0.7f, Mathf.RoundToInt(dealt).ToString(), DamageNumber.NumberKind.Crit);
        }

        // The ice nova reached `c`: put out its fire. True when there was one.
        public static bool TryDouse(Combatant c)
        {
            var D = F;
            if (c == null || !D.SteamEnabled) return false;
            var b = c.GetComponent<Burning>();
            if (b == null || !b.Lit) return false;
            b.Douse();
            Douses++;
            Vector3 mid = HitFeedback.HitPoint(c);
            Puff(mid, D.SteamDousePuffs, D, 1f);
            if (!string.IsNullOrEmpty(D.SteamDouseText)) DamageNumber.Show(mid + Vector3.up * 1.1f, D.SteamDouseText, DamageNumber.NumberKind.Guard);
            return true;
        }

        internal static void Puff(Vector3 at, int n, HitFeelData D, float spread)
        {
            if (n <= 0) return;
            var go = new GameObject("SteamPuff");
            go.transform.position = at;
            var s = go.AddComponent<Steam>();
            s.Build(n, D, spread);
        }

        ParticleSystem _ps;
        float _life;

        void Build(int n, HitFeelData D, float spread)
        {
            var hf = HitFeedback.Instance;
            _life = Mathf.Max(0.1f, D.SteamPuffLife) * 1.4f + 0.1f;
            if (hf == null || hf.Data == null || hf.Data.SparkMaterial == null) return;
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = false; main.maxParticles = Mathf.Max(8, n);
            main.gravityModifier = -0.05f;
            var em = _ps.emission; em.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var drag = _ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.2f;
            var sol = _ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.4f, 1f), new Keyframe(1f, 1.5f)));
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = gameObject.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = hf.Data.SparkMaterial;
            _ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = Random.insideUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.5f;
                ep.position = transform.position + Random.insideUnitSphere * 0.25f;
                ep.velocity = dir * spread * 2.2f + Vector3.up * Mathf.Max(0f, D.SteamRise) * Random.Range(0.6f, 1.2f);
                ep.startLifetime = Mathf.Max(0.1f, D.SteamPuffLife) * Random.Range(0.7f, 1.2f);
                ep.startSize = Mathf.Max(0.05f, D.SteamPuffSize) * Random.Range(0.6f, 1.3f);
                ep.startColor = D.SteamColor;
                _ps.Emit(ep, 1);
            }
            PuffsMade += n;
        }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
