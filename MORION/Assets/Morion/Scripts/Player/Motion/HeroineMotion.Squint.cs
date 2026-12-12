using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Effort squint: when she swings, her eyelids narrow by the time the blade lands and ease open after, a little
    // more on the finisher. Uses the same eyelid blend shapes as blinking (the larger of the two wins), so a model
    // without eyelid shapes is left alone. Numbers: HeroineMotionProfile.Squint.
    public partial class HeroineMotion
    {
        float _squintT = -1f, _squintPeak;

        public float SquintNow { get; private set; }   // 0..1 share of a full blink this frame
        public int Squints { get; private set; }

        // Lid closure (share of a blink) t seconds after a swing started.
        public static float SquintAt(HeroineMotionProfile P, float t, bool finisher)
        {
            if (P == null || !P.SquintEnabled || t < 0f) return 0f;
            float peak = Mathf.Clamp01(P.SquintShare * (finisher ? P.SquintFinisherMul : 1f));
            return BlinkCurve(t, P.SquintRise, P.SquintHold, P.SquintRelax) * peak;
        }

        partial void EnableSquint() { if (_ctl != null) { _ctl.Swung -= SquintSwung; _ctl.Swung += SquintSwung; } }
        partial void DisableSquint() { if (_ctl != null) _ctl.Swung -= SquintSwung; }

        void SquintSwung(int swing)
        {
            if (Profile == null || !Profile.SquintEnabled) return;
            _squintT = 0f; _squintPeak = swing == 2 ? 1f : 0f;
            Squints++;
        }

        // From StepBlink: the lids close at least this far while a squint is on.
        partial void BlinkFloor(float dt, ref float w)
        {
            if (_squintT < 0f) { SquintNow = 0f; return; }
            _squintT += dt;
            var P = Profile;
            SquintNow = SquintAt(P, _squintT, _squintPeak > 0f);
            if (_squintT >= P.SquintRise + P.SquintHold + P.SquintRelax) { _squintT = -1f; SquintNow = 0f; }
            w = Mathf.Max(w, SquintNow);
        }

        // Self-test: as if swing `swing` (0..2) started now.
        public void SquintSwingForTest(int swing) => SquintSwung(swing);
    }
}
