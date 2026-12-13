using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_PARRYPOSE: while her blade is up for a parry (PlayerController.Parry) she sets herself behind it: the
    // chest turns to bring the sword side across, the sword shoulder lifts, she sinks a touch and tucks her chin.
    // When a bite is caught the blow jolts her: the chest snaps back and the shoulders give, then settle.
    // Numbers: HeroineMotionProfile.ParryPose*.
    public partial class HeroineMotion
    {
        float _parryW, _parryJolt;
        int _parriesSeen = -1;
        public float ParryPoseAmount => _parryW;
        public float ParryJoltNow => _parryJolt;
        public int ParryJolts { get; private set; }

        // Rule: the jolt's size `t` seconds after a catch (1 at once, gone by `seconds`, eased).
        public static float ParryJoltAt(float t, float seconds)
        {
            if (seconds <= 0f || t < 0f || t >= seconds) return 0f;
            float k = 1f - t / seconds;
            return k * k;
        }

        float _joltT = 99f;

        partial void StepParryPose(float dt)
        {
            var P = Profile;
            if (_ctl == null || !P.ParryPoseEnabled) { _parryW = 0f; _parryJolt = 0f; return; }
            if (_parriesSeen < 0) _parriesSeen = _ctl.Parries;
            if (_ctl.Parries != _parriesSeen) { _parriesSeen = _ctl.Parries; _joltT = 0f; ParryJolts++; }
            _joltT += dt;
            _parryJolt = ParryJoltAt(_joltT, P.ParryJoltSeconds);
            float target = _ctl.ParryActive ? 1f : 0f;
            float rate = target > _parryW ? Mathf.Max(1f, P.ParryPoseInRate) : Mathf.Max(1f, P.ParryPoseOutRate);
            _parryW = Mathf.MoveTowards(_parryW, target, rate * dt);
            if (_parryW <= 0.001f && _parryJolt <= 0.001f) return;
            float w = Mathf.SmoothStep(0f, 1f, _parryW), j = _parryJolt;
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null)
            {
                chestBone.rotation = Quaternion.AngleAxis(-P.ParryTurnDeg * w, up) * chestBone.rotation;
                chestBone.rotation = Quaternion.AngleAxis(P.ParrySinkDeg * w - P.ParryJoltDeg * j, right) * chestBone.rotation;
            }
            if (_head != null) _head.rotation = Quaternion.AngleAxis(P.ParryChinDeg * w + P.ParryJoltDeg * 0.4f * j, right) * _head.rotation;
            float sh = P.ParryShoulderDeg * w - P.ParryJoltDeg * 0.5f * j;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(sh, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(sh * 0.4f, Vector3.Cross(-right, up)) * _lClav.rotation;
        }
    }
}
