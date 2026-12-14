using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_FOOTTAP: left standing about with nothing going on for a good while, she starts tapping her toe to pass
    // the time: her right toes lift and come down a few times in a steady beat, with the smallest nod of the head on
    // each tap, then a rest, then another round, for as long as she stands. A stretch in progress waits it out;
    // walking off, a fight coming near or a dodge fades it away at once. The toe turns at the ankle after the foot
    // placement has run, so the heel stays on the ground. Game time. Bones only. Numbers: HeroineMotionProfile.FootTap*.
    public partial class HeroineMotion
    {
        float _ftT, _ftW;
        int _ftBeatSeen = -1;
        [System.NonSerialized] public bool FootTapForceForTest;   // self-tests: tap now as if she had stood long enough
        public int FootTaps { get; private set; }                 // single taps made
        public float FootTapToeNow { get; private set; }          // toes lifted (deg)
        public float FootTapWeight => _ftW;

        // ---- pure rules ----
        // Due: on, standing still at least `delay` s, and calm (guard at most `maxGuard`).
        public static bool FootTapDue(bool enabled, float idleT, float delay, float guard, float maxGuard)
            => enabled && idleT >= Mathf.Max(0f, delay) && guard <= maxGuard;

        // A round is `count` taps at `hz` then `rest` s; the toe's lift (0..1) t s into the tapping: a smooth hump
        // per tap, 0 in the rest.
        public static float FootTapLift(float t, int count, float hz, float rest)
        {
            if (count <= 0 || t <= 0f) return 0f;
            float h = Mathf.Max(0.1f, hz), tapping = count / h, period = tapping + Mathf.Max(0f, rest);
            float u = Mathf.Repeat(t, period);
            if (u >= tapping) return 0f;
            float ph = Mathf.Repeat(u * h, 1f);
            return Mathf.Sin(Mathf.PI * ph);
        }

        // Which tap (counted from 0 over all rounds) t s in, or -1 in a rest.
        public static int FootTapBeat(float t, int count, float hz, float rest)
        {
            if (count <= 0 || t <= 0f) return -1;
            float h = Mathf.Max(0.1f, hz), tapping = count / h, period = tapping + Mathf.Max(0f, rest);
            int round = Mathf.FloorToInt(t / period);
            float u = t - round * period;
            if (u >= tapping) return -1;
            return round * count + Mathf.Min(count - 1, Mathf.FloorToInt(u * h));
        }

        // The weight eased toward 1 while kept, toward 0 when not, at `rate` per s.
        public static float FootTapFade(float w, bool keep, float rate, float dt)
            => Mathf.MoveTowards(Mathf.Clamp01(w), keep ? 1f : 0f, Mathf.Max(0.1f, rate) * Mathf.Max(0f, dt));

        partial void StepFootTap(float dt)
        {
            var P = Profile;
            FootTapToeNow = 0f;
            if (P == null || _rFoot == null) { _ftW = 0f; _ftT = 0f; return; }
            bool dodging = _ctl != null && _ctl.IsDodging;
            bool due = FootTapForceForTest ? P.FootTapEnabled && !dodging
                                           : FootTapDue(P.FootTapEnabled, _idleT, P.FootTapDelay, _guardW, P.FootTapMaxGuard) && !dodging;
            _ftW = FootTapFade(_ftW, due, P.FootTapFadeRate, dt);
            if (_ftW <= 0f) { _ftT = 0f; _ftBeatSeen = -1; return; }
            if (StretchAmount != 0f && !FootTapForceForTest) return;   // a stretch plays alone; the beat waits
            _ftT += dt;
            int beat = FootTapBeat(_ftT, P.FootTapCount, P.FootTapHz, P.FootTapRest);
            if (beat >= 0 && beat != _ftBeatSeen) { _ftBeatSeen = beat; FootTaps++; }
            float lift = FootTapLift(_ftT, P.FootTapCount, P.FootTapHz, P.FootTapRest) * _ftW;
            FootTapToeNow = P.FootTapToeDeg * lift;
            if (lift <= 0f) return;
            Vector3 right = Right;
            _rFoot.rotation = Quaternion.AngleAxis(-FootTapToeNow, right) * _rFoot.rotation;   // toes up
            if (_head != null && P.FootTapNodDeg > 0f) _head.rotation = Quaternion.AngleAxis(P.FootTapNodDeg * lift, right) * _head.rotation;
        }

        internal void FootTapClearForTest() { FootTapForceForTest = false; _ftW = 0f; _ftT = 0f; _ftBeatSeen = -1; FootTapToeNow = 0f; }
    }
}
