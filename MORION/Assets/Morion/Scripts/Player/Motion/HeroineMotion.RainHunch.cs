using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // In the rain she hunches a little against it: shoulders up, head bowed, chest bent forward, growing and fading
    // with the weather's wetness. Her ready stance in a fight takes over (the hunch fades by the guard weight).
    // Numbers: HeroineMotionProfile.RainHunch.
    public partial class HeroineMotion
    {
        float _rainW;
        [System.NonSerialized] public float? RainWetOverride;   // self-tests: pretend the rain is at this wetness

        public float RainHunchNow { get; private set; }   // weight applied this frame, 0..1

        // Target hunch weight from the weather's wetness and her ready stance.
        public static float RainHunchTarget(bool enabled, float wet, float guardW)
            => enabled ? Mathf.Clamp01(wet) * (1f - Mathf.Clamp01(guardW)) : 0f;

        partial void StepRainHunch(float dt)
        {
            var P = Profile;
            float wet = RainWetOverride ?? (Morion.Systems.WeatherSystem.Instance != null ? Morion.Systems.WeatherSystem.Instance.Wet : 0f);
            _rainW = Mathf.MoveTowards(_rainW, RainHunchTarget(P.RainHunchEnabled, wet, _guardW), dt * Mathf.Max(0.1f, P.RainHunchRate));
            RainHunchNow = _rainW;
            if (_rainW <= 1e-3f) return;
            float w = Mathf.SmoothStep(0f, 1f, _rainW);
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            float chest = P.RainHunchChestDeg * w, shoulder = P.RainHunchShoulderDeg * w;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(P.RainHunchHeadDeg * w - chest * 0.5f, right) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
