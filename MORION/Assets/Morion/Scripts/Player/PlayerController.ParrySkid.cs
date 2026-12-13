using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_PARRYSKID: the bite she turns aside still carries weight: her feet slide back a short way from it,
    // fast at first and easing to a stop, with a puff of dust at her heels. It gives the catch a physical push
    // without taking control from her for more than a blink. Numbers: HeroineMotionProfile.ParrySkid*.
    public partial class PlayerController
    {
        float _skidT = 99f;
        Vector3 _skidDir;
        public int ParrySkids { get; private set; }
        public float SkidSpeedNow { get; private set; }

        // Rule: the slide's speed `t` seconds in: full at once, eased to nothing by `seconds`.
        public static float SkidSpeedAt(float t, float speed, float seconds)
        {
            if (seconds <= 0f || t < 0f || t >= seconds) return 0f;
            float k = 1f - t / seconds;
            return Mathf.Max(0f, speed) * k * k;
        }

        void StartParrySkid(HeroineMotionProfile P)
        {
            if (!P.ParrySkidEnabled || P.ParrySkidSpeed <= 0f || P.ParrySkidSeconds <= 0f) return;
            Vector3 back = -transform.forward; back.y = 0f;
            if (back.sqrMagnitude < 1e-4f) return;
            _skidDir = back.normalized;
            _skidT = 0f;
            ParrySkids++;
            if (P.ParrySkidDust > 0) EmitDust(P.ParrySkidDust);
        }

        partial void ExtraVelocity(ref Vector3 velocity)
        {
            var P = MP;
            if (_skidT >= P.ParrySkidSeconds) { SkidSpeedNow = 0f; return; }
            SkidSpeedNow = SkidSpeedAt(_skidT, P.ParrySkidSpeed, P.ParrySkidSeconds);
            velocity += _skidDir * SkidSpeedNow;
            _skidT += Time.deltaTime;
        }

        internal void ParrySkidStopForTest() { _skidT = 99f; SkidSpeedNow = 0f; }
    }
}
