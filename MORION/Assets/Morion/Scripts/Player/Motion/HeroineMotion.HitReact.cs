using UnityEngine;
using Morion.Core;
using Morion.Data;

namespace Morion.Player
{
    // Directional hurt reaction: a hit tips the upper body away from the attacker (Combatant.LastHitDirection),
    // nudges the hip the same way (StepLegIK runs after this, so the feet stay planted), and snaps the head
    // a little toward where the hit came from, then everything springs back. World space, so a hit from the
    // side reads as a side hit, and one from behind pitches her forward. Game time: hit stop freezes it on
    // impact. The generic always-backward flinch (Breath) is turned down to HitReactOldFlinchShare.
    public partial class HeroineMotion
    {
        public struct HitReactState
        {
            public Spring TipX, TipZ, ShoveX, ShoveZ, HeadYaw;
        }

        HitReactState _react;
        public Vector3 HitReactTilt => new Vector3(_react.TipX.Value, 0f, _react.TipZ.Value);
        public Vector3 HitReactShove => new Vector3(_react.ShoveX.Value, 0f, _react.ShoveZ.Value);
        public float HitReactHeadYaw => _react.HeadYaw.Value;
        public int HitReactsStarted { get; private set; }

        partial void HurtReact(float dmg, bool crit)
        {
            var P = Profile;
            _hurtFlinchMul = P.HitReactEnabled ? P.HitReactOldFlinchShare : 1f;
            if (_body != null) ReactFrom(_body.LastHitDirection, crit);
        }

        // worldDir: direction the hit pushes (attacker -> heroine). Zero = as if hit from the front.
        public void ReactFrom(Vector3 worldDir, bool crit)
        {
            if (!Profile.HitReactEnabled) return;
            KickReact(ref _react, Profile, worldDir, Fwd, crit);
            HitReactsStarted++;
        }

        // Velocity kick that makes a spring (from rest) peak at about 'peak' (own copy: Swing may not be picked).
        static float ReactKickForPeak(float peak, float hz, float damping)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0.1f, hz);
            float z = Mathf.Clamp(damping, 0.05f, 0.95f);
            float sq = Mathf.Sqrt(1f - z * z);
            return peak * w / Mathf.Exp(-z / sq * Mathf.Atan2(sq, z));
        }

        static void KickReact(ref HitReactState s, HeroineMotionProfile P, Vector3 push, Vector3 fwd, bool crit)
        {
            push.y = 0f;
            push = push.sqrMagnitude > 1e-6f ? push.normalized : -fwd;
            float m = crit ? P.HitReactCritMul : 1f;
            float k = ReactKickForPeak(P.HitReactTipDeg * m, P.HitReactHz, P.HitReactDamping);
            float ks = ReactKickForPeak(P.HitReactHipShove * m, P.HitReactHz, P.HitReactDamping);
            s.TipX.Kick(push.x * k); s.TipZ.Kick(push.z * k);
            s.ShoveX.Kick(push.x * ks); s.ShoveZ.Kick(push.z * ks);
            float toward = Vector3.SignedAngle(fwd, -push, Vector3.up) * P.HitReactHeadFollow;
            toward = Mathf.Clamp(toward, -P.HitReactHeadMaxDeg, P.HitReactHeadMaxDeg);
            s.HeadYaw.Kick(ReactKickForPeak(toward, P.HitReactHeadHz, P.HitReactHeadDamping));
        }

        static void TickReact(ref HitReactState s, HeroineMotionProfile P, float dt)
        {
            float hz = P.HitReactHz, d = P.HitReactDamping;
            s.TipX.Step(0f, hz, d, dt); s.TipZ.Step(0f, hz, d, dt);
            s.ShoveX.Step(0f, hz, d, dt); s.ShoveZ.Step(0f, hz, d, dt);
            s.HeadYaw.Step(0f, P.HitReactHeadHz, P.HitReactHeadDamping, dt);
        }

        // World rotation the tip applies at the chest (both spine bones together); also used by the self-test.
        static Quaternion ReactChestRotation(in HitReactState s, HeroineMotionProfile P)
        {
            var tip = new Vector3(s.TipX.Value, 0f, s.TipZ.Value);
            float deg = Mathf.Min(tip.magnitude, P.HitReactMaxDeg);
            if (deg < 1e-3f) return Quaternion.identity;
            // Rotating up about cross(up, dir) by +deg tips the top toward dir.
            return Quaternion.AngleAxis(deg, Vector3.Cross(Vector3.up, tip / tip.magnitude));
        }

        partial void StepHitReact(float dt)
        {
            var P = Profile;
            if (!P.HitReactEnabled || _spine1 == null) return;
            TickReact(ref _react, P, dt);
            Quaternion chest = ReactChestRotation(_react, P);
            chest.ToAngleAxis(out float deg, out Vector3 axis);
            float yaw = _react.HeadYaw.Value;
            Vector3 shove = Vector3.ClampMagnitude(HitReactShove, P.HitReactMaxShove);
            if (deg < 1e-3f && Mathf.Abs(yaw) < 1e-3f && shove.sqrMagnitude < 1e-8f) return;
            if (deg > 180f) deg -= 360f;

            if (shove.sqrMagnitude > 1e-8f) _hip.position += shove;
            if (Mathf.Abs(deg) > 1e-3f)
            {
                Transform upper = _spine2 != null ? _spine2 : null;
                float s1 = upper != null ? P.HitReactSpine1Share : P.HitReactSpine1Share + P.HitReactSpine2Share;
                _spine1.rotation = Quaternion.AngleAxis(deg * s1, axis) * _spine1.rotation;
                if (upper != null) upper.rotation = Quaternion.AngleAxis(deg * P.HitReactSpine2Share, axis) * upper.rotation;
            }
            if (_head != null)
            {
                Quaternion level = Mathf.Abs(deg) > 1e-3f ? Quaternion.AngleAxis(-deg * P.HitReactHeadLevel, axis) : Quaternion.identity;
                _head.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * level * _head.rotation;
            }
        }
    }
}
