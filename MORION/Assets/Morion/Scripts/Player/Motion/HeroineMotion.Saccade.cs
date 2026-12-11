using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Eye darts: real eyes never glide, they jump to a spot and hold it. Every 0.6-2.2 s her eyes dart to a new
    // small offset (wider while nothing holds her attention, tiny around whatever she looks at), quickly,
    // on top of the Look layer. A wide dart may bring a blink (HeroineMotion.Blink, if present).
    // Numbers: HeroineMotionProfile.Saccade.
    public partial class HeroineMotion
    {
        float _sacYaw, _sacPitch, _sacToYaw, _sacToPitch, _sacNext = -1f;

        public int Darts { get; private set; }
        public float DartYaw => _sacYaw;
        public float DartPitch => _sacPitch;
        public Vector2 DartTo => new Vector2(_sacToYaw, _sacToPitch);

        // Self-test: dart to this offset now and hold it for 2 s.
        public void DartForTest(float yaw, float pitch) { _sacToYaw = yaw; _sacToPitch = pitch; _sacNext = Time.time + 2f; Darts++; }

        // New dart offset (deg) from two random 0..1 numbers.
        public static Vector2 DartTarget(bool fixated, float r1, float r2, HeroineMotionProfile P)
        {
            float yr = fixated ? P.SaccadeFixYaw : P.SaccadeYaw, pr = fixated ? P.SaccadeFixPitch : P.SaccadePitch;
            return new Vector2((r1 * 2f - 1f) * yr, (r2 * 2f - 1f) * pr);
        }

        public static bool DartIsWide(Vector2 from, Vector2 to, float minDeg) => (to - from).magnitude >= minDeg;

        partial void StepSaccade(float dt)
        {
            var P = Profile;
            if (!P.SaccadeEnabled || (_lEye == null && _rEye == null)) return;
            float now = Time.time;
            float min = Mathf.Max(0.1f, P.SaccadeHoldMin), max = Mathf.Max(min, P.SaccadeHoldMax);
            if (_sacNext < 0f) _sacNext = now + Random.Range(min, max);
            if (now >= _sacNext)
            {
                bool fix = _lookTarget != null && _lookW > 0.3f;
                var from = new Vector2(_sacToYaw, _sacToPitch);
                var to = DartTarget(fix, Random.value, Random.value, P);
                _sacToYaw = to.x; _sacToPitch = to.y;
                Darts++;
                if (DartIsWide(from, to, P.SaccadeBlinkMinDeg) && Random.value < P.SaccadeBlinkChance) DartBlink();
                _sacNext = now + Random.Range(min, max);
            }
            float k = 1f - Mathf.Exp(-dt * Mathf.Max(1f, P.SaccadeSpeed));
            _sacYaw = Mathf.Lerp(_sacYaw, _sacToYaw, k);
            _sacPitch = Mathf.Lerp(_sacPitch, _sacToPitch, k);
            if (Mathf.Abs(_sacYaw) < 1e-3f && Mathf.Abs(_sacPitch) < 1e-3f) return;
            Quaternion q = MotionMath.YawPitch(Vector3.up, Right, _sacYaw, _sacPitch);
            if (_lEye != null) _lEye.rotation = q * _lEye.rotation;
            if (_rEye != null) _rEye.rotation = q * _rEye.rotation;
        }
    }
}
