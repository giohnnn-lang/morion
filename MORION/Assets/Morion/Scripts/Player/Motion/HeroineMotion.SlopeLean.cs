using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Walking or running up a slope she leans her upper body into it; going down she sits back a little. The grade
    // comes from how much she rose or fell over the ground she covered, so it needs no extra ground probes. Her ready
    // stance in a fight takes over (the lean fades by the guard weight). Numbers: HeroineMotionProfile.SlopeLean.
    public partial class HeroineMotion
    {
        Vector3 _slopePrev;
        float _slopeSampleT = -1f, _slopeGrade, _slopeLean;
        [System.NonSerialized] public float? SlopeGradeOverride;   // self-tests: pretend the ground has this grade (deg)
        [System.NonSerialized] public float? SlopeSpeedOverride;   // self-tests: pretend she moves this fast (m/s)

        public float SlopeGradeDeg => _slopeGrade;
        public float SlopeLeanDeg => _slopeLean;

        // Grade (deg, + uphill) of a step: rise over the ground covered; 0 when she barely moved or is in the air.
        public static float SlopeGradeOf(Vector3 delta, bool grounded, float minFlat = 0.03f)
        {
            float flat = new Vector2(delta.x, delta.z).magnitude;
            if (!grounded || flat < minFlat) return 0f;
            return Mathf.Atan2(delta.y, flat) * Mathf.Rad2Deg;
        }

        // Target lean (deg, + forward) for a grade at a speed.
        public static float SlopeLeanTarget(bool enabled, float gradeDeg, float speed, float minSpeed, float share,
            float maxUp, float maxDown, bool grounded, float guardW)
        {
            if (!enabled || !grounded || speed <= minSpeed) return 0f;
            float ramp = Mathf.Clamp01((speed - minSpeed) / Mathf.Max(0.1f, minSpeed));
            float lean = Mathf.Clamp(gradeDeg * share, -Mathf.Max(0f, maxDown), Mathf.Max(0f, maxUp));
            return lean * ramp * (1f - Mathf.Clamp01(guardW));
        }

        partial void StepSlopeLean(float dt)
        {
            var P = Profile;
            Vector3 p = _root.position;
            if (_slopeSampleT < 0f) { _slopePrev = p; _slopeSampleT = 0f; }
            _slopeSampleT += dt;
            float k = 1f - Mathf.Exp(-dt * Mathf.Max(0.1f, P.SlopeLeanSmoothing));
            if (SlopeGradeOverride.HasValue) _slopeGrade = SlopeGradeOverride.Value;
            else if (_slopeSampleT >= Mathf.Max(0.02f, P.SlopeLeanSampleSeconds))
            {
                Vector3 d = p - _slopePrev;
                float raw = d.magnitude > 3f ? 0f : SlopeGradeOf(d, _grounded);   // a respawn teleport is no slope
                _slopeGrade = Mathf.Lerp(_slopeGrade, raw, 1f - Mathf.Exp(-_slopeSampleT * Mathf.Max(0.1f, P.SlopeLeanSmoothing)));
                _slopePrev = p; _slopeSampleT = 0f;
            }
            float speed = SlopeSpeedOverride ?? _speed;
            float target = SlopeLeanTarget(P.SlopeLeanEnabled, _slopeGrade, speed, P.SlopeLeanMinSpeed, P.SlopeLeanShare,
                P.SlopeLeanMaxUp, P.SlopeLeanMaxDown, _grounded, _guardW);
            _slopeLean = Mathf.Lerp(_slopeLean, target, k);
            if (Mathf.Abs(_slopeLean) < 1e-3f) return;
            Vector3 right = Right;
            if (_spine1 != null && _spine2 != null)
            {
                _spine1.rotation = Quaternion.AngleAxis(_slopeLean * 0.4f, right) * _spine1.rotation;
                _spine2.rotation = Quaternion.AngleAxis(_slopeLean * 0.6f, right) * _spine2.rotation;
            }
            else if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(_slopeLean, right) * _spine1.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-_slopeLean * P.SlopeLeanHeadCounter, right) * _head.rotation;
        }
    }
}
