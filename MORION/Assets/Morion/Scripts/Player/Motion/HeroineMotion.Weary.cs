using UnityEngine;

namespace Morion.Player
{
    // Weary at low HP: below WearyHpFraction her breathing stays laboured (wind has a floor) and the upper body
    // sags forward with the head a little down, deeper as HP drops, easing back as she heals. Runs before the
    // breathing so the breath reads the raised wind. Numbers: HeroineMotionProfile.Weary.
    public partial class HeroineMotion
    {
        float _weary, _slumpNow;
        [System.NonSerialized] public float? WearyHpOverride;   // self-tests: pretend her HP is at this fraction

        public float Weary => _weary;
        public float WearySlumpNow => _slumpNow;

        // 0 at or above the line, 1 at zero HP.
        public static float WearyTarget(float hpFraction, float line)
        {
            if (line <= 0f) return 0f;
            return Mathf.Clamp01(1f - Mathf.Clamp01(hpFraction) / line);
        }

        partial void StepWeary(float dt)
        {
            var P = Profile;
            float frac = WearyHpOverride ?? (_body != null && _body.MaxHP > 0f ? _body.HP / _body.MaxHP : 1f);
            float target = P.WearyEnabled ? WearyTarget(frac, P.WearyHpFraction) : 0f;
            StepRelief(target);
            _weary = Mathf.MoveTowards(_weary, target, dt * Mathf.Max(0.05f, P.WearyFadeRate));
            _slumpNow = 0f;
            if (_weary <= 1e-3f) return;

            _wind = Mathf.Max(_wind, P.WearyWindFloor * _weary);
            Vector3 right = Right;
            _slumpNow = P.WearySlumpDeg * _weary;
            if (_spine1 != null) _spine1.rotation = Quaternion.AngleAxis(_slumpNow, right) * _spine1.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(P.WearyHeadDeg * _weary, right) * _head.rotation;
        }
    }
}
