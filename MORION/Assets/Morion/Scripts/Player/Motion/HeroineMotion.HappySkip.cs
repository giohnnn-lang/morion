using UnityEngine;

namespace Morion.Player
{
    // HMOTION_HAPPYSKIP: after something good (hearts over a good find, JoyHearts; or a level up) she walks with a
    // spring in her step for a while: on each footfall her shoulders pop up, her chest lifts and her head tips toward
    // the stepping foot, so her walk sways jauntily from side to side. It fades out over its last seconds, and gives
    // way at once to her ready stance, a dodge or a fall. Upper body only (the feet stay the foot IK's).
    // Numbers: HeroineMotionProfile.HappySkip*.
    public partial class HeroineMotion
    {
        float _hkLeft, _hkStepT = -1f, _hkSide = 1f;
        int _hkJoySeen = -1, _hkLvlSeen = -1;
        bool _hkHooked;

        public int HappySkips { get; private set; }       // good moods started
        public int HappySteps { get; private set; }       // bouncy steps taken
        public float HappyMoodNow { get; private set; }   // 0..1
        public float HappyBounceNow { get; private set; } // 0..1 this frame's step bounce times the mood

        // ---- pure rules ----
        // The mood with `left` s to go, fading over the last `fade` s.
        public static float HappyMood(float left, float fade) => left <= 0f ? 0f : Mathf.Clamp01(left / Mathf.Max(0.05f, fade));
        // A step's bounce t s in, lasting `dur`: up fast, down slower; 0 at both ends.
        public static float HappyBounce(float t, float dur)
        {
            float u = t / Mathf.Max(0.05f, dur);
            if (u <= 0f || u >= 1f) return 0f;
            return u < 0.25f ? Mathf.SmoothStep(0f, 1f, u / 0.25f) : Mathf.SmoothStep(1f, 0f, (u - 0.25f) / 0.75f);
        }

        void OnHappyStep(int side, float speed)
        {
            var P = Profile;
            if (P == null || _hkLeft <= 0f || speed < P.HappySkipMinSpeed || _guardW > P.HappySkipMaxGuard) return;
            _hkStepT = 0f; _hkSide = side == 0 ? -1f : 1f;
            HappySteps++;
        }

        void HappyStart()
        {
            var P = Profile;
            if (P == null || !P.HappySkipEnabled) return;
            if (_hkLeft <= 0f) HappySkips++;
            _hkLeft = Mathf.Max(_hkLeft, Mathf.Max(0.1f, P.HappySkipSeconds));
        }

        partial void StepHappySkip(float dt)
        {
            if (!_hkHooked) { Footfall -= OnHappyStep; Footfall += OnHappyStep; _hkHooked = true; }
            var P = Profile;
            HappyMoodNow = 0f; HappyBounceNow = 0f;
            int joy = JoyHearts.Bursts, lvl = LevelUpPoses;
            if (_hkJoySeen < 0) { _hkJoySeen = joy; _hkLvlSeen = lvl; }   // what happened before is old news
            if (joy != _hkJoySeen || lvl != _hkLvlSeen) { _hkJoySeen = joy; _hkLvlSeen = lvl; HappyStart(); }
            if (!P.HappySkipEnabled || (_body != null && _body.IsDead)) { _hkLeft = 0f; _hkStepT = -1f; return; }
            if (_hkLeft <= 0f) { _hkStepT = -1f; return; }
            _hkLeft -= dt;
            float mood = HappyMood(_hkLeft, P.HappySkipFade);
            HappyMoodNow = mood;
            if (_hkStepT < 0f) return;
            _hkStepT += dt;
            float b = HappyBounce(_hkStepT, P.HappySkipStepSeconds);
            if (_hkStepT >= Mathf.Max(0.05f, P.HappySkipStepSeconds)) _hkStepT = -1f;
            if ((_ctl != null && _ctl.IsDodging) || !_grounded || _guardW > P.HappySkipMaxGuard) return;
            float w = b * mood;
            HappyBounceNow = w;
            if (w <= 0f) return;
            Vector3 right = Right, up = Vector3.up;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(-P.HappySkipChestDeg * w, right) * chest.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-P.HappySkipHeadTiltDeg * _hkSide * w, Fwd) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(P.HappySkipShoulderDeg * w, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(P.HappySkipShoulderDeg * w, Vector3.Cross(right, up)) * _rClav.rotation;
        }

        internal void HappyStartForTest() => HappyStart();
        internal void HappyStepForTest(int side, float speed) => OnHappyStep(side, speed);
        internal float HappyLeftForTest => _hkLeft;
        internal void HappyClearForTest() { _hkLeft = 0f; _hkStepT = -1f; HappyMoodNow = 0f; HappyBounceNow = 0f; }
    }
}
