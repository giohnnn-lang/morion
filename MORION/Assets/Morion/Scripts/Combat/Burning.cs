using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_BURN: a creature the fireball reaches keeps burning for BurnSeconds. Every BurnEvery it loses BurnShare
    // of the hit that lit it (at least BurnMin, never its last HP), a small orange number pops and a few embers fly;
    // meanwhile flames lick up from its body. Another fireball hit lights it again for the full time. It runs on game
    // time, so a hit stop or the pause menu holds it too. Ends early if the creature falls or vanishes.
    public partial class Burning : MonoBehaviour
    {
        public static int Ignites { get; private set; }
        public static int Ticks { get; private set; }
        public static int Alive { get; private set; }

        Combatant _c;
        MonsterAI _ai;
        ParticleSystem _ps;
        float _t, _tick, _hit, _carry;
        int _done;
        bool _ended;
        public int TicksDone => _done;
        public float TickDamage => TickDamageFor(_hit, F.BurnShare, F.BurnMin);
        public bool Lit => !_ended;
        public float Heat => _hit;   // the hit that lit it (FireSpread passes a share on)
        public int Lights { get; private set; }   // times lit (MonsterAI.BurnPanic rolls once per lighting)
        public int Flames { get; private set; }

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
        public static int TicksBy(float t, float every, float seconds)
        {
            if (every <= 0f || t < every) return 0;
            int most = Mathf.FloorToInt(seconds / every + 1e-4f);
            return Mathf.Min(most, Mathf.FloorToInt(t / every + 1e-4f));
        }
        public static float TickDamageFor(float hit, float share, float min) => Mathf.Max(min, hit * share);
        public static float FlameAt(float t, float seconds) => t < 0f || t >= seconds ? 0f : (t > seconds - 0.4f ? (seconds - t) / 0.4f : 1f);

        public static Burning Ignite(Combatant c, float hitDamage)
        {
            var D = F;
            if (c == null || c.IsDead || c.IsPlayer || !D.BurnEnabled || D.BurnSeconds <= 0f) return null;
            var b = c.GetComponent<Burning>();
            if (b == null || b._ended) { if (b != null) Destroy(b); b = c.gameObject.AddComponent<Burning>(); }
            b.Light(c, hitDamage);
            Ignites++;
            return b;
        }

        void Light(Combatant c, float hit)
        {
            if (_ps == null) { _c = c; _ai = c.GetComponent<MonsterAI>(); Build(); Alive++; }
            _hit = Mathf.Max(_hit, hit);   // the stronger hit counts
            Lights++;
            _t = 0f; _tick = 0f; _done = 0; _ended = false;
        }

        void Build()
        {
            var pgo = new GameObject("BurnFlames");
            pgo.transform.SetParent(transform, false);
            _ps = pgo.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 200;
            var em = _ps.emission; em.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var sol = _ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(Color.white, 0.35f), new GradientColorKey(new Color(0.6f, 0.25f, 0.1f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = pgo.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            _ps.Play();
        }

        void Emit(int n, float speedMul)
        {
            if (_ps == null || _c == null || n <= 0) return;
            var D = F;
            Vector3 mid = HitFeedback.HitPoint(_c);
            float rad = 0.35f;
            var cc = _c.GetComponent<CharacterController>();
            if (cc != null) rad = Mathf.Max(0.15f, cc.radius * _c.transform.lossyScale.x * 0.8f);
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * rad;
                ep.position = mid + new Vector3(o.x, Random.Range(-0.35f, 0.35f), o.y);
                Vector2 side = Random.insideUnitCircle * 0.25f * speedMul;
                ep.velocity = new Vector3(side.x, Mathf.Max(0.1f, D.BurnRise) * Random.Range(0.7f, 1.2f) * speedMul, side.y);
                ep.startLifetime = Mathf.Max(0.05f, D.BurnLife) * Random.Range(0.7f, 1.2f);
                ep.startSize = Mathf.Max(0.03f, D.BurnSize) * Random.Range(0.6f, 1.3f);
                ep.startColor = D.BurnColor;
                _ps.Emit(ep, 1);
            }
            Flames += n;
        }

        void Update()
        {
            var D = F;
            float dt = Time.deltaTime;
            if (_ended)
            {
                _t += dt;
                if (_t > Mathf.Max(0.05f, D.BurnLife) * 1.4f) Destroy(this);
                return;
            }
            bool gone = _c == null || _c.IsDead || (_ai != null && _ai.Vanished);
            _t += dt;
            float seconds = Mathf.Max(0.05f, D.BurnSeconds);
            if (!gone)
            {
                StepWet(dt, ref seconds);   // Burning.Wet: rain shortens it, water puts it out
                if (_ended) return;
                _carry += Mathf.Max(0f, D.BurnRate) * FlameAt(_t, seconds) * dt;
                int n = Mathf.FloorToInt(_carry);
                if (n > 0) { _carry -= n; Emit(n, 1f); }
                int due = TicksBy(_t, D.BurnEvery, seconds);
                while (_done < due) { _done++; Tick(D); }
            }
            if (gone || _t >= seconds) { _ended = true; _t = 0f; }
        }

        void Tick(HitFeelData D)
        {
            float took = _c.TakeBurn(TickDamageFor(_hit, D.BurnShare, D.BurnMin));
            Ticks++;
            Emit(Mathf.Max(0, D.BurnTickEmbers), 1.8f);
            if (D.BurnNumbers && took > 0f)
            {
                var n = DamageNumber.Show(HitFeedback.HitPoint(_c) + Vector3.up * 0.9f, Mathf.Max(1, Mathf.RoundToInt(took)).ToString(), DamageNumber.NumberKind.Normal);
                if (n != null) n.Tint(D.BurnNumberColor, D.BurnNumberSize);
            }
        }

        partial void StepWet(float dt, ref float seconds);

        // The ice nova puts the fire out (Combat/Steam): no more ticks, the flames die down.
        internal void Douse() { if (!_ended) { _ended = true; _t = 0f; } }

        void OnDestroy()
        {
            if (_ps != null) { Destroy(_ps.gameObject); Alive = Mathf.Max(0, Alive - 1); }
        }
    }
}
