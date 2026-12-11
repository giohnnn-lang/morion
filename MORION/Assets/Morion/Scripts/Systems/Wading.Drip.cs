using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // After the heroine steps out of a pond, drops keep falling from her legs for a couple of seconds, fewer and
    // fewer until she is dry. Going back in tops it up again. Numbers: LookProfile.WadeDrip.
    public partial class Wading
    {
        Transform _hero;
        bool _dripWasIn;
        float _dripLeft, _dripDebt;

        public int Drips { get; private set; }
        public float DripLeft => _dripLeft;

        // Drops per second with `left` seconds of drip to go.
        public static float DripRateAt(LookProfile L, float left)
        {
            float s = Mathf.Max(0.05f, L.WadeDripSeconds);
            return Mathf.Max(0f, L.WadeDripRate) * Mathf.Clamp01(left / s);
        }

        // She starts dripping on the frame she steps out.
        public static bool StepsOut(bool wasIn, bool nowIn) => wasIn && !nowIn;

        internal void BeginDripForTest() => _dripLeft = Mathf.Max(0f, Look.WadeDripSeconds);

        partial void StepDrip(LookProfile L, float dt)
        {
            bool now = HeroInWater;
            if (StepsOut(_dripWasIn, now) && L.WadeDripEnabled) _dripLeft = Mathf.Max(0f, L.WadeDripSeconds);
            _dripWasIn = now;
            if (now || _dripLeft <= 0f || _hero == null || dt <= 0f) return;
            if (!L.WadeDripEnabled) { _dripLeft = 0f; return; }

            _dripDebt += DripRateAt(L, _dripLeft) * dt;
            _dripLeft = Mathf.Max(0f, _dripLeft - dt);
            int n = Mathf.FloorToInt(_dripDebt);
            if (n <= 0) return;
            _dripDebt -= n;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Vector3 p = _hero.position;
            for (int i = 0; i < n; i++)
            {
                var r = Random.insideUnitCircle * Mathf.Max(0f, L.WadeDripRadius);
                ep.position = p + new Vector3(r.x, Random.Range(0.08f, Mathf.Max(0.1f, L.WadeDripHeight)), r.y);
                ep.velocity = new Vector3(r.x * 0.5f, -Random.Range(0.2f, 0.6f), r.y * 0.5f);
                ep.startLifetime = Mathf.Max(0.05f, L.WadeDripLife) * Random.Range(0.8f, 1.2f);
                ep.startSize = L.WadeDropletSize * Mathf.Max(0f, L.WadeDripSize) * Random.Range(0.7f, 1.2f);
                ep.startColor = L.WadeDropletColor;
                ps.Emit(ep, 1);
                Drips++;
            }
        }
    }
}
