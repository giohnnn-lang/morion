using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Skill cast body language on top of the Cast clip. When a skill starts (SkillCaster.CastBegan) the upper body
    // draws back a few degrees through the wind-up; when it goes off she leans into an attack skill, or lifts her
    // chest and chin for a heal or a shield, and settles with a little overshoot. The head undoes part of the lean
    // so her eyes stay on the target. Game time, so hit stop holds the pose. Numbers: HeroineMotionProfile.CastPose.
    public partial class HeroineMotion
    {
        public struct CastState
        {
            public Spring Pitch, Lift;
            public float T, Delay;
            public bool Active, Released, Upward;
        }

        CastState _cast;
        bool _castHooked;
        public float CastPitchDeg => _cast.Pitch.Value;
        public float CastLiftValue => _cast.Lift.Value;
        public int CastsStarted { get; private set; }

        public void BeginCast(float delay, bool upward)
        {
            if (!Profile.CastPoseEnabled) return;
            StartCast(ref _cast, Profile, delay, upward);
            CastsStarted++;
        }

        void OnCastBegan(SkillCaster caster, SkillData s, float delay)
        {
            if (this == null) { SkillCaster.CastBegan -= OnCastBegan; return; }
            if (caster == null || caster.gameObject != gameObject || s == null) return;
            BeginCast(delay, s.Kind == SkillKind.Heal || s.Kind == SkillKind.Shield);
        }

        static void StartCast(ref CastState s, HeroineMotionProfile P, float delay, bool upward)
        {
            s.T = 0f; s.Delay = Mathf.Max(0f, delay); s.Active = true; s.Released = false; s.Upward = upward;
            s.Pitch.Kick(-KickForPeak(P.CastGatherDeg, P.CastHz, P.CastDamping));   // draw back
        }

        // One step of the cast pose (also used by the self-test).
        static void TickCast(ref CastState s, HeroineMotionProfile P, float dt)
        {
            if (s.Active)
            {
                s.T += dt;
                if (!s.Released && s.T >= s.Delay)
                {
                    s.Released = true;
                    s.Pitch.Velocity = 0f;
                    if (s.Upward) s.Lift.Kick(KickForPeak(P.CastLiftDeg, P.CastHz, P.CastDamping));
                    else s.Pitch.Kick(KickForPeak(P.CastReleaseDeg + Mathf.Abs(s.Pitch.Value), P.CastHz, P.CastDamping));
                }
                if (s.T > s.Delay + 2f) s.Active = false;
            }
            s.Pitch.Step(0f, P.CastHz, P.CastDamping, dt);
            s.Lift.Step(0f, P.CastHz, P.CastDamping, dt);
        }

        partial void StepCastPose(float dt)
        {
            if (!_castHooked) { SkillCaster.CastBegan += OnCastBegan; _castHooked = true; }
            var P = Profile;
            if (!P.CastPoseEnabled || _spine1 == null) return;
            if (_ctl != null && _ctl.IsDodging) _cast.Active = false;
            TickCast(ref _cast, P, dt);
            float pitch = _cast.Pitch.Value, lift = _cast.Lift.Value;
            if (Mathf.Abs(pitch) < 1e-3f && Mathf.Abs(lift) < 1e-3f) return;

            Vector3 up = Vector3.up, right = Right;
            Transform upper = _spine2 != null ? _spine2 : _spine1;
            float bend = pitch - lift;   // positive leans forward, lift arches back
            _spine1.rotation = MotionMath.YawPitch(up, right, 0f, bend * 0.5f) * _spine1.rotation;
            if (upper != _spine1) upper.rotation = MotionMath.YawPitch(up, right, 0f, bend * 0.5f) * upper.rotation;
            if (_head != null) _head.rotation = MotionMath.YawPitch(up, right, 0f, -pitch * P.CastHeadCounter - lift * 0.4f) * _head.rotation;
        }
    }
}
