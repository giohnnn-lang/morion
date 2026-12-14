using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_BREATHFOG: on cold nights each breath out leaves a small puff of mist at her mouth that drifts out
    // in front of her and fades; chilly rain makes it show a little sooner, and after a run, when she is out of
    // breath and breathing fast, the puffs come quicker and fuller. Timed to her breathing (HeroineMotion.Breath).
    // Daytime, or breathing switched off: nothing. Presentation only. Numbers: HeroineMotionProfile.BreathFog*.
    public partial class HeroineMotion
    {
        float _fogPrevPhase = -1f;
        internal float? BreathFogNightForTest, BreathFogWetForTest;
        public int BreathFogPuffs { get; private set; }
        public int BreathFogLastCount { get; private set; }

        // Rules. How strong the mist is (0..1) for a night share `night` and rain `wet`.
        // Rain brings the start earlier in the evening (the threshold drops by up to `rainAdd` of itself); never by day.
        public static float BreathFogStrength(float night, float wet, float nightFrom, float rainAdd)
        {
            if (night <= 0f) return 0f;
            float from = Mathf.Clamp01(nightFrom) * (1f - Mathf.Clamp01(rainAdd) * Mathf.Clamp01(wet));
            if (from >= 1f) return night >= 1f ? 1f : 0f;
            return Mathf.Clamp01((night - from) / (1f - from));
        }

        // Did the breath turn from in to out between phases `prev` and `now` (0..1, wrapping), out starting at `share`?
        public static bool BreathFogExhaled(float prev, float now, float share)
        {
            if (prev < 0f) return false;
            if (now >= prev) return prev < share && now >= share;
            return prev < share || now >= share;   // wrapped past 1 within the step
        }

        // Bits in a puff of strength `s` with `wind` (0..1).
        public static int BreathFogCountFor(int count, float s, float wind, float windedMul)
        {
            if (count <= 0 || s <= 0f) return 0;
            float n = count * s * Mathf.Lerp(1f, Mathf.Max(1f, windedMul), Mathf.Clamp01(wind));
            return Mathf.Max(1, Mathf.RoundToInt(n));
        }

        float BreathFogStrengthNow()
        {
            var P = Profile;
            float night = BreathFogNightForTest ?? (DayNightCycle.Instance != null ? WeaponSlash.NightShare(DayNightCycle.Instance.Time01) : 0f);
            float wet = BreathFogWetForTest ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
            return BreathFogStrength(night, wet, P.BreathFogNightFrom, P.BreathFogRainAdd);
        }

        bool BreathFogPuff()
        {
            var P = Profile;
            BreathFogLastCount = 0;
            if (_head == null || _root == null) return false;
            int n = BreathFogCountFor(P.BreathFogCount, BreathFogStrengthNow(), _wind, P.BreathFogWindedMul);
            var hm = HitMatter.Instance;
            if (n <= 0 || hm == null) return false;
            Vector3 fwd = Fwd;
            Vector3 at = _head.position + fwd * P.BreathFogForward - Vector3.up * P.BreathFogDown;
            if (!hm.BreathFogEmit(at, fwd, n, P.BreathFogSpeed, P.BreathFogRise, P.BreathFogLife, P.BreathFogSize, P.BreathFogColor)) return false;
            BreathFogPuffs++; BreathFogLastCount = n;
            return true;
        }

        partial void StepBreathFog(float dt)
        {
            var P = Profile;
            float now = _breathPhase;
            bool live = P.BreathFogEnabled && P.BreathEnabled && (_body == null || !_body.IsDead);
            if (live && BreathFogExhaled(_fogPrevPhase, now, P.BreathInhaleShare)) BreathFogPuff();
            _fogPrevPhase = live ? now : -1f;
        }

        internal bool BreathFogPuffForTest() => BreathFogPuff();
        internal void BreathFogClearForTest() { BreathFogNightForTest = null; BreathFogWetForTest = null; }
    }
}
