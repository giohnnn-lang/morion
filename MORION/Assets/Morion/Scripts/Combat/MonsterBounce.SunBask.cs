using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_SUNBASK: on a dry, bright day a creature that has stood still a while with nothing going on settles down
    // to soak up the sun: it flattens a little, its top tips back toward the sky and it sways slowly side to side. It
    // rouses at once when it moves, attacks, is startled or hit. Daylight follows the night motes' curve
    // (AmbientMotes.NightWeight), so it never meets the night's drowsiness. Pure look. Numbers: CreatureMotionProfile.SunBask*.
    public partial class MonsterBounce
    {
        float _bask, _baskStill, _baskT;
        [System.NonSerialized] internal bool SunBaskStillForTest;   // self-tests: pretend it has stood still with nothing going on

        public float SunBaskWeight => _bask;
        public float SunBaskTargetNow { get; private set; }

        // Rule: how settled it should be: daylight (1 - night), dry weather, and standing still long enough.
        public static float SunBaskTarget(bool enabled, float night, float wet, float wetMax, float stillFor, float after)
        {
            if (!enabled || stillFor < Mathf.Max(0f, after) || wet >= wetMax) return 0f;
            return Mathf.Clamp01(1f - night) * Mathf.Clamp01(1f - wet / Mathf.Max(0.01f, wetMax));
        }

        partial void StepSunBask(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null) return;
            bool still = SunBaskStillForTest || (_energy < 0.15f && !DrowsyBusy());
            _baskStill = still ? _baskStill + dt : 0f;
            if (SunBaskStillForTest) _baskStill = Mathf.Max(_baskStill, P.SunBaskAfter);
            float night = NightOverride ?? (Morion.Systems.DayNightCycle.Instance != null ? Morion.Systems.AmbientMotes.NightWeight(Morion.Systems.DayNightCycle.Instance.Time01) : 0f);
            float wet = RainWetOverride ?? (Morion.Systems.WeatherSystem.Instance != null ? Morion.Systems.WeatherSystem.Instance.Wet : 0f);
            SunBaskTargetNow = SunBaskTarget(P.SunBaskEnabled, night, wet, P.SunBaskWetMax, _baskStill, P.SunBaskAfter);
            float k = SunBaskTargetNow < _bask ? 4f : 1f;   // rouses faster than it settles
            _bask = Mathf.MoveTowards(_bask, SunBaskTargetNow, dt * Mathf.Max(0.05f, P.SunBaskRate) * k);
            if (_bask <= 1e-3f) { _baskT = 0f; return; }
            _baskT += dt;
            float w = Mathf.SmoothStep(0f, 1f, _bask);
            scale = Vector3.Scale(scale, new Vector3(1f + P.SunBaskFlat * w * 0.5f, 1f - P.SunBaskFlat * w, 1f + P.SunBaskFlat * w * 0.5f));
            euler.x -= P.SunBaskTipDeg * w;   // top tips back toward the sky
            euler.z += Mathf.Sin(_baskT * Mathf.Max(0.01f, P.SunBaskSwayHz) * Mathf.PI * 2f) * P.SunBaskSwayDeg * w;
        }
    }
}
