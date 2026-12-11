using UnityEngine;
using Morion.Core;

namespace Morion.Player
{
    // Small life signs on top of the clips:
    // - Breathing: chest lifts and shoulders rise, with a quicker inhale than exhale. Running winds her,
    //   so after a sprint she breathes faster and deeper, then calms down.
    // - Idle weight shift: standing still, the hips slowly slide and roll from leg to leg while the spine
    //   keeps the shoulders level (with foot IK on, the feet stay planted).
    // - Hurt flinch: a hit kicks a spring that snaps the upper body and head back, then settles.
    public partial class HeroineMotion
    {
        float _breathPhase, _wind, _shiftW, _shiftPhase, _idleT;
        Spring _flinch;

        public float BreathPhase => _breathPhase;
        public float Wind => _wind;
        public float FlinchDeg => _flinch.Value;
        public float WeightShiftWeight => _shiftW;

        partial void AwakeBreath()
        {
            _breathPhase = Random.value;
            _shiftPhase = Random.value;
        }

        partial void HurtBreath(float dmg, bool crit)
        {
            var P = Profile;
            if (!P.FlinchEnabled) return;
            _flinch.Kick(P.FlinchKick * (crit ? P.FlinchCritMultiplier : 1f) * _hurtFlinchMul);
            _wind = Mathf.Clamp01(_wind + P.FlinchWind);
        }

        partial void StepBreath(float dt)
        {
            var P = Profile;
            Vector3 up = Vector3.up, right = Right, fwd = Fwd;

            // Wind: builds with speed, recovers at rest.
            float run = Mathf.Clamp01(_speed / Mathf.Max(0.1f, P.WindSpeed));
            _wind = Mathf.Clamp01(_wind + (run * run * P.WindGainPerSecond - (1f - run) * P.WindRecoverPerSecond) * dt);

            if (P.BreathEnabled)
            {
                float rate = Mathf.Lerp(P.BreathRate, P.BreathRateWinded, _wind);
                _breathPhase = Mathf.Repeat(_breathPhase + rate * dt, 1f);
                float b = BreathCurve(_breathPhase, P.BreathInhaleShare);   // 0 exhaled .. 1 inhaled
                float chest = Mathf.Lerp(P.BreathChestDeg, P.BreathChestWindedDeg, _wind) * b;
                float shoulder = Mathf.Lerp(P.BreathShoulderDeg, P.BreathShoulderWindedDeg, _wind) * b;
                Transform chestBone = _spine2 != null ? _spine2 : _spine1;
                if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
                if (_head != null) _head.rotation = Quaternion.AngleAxis(chest * 0.6f, right) * _head.rotation;   // keep the gaze
                if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
                if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
            }

            // Idle weight shift (only when nothing else is going on).
            bool idle = _speed < 0.15f && _grounded && StateIs("Idle");
            _idleT = idle ? _idleT + dt : 0f;
            float wantShift = P.WeightShiftEnabled && _idleT > P.WeightShiftDelay ? 1f : 0f;
            _shiftW = Mathf.MoveTowards(_shiftW, wantShift, dt * P.WeightShiftFadeRate);
            if (_shiftW > 1e-3f)
            {
                _shiftPhase = Mathf.Repeat(_shiftPhase + dt / Mathf.Max(0.5f, P.WeightShiftPeriod), 1f);
                float s = Mathf.Sin(_shiftPhase * Mathf.PI * 2f);
                s = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.6f) * _shiftW;    // lingers on each leg
                _hip.position += right * (P.WeightShiftAmount * s);
                float roll = P.WeightShiftRollDeg * s;
                _hip.rotation = Quaternion.AngleAxis(roll, fwd) * _hip.rotation;
                if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(-roll * P.WeightShiftSpineCounter, fwd) * _spine1.rotation;
            }

            // Hurt flinch: upper body and head snap back, spring settles.
            if (P.FlinchEnabled)
            {
                float f = _flinch.Step(0f, P.FlinchHz, P.FlinchDamping, dt);
                if (Mathf.Abs(f) > 1e-3f)
                {
                    Transform chestBone = _spine2 != null ? _spine2 : _spine1;
                    if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-f * P.FlinchSpineShare, right) * chestBone.rotation;
                    if (_head != null) _head.rotation = Quaternion.AngleAxis(-f * P.FlinchHeadShare, right) * _head.rotation;
                }
            }
        }

        // Smooth 0..1..0 breath with an inhale share: ease in fast, ease out slow.
        static float BreathCurve(float phase, float inhaleShare)
        {
            if (phase < inhaleShare) return MotionMath.SmoothStep01(0f, inhaleShare, phase);
            return 1f - MotionMath.SmoothStep01(inhaleShare, 1f, phase);
        }
    }
}
