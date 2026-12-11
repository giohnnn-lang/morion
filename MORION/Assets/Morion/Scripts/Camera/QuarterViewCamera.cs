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

        // Trees and houses standing between the camera and the player are drawn as shadow only
        // (QuarterViewCamera.Occlusion.cs: grouped per object, tighter test, hide/show delays).

        private Vector3 _focus, _focusVel, _lead, _leadVel, _lastTarget;
        private float _baseFov, _fovKick, _speedFov;
        public float SpeedFov => _speedFov;
        private UnityEngine.Camera _cam;

        // Brief zoom-in on strong hits.
        public void Punch(float degrees) { _fovKick = Mathf.Max(_fovKick, degrees); }
        public float FovKick => _fovKick;

        // Pure follow math (also used by the self-test).
        public static Vector3 LeadFor(Morion.Data.LookProfile L, Vector3 velocity) =>
            Vector3.ClampMagnitude(velocity * L.CamLeadPerSpeed, Mathf.Max(0f, L.CamLeadMax));
        public static float SpeedFovFor(Morion.Data.LookProfile L, float speed) =>
            Mathf.Clamp01((speed - L.CamSpeedFovFrom) / Mathf.Max(0.01f, L.CamSpeedFovRange)) * L.CamSpeedFovMax;
        public static float FovKickAfter(Morion.Data.LookProfile L, float kick, float dt)
        {
            if (!L.CamFovKickEase) return Mathf.MoveTowards(kick, 0f, dt * L.CamFovKickDecay);
            float k = kick * Mathf.Exp(-Mathf.Max(0.1f, L.CamFovKickEaseRate) * dt);
            return k < 0.02f ? 0f : k;
        }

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
        public int Kicks { get; private set; }   // read-out: kicks so far (the self-test waits out other kicks)

        // Jolt the camera along a world direction (e.g. the hit direction); springs back on real time.
        public void Kick(Vector3 worldDir, float meters)
        {
            if (meters <= 0f || worldDir.sqrMagnitude < 1e-6f) return;
            Kicks++;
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
            var L = CurrentLook();
            if (!_framed) ApplyFraming(L);
            if (_cam != null)
            {
                _fovKick = FovKickAfter(L, _fovKick, Time.unscaledDeltaTime);
                _cam.fieldOfView = _baseFov - _fovKick + _speedFov; // sprint widens FOV (updated below)
            }
            if (Input.GetMouseButton(1))
            {
                YawDegrees += Input.GetAxis("Mouse X") * L.CamOrbitDegPerMouse;
                PitchDegrees = Mathf.Clamp(PitchDegrees - Input.GetAxis("Mouse Y") * L.CamPitchPerMouse, L.CamPitchMin, L.CamPitchMax);
            }
            if (Input.GetKey(KeyCode.Q)) YawDegrees -= L.CamKeyYawSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.E) && !Input.GetKey(KeyCode.LeftControl)) { /* E is interact; orbit only with RMB */ }
            Distance = Mathf.Clamp(Distance - Input.GetAxis("Mouse ScrollWheel") * L.CamZoomStep, L.CamZoomMin, L.CamZoomMax);

            Quaternion rot = Quaternion.Euler(PitchDegrees, YawDegrees, 0f);
            // look slightly ahead of where the player is going; only a real warp (12 m+ in one frame, e.g. respawn) cuts;
            // dashes and dodges sweep smoothly even through a slow frame
            Vector3 moved = Target.position - _lastTarget;
            _lastTarget = Target.position;
            if (moved.sqrMagnitude > L.CamWarpDistance * L.CamWarpDistance) { _focus = Target.position; _lead = _focusVel = _leadVel = Vector3.zero; _speedFov = 0f; }
            else if (Time.deltaTime > 0.0001f)
            {
                moved.y = 0f;
                float tgtSpeed = moved.magnitude / Time.deltaTime;
                float wantFov = SpeedFovFor(L, tgtSpeed); // widens only near sprint/dodge speeds
                _speedFov = Mathf.Lerp(_speedFov, wantFov, 1f - Mathf.Exp(-L.CamSpeedFovRate * Time.deltaTime));
                Vector3 wanted = LeadFor(L, moved / Time.deltaTime);
                _lead = Vector3.SmoothDamp(_lead, wanted, ref _leadVel, Mathf.Max(0.01f, L.CamLeadSmoothTime));
                _focus = Vector3.SmoothDamp(_focus, Target.position, ref _focusVel, Mathf.Max(0.01f, L.CamFocusSmoothTime));
            }
            Vector3 look = _focus + _lead + StepCombatFrame() + Vector3.up * L.CamLookHeight;   // .Combat.cs: frame the fight
            transform.position = look + rot * Vector3.back * StepZoom();             // .Combat.cs: eased wheel zoom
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
            SnapCombatFrame();
            transform.position = _focus + Vector3.up * CurrentLook().CamLookHeight + rot * Vector3.back * Distance;
            transform.rotation = rot;
            if (Application.isPlaying) HideOccluders();
        }
    }
}
