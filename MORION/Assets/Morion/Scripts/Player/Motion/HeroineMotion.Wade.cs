using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Wading: in pond water she leans into her steps with her shoulders a little up for balance; once she steps out
    // after a while in it she gives a quick side-to-side shake to shed the water. Numbers: HeroineMotionProfile.Wade.
    public partial class HeroineMotion
    {
        float _wadeW, _wadeIn, _wadeShakeT = -1f, _wadeShakeAir;

        public float WadeWeight => _wadeW;
        public int WadeShakes { get; private set; }
        public int WadeShakeCuts { get; private set; }
        public float WadeShakeNow { get; private set; }   // signed chest twist this frame (deg)
        public bool WadeShaking => _wadeShakeT >= 0f;
        [System.NonSerialized] public bool? WadeInWaterOverride;   // self-tests: pretend she is (or is not) in water

        // Due on the frame she leaves the water after at least minIn seconds in it.
        public static bool WadeShakeDue(bool enabled, bool wasIn, bool inNow, float secondsIn, float minIn)
            => enabled && wasIn && !inNow && secondsIn >= minIn;

        // Signed twist share at u = 0..1 through the shake: zero at both ends, peak 1 in the middle.
        public static float WadeShakeCurve(float u, float hz, float seconds)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float env = Mathf.Sin(u * Mathf.PI);
            return env * Mathf.Sin(u * Mathf.Max(0.05f, seconds) * hz * Mathf.PI * 2f);
        }

        public void WadeShakeNowForTest() { _wadeShakeT = 0f; _wadeShakeAir = 0f; WadeShakes++; }

        partial void StepWade(float dt)
        {
            var P = Profile;
            WadeShakeNow = 0f;
            bool inNow = P.WadeEnabled && (WadeInWaterOverride ?? Morion.Systems.Wading.InWater(_root.position));
            bool wasIn = _wadeIn > 0f;
            if (WadeShakeDue(P.WadeEnabled, wasIn, inNow, _wadeIn, P.WadeShakeMinSeconds) && _wadeShakeT < 0f)
            { _wadeShakeT = 0f; _wadeShakeAir = 0f; WadeShakes++; }
            _wadeIn = inNow ? _wadeIn + dt : 0f;
            _wadeW = Mathf.MoveTowards(_wadeW, inNow ? 1f : 0f, dt * Mathf.Max(0.1f, P.WadeEaseRate));

            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (_wadeW > 1e-3f)
            {
                float lean = P.WadeLeanDeg * _wadeW * Mathf.Clamp01(_speed / Mathf.Max(0.1f, P.WadeLeanSpeed));
                float shoulder = P.WadeShoulderDeg * _wadeW;
                if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(lean, right) * chestBone.rotation;
                if (_head != null) _head.rotation = Quaternion.AngleAxis(-lean * 0.6f, right) * _head.rotation;
                if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
                if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
            }

            if (_wadeShakeT < 0f) return;
            _wadeShakeT += dt;
            float u = _wadeShakeT / Mathf.Max(0.1f, P.WadeShakeSeconds);
            if (u >= 1f) { _wadeShakeT = -1f; return; }
            // The controller's grounded flag flickers on flat ground: only a real hop or fall cuts the shake.
            _wadeShakeAir = _grounded ? 0f : _wadeShakeAir + dt;
            if (_wadeShakeAir > P.WadeShakeAirCut || (_ctl != null && _ctl.IsDodging)) { _wadeShakeT = -1f; WadeShakeCuts++; return; }
            float twist = WadeShakeCurve(u, P.WadeShakeHz, P.WadeShakeSeconds) * P.WadeShakeDeg;
            WadeShakeNow = twist;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(twist, up) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-twist * 0.5f, up) * _head.rotation;
            float lift = Mathf.Abs(twist) * 0.4f;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(lift, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(lift, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
