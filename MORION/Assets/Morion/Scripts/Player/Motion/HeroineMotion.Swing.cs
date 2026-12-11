using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Sword swing anticipation and follow-through on top of the attack clips.
    // PlayerController.Swung fires when a swing starts: the upper body first winds a few degrees against the
    // swing, then (just before the blade lands) whips through past it, leans into the strike and settles with
    // a small overshoot. The head undoes most of the twist so the eyes stay on the target. Game time, so hit
    // stop freezes the pose on impact. Combo finisher swings harder.
    public partial class HeroineMotion
    {
        public struct SwingState
        {
            public Spring Twist, Lean;
            public float T, Sign, Mul;
            public bool Active, Struck;
        }

        SwingState _swing;
        public float SwingTwistDeg => _swing.Twist.Value;
        public float SwingLeanValue => _swing.Lean.Value;
        public int SwingsStarted { get; private set; }

        partial void AwakeSwing()
        {
            if (_ctl != null) _ctl.Swung += BeginSwing;
        }

        public void BeginSwing(int comboStep)
        {
            if (!Profile.SwingEnabled) return;
            StartSwing(ref _swing, Profile, comboStep);
            SwingsStarted++;
        }

        static float KickForPeak(float peak, float hz, float damping)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, hz);
            float z = Mathf.Clamp(damping, 0.05f, 0.95f);
            float s = Mathf.Sqrt(1f - z * z);
            return peak * w / Mathf.Exp(-z / s * Mathf.Atan2(s, z));
        }

        static void StartSwing(ref SwingState s, HeroineMotionProfile P, int comboStep)
        {
            float sign = comboStep == 1 ? P.SwingSigns.y : comboStep >= 2 ? P.SwingSigns.z : P.SwingSigns.x;
            s.Sign = sign >= 0f ? 1f : -1f;
            s.Mul = comboStep >= 2 ? P.SwingFinisherMul : 1f;
            s.T = 0f; s.Active = true; s.Struck = false;
            s.Twist.Kick(-s.Sign * KickForPeak(P.SwingAnticipationDeg * s.Mul, P.SwingHz, P.SwingDamping));   // wind up
        }

        // One step of the swing (also used by the self-test).
        static void TickSwing(ref SwingState s, HeroineMotionProfile P, float strikeDelay, float dt)
        {
            if (s.Active)
            {
                s.T += dt;
                if (!s.Struck && s.T >= strikeDelay * Mathf.Max(0f, P.SwingStrikeFraction))
                {
                    s.Struck = true;
                    s.Twist.Velocity = 0f;   // stop the wind-up and whip through from where it is
                    s.Twist.Kick(s.Sign * KickForPeak(P.SwingFollowDeg * s.Mul + Mathf.Abs(s.Twist.Value), P.SwingHz, P.SwingDamping));
                    s.Lean.Kick(KickForPeak(P.SwingLeanDeg * s.Mul, P.SwingHz, P.SwingDamping));
                }
                if (s.T > 2f) s.Active = false;
            }
            s.Twist.Step(0f, P.SwingHz, P.SwingDamping, dt);
            s.Lean.Step(0f, P.SwingHz, P.SwingDamping, dt);
        }

        partial void StepSwing(float dt)
        {
            var P = Profile;
            if (!P.SwingEnabled || _spine1 == null) return;
            if (_ctl != null && _ctl.IsDodging) { _swing.Active = false; }
            TickSwing(ref _swing, P, PlayerController.StrikeDelay, dt);
            float twist = _swing.Twist.Value, lean = _swing.Lean.Value;
            if (Mathf.Abs(twist) < 1e-3f && Mathf.Abs(lean) < 1e-3f) return;

            Vector3 up = Vector3.up, right = Right;
            Transform upper = _spine2 != null ? _spine2 : _spine1;
            _spine1.rotation = MotionMath.YawPitch(up, right, twist * 0.45f, lean * 0.5f) * _spine1.rotation;
            if (upper != _spine1) upper.rotation = MotionMath.YawPitch(up, right, twist * 0.55f, lean * 0.5f) * upper.rotation;
            if (_head != null) _head.rotation = MotionMath.YawPitch(up, right, -twist * P.SwingHeadCounter, -lean * 0.5f) * _head.rotation;
        }
    }
}
