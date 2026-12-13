using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // ULT_PETALDRIFT: after her ultimate's bloom (Player.UltimateStrike) the light does not just switch off: for a
    // moment small glowing petals keep drifting down over the bloom's ground, fluttering a little as they fall and
    // fading before they land, so the field she just cleared stays bathed in it for a breath. Built in code (one
    // particle system, the spark material); it removes itself once the last petal is gone.
    // Numbers: HitFeelData.UltDrift*.
    public class PetalDrift : MonoBehaviour
    {
        public static int Spawned { get; private set; }
        public static PetalDrift Last { get; private set; }

        ParticleSystem _ps;
        HitFeelData _d;
        Vector3 _center;
        float _radius, _t, _owed;
        Color _a, _b;
        public int Emitted { get; private set; }
        public int Alive => _ps != null ? _ps.particleCount : 0;
        public float Age => _t;

        // Rule: how many petals should be out `t` seconds in, of `count` spread evenly over `emitSeconds`.
        public static int DueBy(float t, int count, float emitSeconds)
        {
            if (count <= 0 || t <= 0f) return 0;
            if (emitSeconds <= 0f || t >= emitSeconds) return count;
            return Mathf.Min(count, Mathf.FloorToInt(count * t / emitSeconds));
        }

        // How long it lives in all: the last petal leaves at emitSeconds and lives up to life x 1.2.
        public static float Lifetime(float emitSeconds, float life) => Mathf.Max(0f, emitSeconds) + Mathf.Max(0.05f, life) * 1.2f + 0.1f;

        public static PetalDrift Spawn(Vector3 center, float bloomRadius, Color a, Color b)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.UltDriftEnabled || D.UltDriftCount <= 0) return null;
            var go = new GameObject("PetalDrift");
            go.transform.position = center;
            var p = go.AddComponent<PetalDrift>();
            p._d = D; p._center = center; p._a = a; p._b = b;
            p._radius = Mathf.Max(0.5f, bloomRadius * Mathf.Clamp01(D.UltDriftRadiusShare));
            p.Build(D);
            Spawned++;
            Last = p;
            return p;
        }

        void Build(HitFeelData D)
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = false; main.maxParticles = Mathf.Clamp(D.UltDriftCount, 1, 400);
            main.gravityModifier = 0f;
            var em = _ps.emission; em.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var noise = _ps.noise;
            noise.enabled = D.UltDriftFlutter > 0f;
            noise.strength = Mathf.Max(0f, D.UltDriftFlutter);
            noise.frequency = 0.6f;
            noise.scrollSpeed = 0.4f;
            var rol = _ps.rotationOverLifetime; rol.enabled = true;
            rol.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (D.SparkMaterial != null) r.sharedMaterial = D.SparkMaterial;
            _ps.Play();
        }

        void Update()
        {
            if (_d == null || _ps == null) { Destroy(gameObject); return; }
            var D = _d;
            _t += Time.deltaTime;
            int due = DueBy(_t, D.UltDriftCount, D.UltDriftEmitSeconds);
            if (due > Emitted) Emit(due - Emitted, D);
            if (_t >= Lifetime(D.UltDriftEmitSeconds, D.UltDriftLife) && _ps.particleCount == 0) Destroy(gameObject);
            else if (_t >= Lifetime(D.UltDriftEmitSeconds, D.UltDriftLife) + 1f) Destroy(gameObject);   // never linger
        }

        void Emit(int n, HitFeelData D)
        {
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * _radius;
                ep.position = _center + new Vector3(o.x, Mathf.Max(0.3f, D.UltDriftHeight) * Random.Range(0.7f, 1.15f), o.y);
                Vector2 side = Random.insideUnitCircle * 0.2f;
                ep.velocity = new Vector3(side.x, -Mathf.Max(0.05f, D.UltDriftFall) * Random.Range(0.75f, 1.25f), side.y);
                ep.startLifetime = Mathf.Max(0.05f, D.UltDriftLife) * Random.Range(0.8f, 1.2f);
                ep.startSize = Mathf.Max(0.02f, D.UltDriftSize) * Random.Range(0.7f, 1.3f);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = Color.Lerp(_a, _b, Random.value);
                _ps.Emit(ep, 1);
            }
            Emitted += n;
        }
    }
}
