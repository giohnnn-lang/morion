using UnityEngine;

namespace Morion.Camera
{
    // ADR-001: third-person quarter-view follow. Fixed ~42deg pitch, mouse-drag orbit (limited), wheel zoom.
    public partial class QuarterViewCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 9f;
        public float PitchDegrees = 42f;
        public float YawDegrees = 0f;
        public float YawRadians => YawDegrees * Mathf.Deg2Rad;
        private float _shakeAmp, _shakeDur, _shakeEnd;
        public bool Shaking => Time.realtimeSinceStartup < _shakeEnd;

        // Real-time based so it still plays during hit stop. Stronger shakes override weaker ones.
        public void Shake(float amplitude, float duration)
        {
            float remaining = Shaking ? _shakeAmp * (_shakeEnd - Time.realtimeSinceStartup) / Mathf.Max(0.01f, _shakeDur) : 0f;
            if (amplitude < remaining) return;
            _shakeAmp = amplitude; _shakeDur = duration; _shakeEnd = Time.realtimeSinceStartup + duration;
            _shakeSeed = Random.Range(0f, 100f);   // each shake takes a different path through the noise
        }

        // Trees and houses standing between the camera and the player are drawn as shadow only.
        private Renderer[] _occluders;

        void HideOccluders()
        {
            if (_occluders == null)
            {
                var found = new System.Collections.Generic.List<Renderer>();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                    for (var t = r.transform; t != null; t = t.parent)
                        if (t.name.StartsWith("TreeHD_") || t.name.StartsWith("HouseHD") || t.name.StartsWith("RockHD_") || t.name == "CaveHD") { found.Add(r); break; }
                _occluders = found.ToArray();
            }
            Vector3 head = Target.position + Vector3.up * 0.9f;
            Vector3 toPlayer = head - transform.position;
            float reach = toPlayer.magnitude - 0.5f;
            var ray = new Ray(transform.position, toPlayer.normalized);
            foreach (var r in _occluders)
            {
                if (r == null) continue;
                var b = r.bounds;
                b.Expand(-0.15f * Mathf.Min(b.size.x, b.size.z));
                bool blocks = b.Contains(transform.position) || (b.IntersectRay(ray, out float hit) && hit < reach);
                r.shadowCastingMode = blocks ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        private Vector3 _focus, _focusVel, _lead, _leadVel, _lastTarget;
        private float _baseFov, _fovKick, _speedFov;
        public float SpeedFov => _speedFov;
        private UnityEngine.Camera _cam;

        // Brief zoom-in on strong hits.
        public void Punch(float degrees) { _fovKick = Mathf.Max(_fovKick, degrees); }

        // ---- feel: smooth shake + directional kick (tunables in HitFeelData.Camera.cs) ----------------------
        private Morion.Data.HitFeelData _feel;
        private Morion.Core.Spring _kx, _ky, _kz;
        private float _shakeSeed = 0f;
        Morion.Data.HitFeelData Feel
        {
            get
            {
                if (_feel == null) _feel = Resources.Load<Morion.Data.HitFeelData>("MorionFeel/HitFeel");
                if (_feel == null) _feel = ScriptableObject.CreateInstance<Morion.Data.HitFeelData>();
                return _feel;
            }
        }
        public Vector3 KickOffset => new Vector3(_kx.Value, _ky.Value, _kz.Value);

        // Jolt the camera along a world direction (e.g. the hit direction); springs back on real time.
        public void Kick(Vector3 worldDir, float meters)
        {
            if (meters <= 0f || worldDir.sqrMagnitude < 1e-6f) return;
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, Feel.KickHz);
            Vector3 v = worldDir.normalized * meters * w * 2f;   // peak offset ~ meters at damping 0.6
            _kx.Kick(v.x); _ky.Kick(v.y); _kz.Kick(v.z);
        }

        // Smooth noise in -1..1 (also used by the self-test).
        public static float ShakeNoise(float t, float hz, float seed) => Mathf.Clamp(Mathf.PerlinNoise(seed, t * hz) * 2f - 1f, -1f, 1f);

        void ApplyFeel()
        {
            var F = Feel;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
            {
                float hz = Mathf.Max(0.1f, F.KickHz), d = F.KickDamping;
                _kx.Step(0f, hz, d, dt); _ky.Step(0f, hz, d, dt); _kz.Step(0f, hz, d, dt);
                transform.position += KickOffset;
            }
            if (!Shaking) return;
            float k = (_shakeEnd - Time.realtimeSinceStartup) / Mathf.Max(0.01f, _shakeDur);
            if (!F.SmoothShake)
            {
                transform.position += (transform.right * (Random.value * 2f - 1f) + transform.up * (Random.value * 2f - 1f)) * _shakeAmp * k;
                return;
            }
            float t = Time.realtimeSinceStartup, e = k * k;   // ease out
            float nx = ShakeNoise(t, F.ShakeNoiseHz, _shakeSeed + 1.3f);
            float ny = ShakeNoise(t, F.ShakeNoiseHz, _shakeSeed + 7.9f);
            float nr = ShakeNoise(t, F.ShakeNoiseHz * 0.7f, _shakeSeed + 13.7f);
            transform.position += (transform.right * nx + transform.up * ny) * _shakeAmp * e;
            transform.rotation *= Quaternion.Euler(0f, 0f, nr * _shakeAmp * F.ShakeRollDegPerMeter * e);
        }

        void LateUpdate()
        {
            if (Target == null) return;
            if (_cam == null) { _cam = GetComponent<UnityEngine.Camera>(); if (_cam != null) _baseFov = _cam.fieldOfView; }
            if (!_framed) ApplyFraming(CurrentLook());
            if (_cam != null)
            {
                _fovKick = Mathf.MoveTowards(_fovKick, 0f, Time.unscaledDeltaTime * 14f);
                _cam.fieldOfView = _baseFov - _fovKick + _speedFov; // sprint widens FOV (updated below)
            }
            if (Input.GetMouseButton(1))
            {
                YawDegrees += Input.GetAxis("Mouse X") * 3f;
                PitchDegrees = Mathf.Clamp(PitchDegrees - Input.GetAxis("Mouse Y") * 2f, 25f, 60f);
            }
            if (Input.GetKey(KeyCode.Q)) YawDegrees -= 90f * Time.deltaTime;
            if (Input.GetKey(KeyCode.E) && !Input.GetKey(KeyCode.LeftControl)) { /* E is interact; orbit only with RMB */ }
            Distance = Mathf.Clamp(Distance - Input.GetAxis("Mouse ScrollWheel") * 2f, 5f, 15f);

            Quaternion rot = Quaternion.Euler(PitchDegrees, YawDegrees, 0f);
            // look slightly ahead of where the player is going; only a real warp (12 m+ in one frame, e.g. respawn) cuts;
            // dashes and dodges sweep smoothly even through a slow frame
            Vector3 moved = Target.position - _lastTarget;
            _lastTarget = Target.position;
            if (moved.sqrMagnitude > 144f) { _focus = Target.position; _lead = _focusVel = _leadVel = Vector3.zero; _speedFov = 0f; }
            else if (Time.deltaTime > 0.0001f)
            {
                moved.y = 0f;
                float tgtSpeed = moved.magnitude / Time.deltaTime;
                float wantFov = Mathf.Clamp01((tgtSpeed - 2.5f) / 3f) * 5f; // widens only near sprint/dodge speeds
                _speedFov = Mathf.Lerp(_speedFov, wantFov, 1f - Mathf.Exp(-6f * Time.deltaTime));
                Vector3 wanted = Vector3.ClampMagnitude(moved / Time.deltaTime * 0.22f, 1.2f);
                _lead = Vector3.SmoothDamp(_lead, wanted, ref _leadVel, 0.35f);
                _focus = Vector3.SmoothDamp(_focus, Target.position, ref _focusVel, 0.12f);
            }
            Vector3 look = _focus + _lead + Vector3.up * 1.0f;
            transform.position = look + rot * Vector3.back * Distance;
            transform.rotation = rot;
            HideOccluders();
            ApplyFeel();
        }

        public void Snap()
        {
            if (Target == null) return;
            Quaternion rot = Quaternion.Euler(PitchDegrees, YawDegrees, 0f);
            _focus = _lastTarget = Target.position;
            _lead = _focusVel = _leadVel = Vector3.zero;
            transform.position = _focus + Vector3.up * 1.0f + rot * Vector3.back * Distance;
            transform.rotation = rot;
            if (Application.isPlaying) HideOccluders();
        }
    }
}
