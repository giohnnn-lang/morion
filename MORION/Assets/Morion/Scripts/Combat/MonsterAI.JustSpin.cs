using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_JUSTSPIN: her just parry (PlayerController.JustParry) knocks a light creature round on the spot: it
    // spins most of a turn, fast at first and easing to a stop, while it reels, turning away from the side she
    // struck, then turns back to her as usual. Not the heavy ones, not while frozen. Numbers: CreatureMotionProfile.JustSpin*.
    public partial class MonsterAI
    {
        float _jsStart = -1f, _jsDone, _jsSign = 1f, _jsDeg, _jsLen;   // _jsDeg/_jsLen: this spin's turn (MonsterAI.ShadowReel spins its own)
        public int JustSpins { get; private set; }
        public bool JustSpinning => _jsStart >= 0f;

        // Rule: how far round it has turned (deg) t seconds in: an ease-out to `deg` at `seconds`.
        public static float JustSpinAngle(float t, float seconds, float deg)
        {
            if (seconds <= 0f || t >= seconds) return deg;
            float u = Mathf.Clamp01(t / seconds);
            float k = 1f - u;
            return deg * (1f - k * k * k);
        }

        void StartJustSpin(CreatureMotionProfile M)
        {
            if (M == null || !M.JustSpinEnabled) return;
            StartSpin(M.JustSpinDeg, M.JustSpinSeconds);
        }

        // A reeling spin of `deg` over `seconds`, away from her side. False when it can't spin (heavy, frozen, no turn).
        bool StartSpin(float deg, float seconds)
        {
            if (Heavy || FrozenNow || deg == 0f) return false;
            _jsStart = Time.time; _jsDone = 0f; _jsDeg = deg; _jsLen = Mathf.Max(0f, seconds);
            // turn away from her blade's side: the way that takes its face away from her first
            _jsSign = 1f;
            if (_target != null)
            {
                Vector3 to = _target.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 1e-4f) _jsSign = Vector3.Cross(transform.forward, to).y > 0f ? -1f : 1f;
            }
            JustSpins++;
            return true;
        }

        void TickJustSpin()
        {
            if (_jsStart < 0f) return;
            var M = Motion;
            if (M == null || (_body != null && _body.IsDead) || FrozenNow) { _jsStart = -1f; return; }
            float t = Time.time - _jsStart;
            float a = JustSpinAngle(t, _jsLen, _jsDeg);
            transform.Rotate(0f, (a - _jsDone) * _jsSign, 0f, Space.World);
            _jsDone = a;
            if (t >= _jsLen) _jsStart = -1f;
        }

        // for tests: a just parry's reel and spin now
        internal void JustSpinForTest()
        {
            if (Motion == null) return;
            _staggerUntil = Time.time + Mathf.Max(Motion.JustSpinSeconds + 0.1f, Motion.ParryStaggerSeconds);
            StartJustSpin(Motion);
        }
        internal void JustSpinStopForTest() { _jsStart = -1f; }
        internal float SpinTurnedForTest => _jsDone;   // degrees turned by the latest spin
    }
}
