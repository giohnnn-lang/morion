using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_WHIRLSPIN: casting the whirlwind spins her body round on the spot. One full turn for the main hit and
    // one more for each follow-up spin (SkillCaster.WhirlTicks), fast at the start and easing out so she settles
    // facing exactly where she faced before; she leans back a touch while she turns fastest. Only her visual turns
    // (LeanBody adds the yaw), so her facing, aim and movement are untouched. Numbers: HeroineMotionProfile.WhirlSpin*.
    public partial class PlayerController
    {
        float _wsStart = -1f, _wsSecs, _wsTurns;

        public int WhirlSpins { get; private set; }
        public bool WhirlSpinning => _wsStart >= 0f;
        public float WhirlSpinYawNow { get; private set; }

        // ---- pure rules ----
        // Spin angle (degrees) at progress k (0..1) for `turns` whole turns: eased out, ending on a whole turn.
        public static float WhirlSpinAngle(HeroineMotionProfile P, float k, float turns)
        {
            if (P == null || turns <= 0f) return 0f;
            k = Mathf.Clamp01(k);
            float e = 1f - Mathf.Pow(1f - k, Mathf.Clamp(P.WhirlSpinEase, 1f, 4f));
            return 360f * Mathf.Round(turns) * e * (P.WhirlSpinDirection < 0f ? -1f : 1f);
        }
        // How fast it turns at k, 0..1 of its fastest (the ease's slope), for the lean.
        public static float WhirlSpinPace(HeroineMotionProfile P, float k)
        {
            if (P == null) return 0f;
            float n = Mathf.Clamp(P.WhirlSpinEase, 1f, 4f);
            return Mathf.Pow(1f - Mathf.Clamp01(k), n - 1f);
        }

        // Called by SkillCaster when the whirlwind goes off: one turn plus one per follow-up spin.
        public void BeginWhirlSpin(int followUps, float followUpGap)
        {
            var P = MP;
            if (P == null || !P.WhirlSpinEnabled) return;
            _wsTurns = 1 + Mathf.Max(0, followUps);
            _wsSecs = Mathf.Max(0.05f, P.WhirlSpinSeconds) + Mathf.Max(0, followUps) * Mathf.Max(0f, followUpGap);
            _wsStart = Time.time;
            WhirlSpins++;
        }

        // From LeanBody: the extra yaw and lean while spinning.
        void WhirlSpinPose(out float yaw, out float lean)
        {
            yaw = 0f; lean = 0f;
            if (_wsStart < 0f) { WhirlSpinYawNow = 0f; return; }
            var P = MP;
            float k = (Time.time - _wsStart) / Mathf.Max(0.01f, _wsSecs);
            if (k >= 1f || P == null || !P.WhirlSpinEnabled || IsDodging) { _wsStart = -1f; WhirlSpinYawNow = 0f; return; }
            yaw = WhirlSpinAngle(P, k, _wsTurns);
            lean = Mathf.Max(0f, P.WhirlSpinLean) * WhirlSpinPace(P, k);
            WhirlSpinYawNow = yaw;
        }

        internal void AgeWhirlSpinForTest(float secs) { if (_wsStart >= 0f) _wsStart = Time.time - secs; }
        internal float WhirlSpinSecondsForTest => _wsSecs;
        internal HeroineMotionProfile WhirlSpinProfileForTest => MP;
        internal void EndWhirlSpinForTest() { _wsStart = -1f; WhirlSpinYawNow = 0f; }
    }
}
