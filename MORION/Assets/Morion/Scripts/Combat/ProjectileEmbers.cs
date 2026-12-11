using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Put on a skill projectile (SkillCaster.SpawnProjectile): sheds small glowing embers along its flight through
    // HitFeedback's spark particles (left hanging behind it, drifting up a little), and makes its core and halo
    // flicker so the comet feels alive. Works out its velocity from how it moved. Tunables: LookProfile.ProjEmber*.
    public class ProjectileEmbers : MonoBehaviour
    {
        public Color Tint = Color.white;
        public int Emitted { get; private set; }
        public float CoreScaleNow => _core != null && _coreBase.z > 1e-5f ? _core.localScale.z / _coreBase.z : 1f;

        Transform _core, _halo;
        Vector3 _coreBase, _haloBase, _last;
        float _carry, _seed;
        bool _started;

        void Start()
        {
            _core = transform.Find("Core"); _halo = transform.Find("Halo");
            if (_core != null) _coreBase = _core.localScale;
            if (_halo != null) _haloBase = _halo.localScale;
            _last = transform.position;
            _seed = Random.value * 10f;
            _started = true;
        }

        void Update()
        {
            if (!_started) return;
            var L = Morion.UiSkin.Look;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            Vector3 vel = dt > 1e-5f ? (pos - _last) / dt : Vector3.zero;
            if (!L.ProjEmbersEnabled) { _last = pos; return; }

            // flicker: two detuned sines so it never looks like a clean pulse
            float t = Time.time * Mathf.Max(0.1f, L.ProjFlickerHz) + _seed;
            float f = 1f + L.ProjFlicker * (0.6f * Mathf.Sin(t) + 0.4f * Mathf.Sin(t * 2.37f + 1.3f));
            if (_core != null) _core.localScale = new Vector3(_coreBase.x * f, _coreBase.y * f, _coreBase.z * (2f - f * 0.5f - 0.5f));
            if (_halo != null) _halo.localScale = _haloBase * (1f + (f - 1f) * 1.6f);

            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) { _last = pos; return; }
            _carry += Mathf.Max(0f, L.ProjEmberRate) * dt;
            int n = Mathf.FloorToInt(_carry);
            if (n <= 0) { _last = pos; return; }
            _carry -= n;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            var col = Color.Lerp(Tint, Color.white, L.ProjEmberWhite);
            for (int i = 0; i < n; i++)
            {
                // spread along the stretch covered this frame so a fast comet leaves a line, not clumps
                float along = (i + Random.value) / n;
                ep.position = Vector3.Lerp(_last, pos, along) + Random.insideUnitSphere * 0.08f;
                ep.velocity = vel * L.ProjEmberCarry + Random.insideUnitSphere * L.ProjEmberSpread + Vector3.up * L.ProjEmberRise;
                ep.startLifetime = L.ProjEmberLife * Random.Range(0.6f, 1.2f);
                ep.startSize = L.ProjEmberSize * Random.Range(0.6f, 1.2f);
                ep.startColor = col;
                ps.Emit(ep, 1);
                Emitted++;
            }
            _last = pos;
        }
    }
}
