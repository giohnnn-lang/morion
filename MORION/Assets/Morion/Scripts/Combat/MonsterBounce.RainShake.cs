using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // A furry creature (RainShakeSpecies) that stood out in a proper shower shakes itself dry a moment after the rain
    // stops: the same quick twist as stepping out of a pond (MonsterBounce.ShakeOff), with a spray of droplets. Each
    // creature waits its own random beat, so a pack does not shake in step. Numbers: CreatureMotionProfile.RainShake.
    public partial class MonsterBounce
    {
        float _rainIn, _rainShakeIn = -1f;
        [System.NonSerialized] public float? RainWetOverride;          // self-tests: pretend the rain is this wet
        [System.NonSerialized] internal bool RainShakeAnySpeciesForTest;

        public int RainShakes { get; private set; }
        public bool RainShakePending => _rainShakeIn >= 0f;

        public static bool RainShakeSpeciesOf(CreatureMotionProfile P, string id)
        {
            if (P == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(P.RainShakeSpecies)) return false;
            foreach (var s in P.RainShakeSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        // Should a creature soaked for `soaked` seconds start its shake now that the rain is at `wet`?
        public static bool RainShakeDue(bool enabled, bool species, float soaked, float minSeconds, float wet, float dryBelow)
            => enabled && species && soaked >= minSeconds && wet <= dryBelow;

        partial void StepRainShake(float dt)
        {
            var P = Profile;
            if (P == null || !P.RainShakeEnabled || !P.ShakeOffEnabled) { _rainIn = 0f; _rainShakeIn = -1f; return; }
            if (_rainShakeIn >= 0f)
            {
                _rainShakeIn -= dt;
                if (_rainShakeIn > 0f) return;
                _rainShakeIn = -1f;
                if (_shakeT >= 0f || (_body != null && _body.IsDead)) return;
                _shakeT = 0f; ShakeOffs++; RainShakes++;   // MonsterBounce.ShakeOff plays the twist
                var fx = HitFeedback.Instance;
                if (fx != null && P.RainShakeDrops > 0) fx.Burst(transform.position + Vector3.up * 0.45f, P.RainShakeDrops, P.RainShakeDropColor);
                return;
            }
            float wet = RainWetOverride ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
            bool species = RainShakeAnySpeciesForTest || RainShakeSpeciesOf(P, SpeciesId);
            if (wet >= P.RainShakeWetFrom) { if (species) _rainIn += dt; }
            else if (RainShakeDue(true, species, _rainIn, P.RainShakeMinSeconds, wet, P.RainShakeDryBelow))
            {
                _rainIn = 0f;
                _rainShakeIn = Random.Range(Mathf.Max(0f, P.RainShakeDelay.x), Mathf.Max(P.RainShakeDelay.x, P.RainShakeDelay.y)) + 1e-4f;
            }
            else if (wet <= P.RainShakeDryBelow) _rainIn = 0f;   // dried off without a real soaking
        }

        internal void RainSoakForTest(float seconds) { _rainIn = seconds; _rainShakeIn = -1f; }
        internal void RainShakeClearForTest() { _rainIn = 0f; _rainShakeIn = -1f; RainWetOverride = null; RainShakeAnySpeciesForTest = false; }
    }
}
