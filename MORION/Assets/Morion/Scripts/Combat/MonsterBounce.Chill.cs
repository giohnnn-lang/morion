using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_CHILL: while the ice nova's slow lasts (MonsterAI.ChillShare) the creature shivers (two detuned sines,
    // like the windup tremble, but quick and small), hunches lower and wider against the cold, and frost glints drift
    // down around it. All of it fades with the share as the slow runs out. Numbers: HitFeelData.Chill*.
    public partial class MonsterBounce
    {
        float _chillT, _frostCarry;
        ParticleSystem _frost;
        [System.NonSerialized] public float? ChillShareOverride;   // self-tests

        public float ChillShareNow { get; private set; }
        public float ChillShiverNow { get; private set; }
        public int FrostGlints { get; private set; }

        public static void ChillPose(HitFeelData D, float share, float t, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale, out float side)
        {
            side = 0f;
            if (share <= 0f) return;
            float n = TrembleWave(t, D.ChillShiverHz) * share;
            side = n * D.ChillShiverAmp;
            pos.x += side;
            euler.z += n * D.ChillShiverDeg;
            float h = Mathf.Clamp(D.ChillHunch, 0f, 0.5f) * share;
            scale.y *= 1f - h;
            scale.x *= 1f + h * 0.5f; scale.z *= 1f + h * 0.5f;
        }

        partial void StepChill(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var D = MonsterAI.Feel;
            float share = ChillShareOverride ?? (_ai != null ? _ai.ChillShare : 0f);
            ChillShareNow = share;
            if (share <= 0f) { _chillT = 0f; ChillShiverNow = 0f; _frostCarry = 0f; return; }
            _chillT += dt;
            ChillPose(D, share, _chillT, ref pos, ref euler, ref scale, out float side);
            ChillShiverNow = side;
            _frostCarry += Mathf.Max(0f, D.ChillFrostRate) * share * dt;
            int n = Mathf.FloorToInt(_frostCarry);
            if (n > 0) { _frostCarry -= n; EmitFrost(D, n); }
        }

        void EmitFrost(HitFeelData D, int n)
        {
            if (_frost == null)
            {
                var hf = HitFeedback.Instance;
                if (hf == null || hf.Data == null || hf.Data.SparkMaterial == null) return;
                var go = new GameObject("ChillFrost");
                go.transform.SetParent(transform, false);
                _frost = go.AddComponent<ParticleSystem>();
                _frost.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _frost.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = false; main.loop = false; main.maxParticles = 120;
                var em = _frost.emission; em.enabled = false;
                var shape = _frost.shape; shape.enabled = false;
                var sol = _frost.sizeOverLifetime; sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.2f)));
                var col = _frost.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                r.sharedMaterial = hf.Data.SparkMaterial;
                _frost.Play();
            }
            var body = GetComponent<Combatant>();
            Vector3 mid = body != null ? HitFeedback.HitPoint(body) : transform.position + Vector3.up * 0.6f;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector2 o = Random.insideUnitCircle * 0.6f;
                ep.position = mid + new Vector3(o.x, Random.Range(0f, 0.7f), o.y);
                ep.velocity = new Vector3(Random.Range(-0.1f, 0.1f), -Random.Range(0.2f, 0.5f), Random.Range(-0.1f, 0.1f));
                ep.startLifetime = Mathf.Max(0.05f, D.ChillFrostLife) * Random.Range(0.7f, 1.3f);
                ep.startSize = Mathf.Max(0.02f, D.ChillFrostSize) * Random.Range(0.6f, 1.4f);
                ep.startColor = D.ChillFrostColor;
                _frost.Emit(ep, 1);
            }
            FrostGlints += n;
        }
    }
}
