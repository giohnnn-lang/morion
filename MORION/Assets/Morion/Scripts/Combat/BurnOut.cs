using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // FX_BURNOUT: a creature that falls while it is still on fire leaves the fire's end behind where it lands: a
    // handful of glowing embers kick up as it hits the ground, then a thin curl of pale smoke keeps rising from the
    // spot, swelling and fading as it climbs, thinning away over a couple of seconds, with the odd late ember
    // drifting up. If it falls into pond water instead, the fire dies in a hiss of steam. Game time.
    // Numbers: HitFeelData.BurnOut*.
    public class BurnOut : MonoBehaviour
    {
        public static int Spawned { get; private set; }
        public static int Hisses { get; private set; }
        public static BurnOut Last { get; private set; }
        public int Wisps { get; private set; }
        public int Embers { get; private set; }
        public float Age => _age;
        public float Life => _life;

        HitFeelData _d;
        ParticleSystem _ps;
        float _age, _life, _carry, _emberCarry;

        static HitFeelData F
        {
            get { var hf = HitFeedback.Instance; return hf != null && hf.Data != null ? hf.Data : MonsterAI.Feel; }
        }

        // ---- pure rules ----
        // Does this fall leave a burn-out? Only a creature still lit when it fell, and not the boss.
        public static bool Due(bool enabled, bool lit, bool boss) => enabled && lit && !boss;

        // Smoke wisps per second `age` s in: the set rate at first, thinning to nothing by `life` (eased, so it
        // lingers as a thin thread near the end).
        public static float SmokeRate(float rate, float age, float life)
        {
            float l = Mathf.Max(0.1f, life);
            if (age < 0f || age >= l) return 0f;
            float k = 1f - age / l;
            return Mathf.Max(0f, rate) * k * k;
        }

        // Late embers per second: a small share of the smoke's rate.
        public static float EmberRate(float smokeRate, float share) => Mathf.Max(0f, smokeRate) * Mathf.Clamp01(share);

        // ---- making one ----
        // Where a burning creature landed: dry ground gets the burn-out, pond water a hiss of steam.
        public static BurnOut At(Vector3 land, bool inWater)
        {
            var D = F;
            if (D == null || !D.BurnOutEnabled) return null;
            if (inWater)
            {
                Steam.Puff(land + Vector3.up * 0.25f, Mathf.Max(1, D.BurnOutHissPuffs), D, 0.4f);
                Hisses++;
                return null;
            }
            var go = new GameObject("BurnOut");
            go.transform.position = land + Vector3.up * 0.1f;
            var b = go.AddComponent<BurnOut>();
            b._d = D;
            b._life = Mathf.Max(0.2f, D.BurnOutSeconds);
            b.Build();
            b.KickEmbers(Mathf.Max(0, D.BurnOutEmbers));
            Spawned++;
            Last = b;
            return b;
        }

        void Build()
        {
            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || hf.Data.SparkMaterial == null) return;
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 96;
            main.gravityModifier = -0.02f;
            var em = _ps.emission; em.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var noise = _ps.noise; noise.enabled = true; noise.frequency = 0.5f; noise.scrollSpeed = 0.3f; noise.strength = Mathf.Max(0f, _d.BurnOutSmokeWander);
            var drag = _ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 0.8f;
            var sol = _ps.sizeOverLifetime; sol.enabled = true;   // smoke swells as it climbs
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.8f)));
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = gameObject.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = hf.Data.SparkMaterial;
            _ps.Play();
        }

        void KickEmbers(int n)
        {
            if (n <= 0) return;
            var hm = HitMatter.Instance;
            if (hm == null) return;
            var D = _d;
            if (hm.BurnOutEmberEmit(transform.position, n, D.BurnOutEmberRise, D.BurnOutEmberLife, D.BurnOutEmberSize, D.BurnOutEmberColor)) Embers += n;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _life + Mathf.Max(0.1f, _d.BurnOutSmokeLife) * 1.3f) { Destroy(gameObject); return; }
            float rate = SmokeRate(_d.BurnOutSmokeRate, _age, _life);
            int n = IcePatch.IceMistTake(ref _carry, rate, dt);   // the same whole-wisps-with-carry rule as the ice mist
            if (n > 0 && _ps != null)
            {
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Random.insideUnitCircle * 0.12f;
                    ep.position = transform.position + new Vector3(d.x, 0f, d.y);
                    ep.velocity = new Vector3(d.x, 0f, d.y) * 0.8f + Vector3.up * Mathf.Max(0f, _d.BurnOutSmokeRise) * Random.Range(0.75f, 1.2f);
                    ep.startLifetime = Mathf.Max(0.1f, _d.BurnOutSmokeLife) * Random.Range(0.8f, 1.2f);
                    ep.startSize = Mathf.Max(0.02f, _d.BurnOutSmokeSize) * Random.Range(0.7f, 1.3f);
                    ep.startColor = _d.BurnOutSmokeColor;
                    _ps.Emit(ep, 1);
                }
                Wisps += n;
            }
            int e = IcePatch.IceMistTake(ref _emberCarry, EmberRate(rate, _d.BurnOutLateEmberShare), dt);
            if (e > 0) KickEmbers(e);
        }

        void OnDestroy() { if (Last == this) Last = null; }

        internal void AgeForTest(float age) { _age = Mathf.Max(0f, age); }
    }
}
