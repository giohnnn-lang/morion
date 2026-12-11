using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Morion.Combat;

namespace Morion.Systems
{
    // Soft far blur (Gaussian depth of field) keyed to the heroine: sharp around her, the far field melts
    // away, a tilt-shift / diorama feel for the high quarter-view camera. Works on the runtime profile copy.
    // Tunables: LookProfile (Dof*).
    public partial class LookDirector
    {
        DepthOfField _dof;
        Transform _dofTarget;
        float _dofFocus = -1f, _dofTargetScan;

        public float DofStart => _dof != null ? _dof.gaussianStart.value : 0f;
        public float DofEnd => _dof != null ? _dof.gaussianEnd.value : 0f;
        public bool DofActive => _dof != null && _dof.active && _dof.mode.value == DepthOfFieldMode.Gaussian;
        public float DofFocusDistance => _dofFocus;

        partial void BindDof(VolumeProfile p)
        {
            _dof = null;
            _dofFocus = -1f;
            if (!Data.DofEnabled) return;
            _dof = Get<DepthOfField>(p);
            _dof.mode.Override(DepthOfFieldMode.Gaussian);
        }

        partial void StepDof(float dt)
        {
            var D = Data;
            if (_dof == null)
            {
                if (D.DofEnabled && RuntimeProfile != null) BindDof(RuntimeProfile);
                if (_dof == null) return;
            }
            if (!D.DofEnabled) { _dof.mode.Override(DepthOfFieldMode.Off); return; }
            _dof.mode.Override(DepthOfFieldMode.Gaussian);

            var cam = UnityEngine.Camera.main;
            if (cam == null) return;
            _dofTargetScan -= dt;
            if (_dofTarget == null && _dofTargetScan <= 0f)
            {
                _dofTargetScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _dofTarget = c.transform; break; }
            }
            float want = _dofTarget != null ? Vector3.Distance(cam.transform.position, _dofTarget.position + Vector3.up * 0.8f) : 10f;
            _dofFocus = _dofFocus < 0f ? want : Mathf.Lerp(_dofFocus, want, 1f - Mathf.Exp(-dt * Mathf.Max(0.1f, D.DofFollow)));
            float start = _dofFocus + Mathf.Max(0f, D.DofStartPastFocus);
            _dof.gaussianStart.Override(start);
            _dof.gaussianEnd.Override(start + Mathf.Max(0.5f, D.DofRamp));
            _dof.gaussianMaxRadius.Override(Mathf.Clamp(D.DofMaxRadius, 0.5f, 1.5f));
            _dof.highQualitySampling.Override(D.DofHighQuality);
        }
    }
}
