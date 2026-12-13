using UnityEngine;

namespace Morion.Player
{
    // HMOTION_BARRIERBRACE: a blow her barrier (Shield skill) takes whole does not hurt her, so the hurt reaction never
    // ran and she stood stock still while the shell rang. Now she braces: the same directional rock as the hurt
    // reaction (HeroineMotion.HitReact: chest tips away from the blow, hip shifts, head turns toward it) at a share of
    // its size. A blow that breaks the shell goes on to hurt her and plays the full reaction instead.
    // Numbers: HeroineMotionProfile.BarrierBrace*.
    public partial class HeroineMotion
    {
        int _bbBlows = -1, _bbBreaks = -1;
        public int BarrierBraces { get; private set; }

        partial void StepBarrierBrace(float dt)
        {
            if (_body == null) return;
            int b = _body.ShieldBlows, k = _body.ShieldBreaks;
            if (_bbBlows < 0) { _bbBlows = b; _bbBreaks = k; return; }
            if (b == _bbBlows) { _bbBreaks = k; return; }
            bool broke = k != _bbBreaks;
            _bbBlows = b; _bbBreaks = k;
            if (!broke) BraceFrom(_body.LastHitDirection);
        }

        // A braced rock from a blow pushing her along worldDir (attacker -> her).
        public void BraceFrom(Vector3 worldDir)
        {
            var P = Profile;
            if (P == null || !P.BarrierBraceEnabled || !P.HitReactEnabled) return;
            float s = Mathf.Clamp01(P.BarrierBraceShare);
            if (s <= 0f) return;
            Vector3 push = worldDir; push.y = 0f;
            push = push.sqrMagnitude > 1e-6f ? push.normalized : -Fwd;
            float k = ReactKickForPeak(P.HitReactTipDeg * s, P.HitReactHz, P.HitReactDamping);
            float ks = ReactKickForPeak(P.HitReactHipShove * s, P.HitReactHz, P.HitReactDamping);
            _react.TipX.Kick(push.x * k); _react.TipZ.Kick(push.z * k);
            _react.ShoveX.Kick(push.x * ks); _react.ShoveZ.Kick(push.z * ks);
            float toward = Mathf.Clamp(Vector3.SignedAngle(Fwd, -push, Vector3.up) * P.HitReactHeadFollow, -P.HitReactHeadMaxDeg, P.HitReactHeadMaxDeg) * s;
            _react.HeadYaw.Kick(ReactKickForPeak(toward, P.HitReactHeadHz, P.HitReactHeadDamping));
            BarrierBraces++;
        }
    }
}
