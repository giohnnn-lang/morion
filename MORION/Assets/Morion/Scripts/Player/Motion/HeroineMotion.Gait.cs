using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Walk/run switching and upper-body lean.
    // - Hysteresis on the Speed parameter: run starts above RunEnter and stops below RunExit (same for
    //   walk/idle), so speed jitter near a threshold no longer flips the clips back and forth.
    // - When the switch happens between Walk and Run, the cross-fade starts the new clip at the same stride
    //   phase (normalized time), so the feet do not pop. The action-cancel blend uses the same choice.
    // - Speeding up leans the upper spine forward, stopping leans it back with a small settle (spring),
    //   and the upper body twists a little into turns. This is on top of PlayerController's whole-body lean.
    public partial class HeroineMotion
    {
        bool _gaitMoving, _gaitRun;
        Spring _accelLean;
        float _twist;
        // Lean's own acceleration estimate: fixed-interval position samples + dead zone (frame-rate independent).
        Vector3 _leanPrevPos, _leanVel;
        float _leanSampleT, _leanAccelRaw, _leanAccel;
        bool _leanHasSample;

        public bool GaitRunMode => _gaitRun;
        public float AccelLeanDeg => _accelLean.Value;
        public float LeanAccel => _leanAccel;
        public int PhaseMatchedSwitches { get; private set; }

        partial void AwakeGait() { }

        partial void FilterLocomotion(ref float speed01, float dt)
        {
            var P = Profile;
            if (!P.GaitEnabled) return;
            bool wasRun = _gaitRun;
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool inIdle = st.IsName("Idle") && !_anim.IsInTransition(0);
            speed01 = GaitFilter(speed01, ref _gaitMoving, ref _gaitRun, inIdle, P);

            if (P.PhaseMatchEnabled && wasRun != _gaitRun && !_anim.IsInTransition(0)
                && (st.IsName("Walk") || st.IsName("Run")) && st.IsName(wasRun ? "Run" : "Walk"))
            {
                float phase = Mathf.Repeat(st.normalizedTime + (_gaitRun ? P.RunPhaseOffset : P.WalkPhaseOffset), 1f);
                float dur = P.GaitBlendTime / Mathf.Max(0.05f, st.length);
                _anim.CrossFade(_gaitRun ? "Run" : "Walk", dur, 0, phase);
                PhaseMatchedSwitches++;
            }
        }

        // Pure filter (also used by the self-test). Animator thresholds: Idle<0.1<Walk<1.4<Run.
        static float GaitFilter(float s, ref bool moving, ref bool run, bool inIdle, HeroineMotionProfile P)
        {
            if (!moving && s >= P.MoveEnterSpeed01) moving = true;
            else if (moving && s <= P.MoveExitSpeed01) moving = false;
            if (!run && s >= P.RunEnterSpeed01) run = true;
            else if (run && s <= P.RunExitSpeed01) run = false;
            if (!moving) { run = false; return Mathf.Clamp(s, 0.001f, 0.099f); }   // > 0 so Walk/Run -> Idle can fire
            if (run && !inIdle) return Mathf.Max(s, 1.41f);
            return Mathf.Clamp(s, 0.101f, 1.39f);                                  // from Idle always through Walk
        }

        partial void CrossFadeGait(string state, float duration, ref bool handled)
        {
            if (!Profile.GaitEnabled) return;
            // Action cancel: pick the clip from the hysteresis state, not the raw threshold.
            _anim.CrossFadeInFixedTime(_gaitRun ? "Run" : "Walk", duration, 0);
            handled = true;
        }

        // Forward acceleration from root positions sampled every AccelLeanSampleInterval. The host's per-frame
        // estimate divides each frame's position change by a tiny dt, so at high frame rates sub-millimetre
        // collider jitter can read as several m/s^2 and push the lean around (likely behind HMOTION_GAIT lean=False).
        float LeanAccelSample(float dt, HeroineMotionProfile P)
        {
            Vector3 p = _root.position;
            if (!_leanHasSample) { _leanPrevPos = p; _leanVel = Vector3.zero; _leanSampleT = 0f; _leanHasSample = true; }
            _leanSampleT += dt;
            float interval = Mathf.Max(0.005f, P.AccelLeanSampleInterval);
            if (_leanSampleT >= interval)
            {
                Vector3 v = (p - _leanPrevPos) / _leanSampleT;
                v.y = 0f;
                float a;
                if (v.magnitude > 30f) { v = Vector3.zero; a = 0f; }                  // respawn teleport
                else a = Vector3.Dot(v - _leanVel, Fwd) / _leanSampleT;
                _leanAccelRaw = Mathf.Abs(a) < P.AccelLeanDeadZone ? 0f : a;
                _leanVel = v; _leanPrevPos = p; _leanSampleT = 0f;
            }
            _leanAccel = Mathf.Lerp(_leanAccel, _leanAccelRaw, 1f - Mathf.Exp(-dt * Mathf.Max(0.1f, P.AccelLeanSmoothing)));
            return _leanAccel;
        }

        partial void StepGaitLean(float dt)
        {
            var P = Profile;
            if (!P.GaitLeanEnabled || _spine1 == null) return;
            float accel = LeanAccelSample(dt, P);
            float target = _grounded ? Mathf.Clamp(accel * P.AccelLeanDegPerMS2, -P.AccelLeanMaxBack, P.AccelLeanMaxForward) : 0f;
            if (_ctl != null && _ctl.IsDodging) target = 0f;
            float lean = _accelLean.Step(target, P.AccelLeanHz, P.AccelLeanDamping, dt);
            float twistTarget = Mathf.Clamp(_yawRate * P.TurnTwistPerDegS, -P.TurnTwistMax, P.TurnTwistMax);
            _twist = Mathf.Lerp(_twist, _grounded ? twistTarget : 0f, 1f - Mathf.Exp(-dt * P.TurnTwistSmoothing));

            Vector3 up = Vector3.up, right = Right;
            Transform upper = _spine2 != null ? _spine2 : _spine1;
            _spine1.rotation = MotionMath.YawPitch(up, right, _twist * 0.4f, lean * 0.55f) * _spine1.rotation;
            if (upper != _spine1) upper.rotation = MotionMath.YawPitch(up, right, _twist * 0.6f, lean * 0.45f) * upper.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-lean * 0.5f, right) * _head.rotation;   // eyes stay on the path
        }
    }
}
