using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_RAINSKID: on rain-soaked ground, a creature that stops short from a run loses its footing for a moment:
    // it digs in leaning back and going low and wide, twists a little, wobbles side to side and kicks up a spray of
    // droplets at its feet, then finds its feet. Only in real rain; a slow stop does not skid. Pure look; position and
    // facing stay the AI's. Numbers: CreatureMotionProfile.RainSkid*.
    public partial class MonsterBounce
    {
        float _rsT = -1f, _rsPeak, _rsNext, _rsTwistSign = 1f;
        [System.NonSerialized] public float? RainSkidWetOverride;   // self-tests: pretend the rain is this wet
        public int RainSkids { get; private set; }
        public bool RainSkidding => _rsT >= 0f;
        public float RainSkidLeanNow { get; private set; }     // + face up (deg)
        public float RainSkidWobbleNow { get; private set; }   // roll (deg, both ways)
        public float RainSkidFlatNow { get; private set; }     // share wider and lower
        public float RainSkidPeakNow => _rsPeak;

        // Rules. Does it skid now? The pace it had a moment ago (`peak`) was a run and it has now all but stopped,
        // on wet enough ground, alive and past its wait.
        public static bool RainSkidDue(bool enabled, float wet, float wetFrom, float peak, float runEnergy, float energy, float stopEnergy,
                                       bool dead, float now, float next)
            => enabled && !dead && wet >= wetFrom && peak >= runEnergy && energy <= stopEnergy && now >= next;
        // The remembered pace: the current pace, or the old peak fading at `fall` per second, whichever is higher.
        public static float RainSkidPeak(float peak, float energy, float fall, float dt) => Mathf.Max(energy, peak - Mathf.Max(0f, fall) * dt);
        // The skid's strength over its progress k (0..1): in by 0.12, then fading out (squared); 0 at both ends.
        public static float RainSkidEnv(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.12f) return Mathf.SmoothStep(0f, 1f, k / 0.12f);
            float u = 1f - (k - 0.12f) / 0.88f;
            return u * u;
        }
        // The side-to-side wobble: `wobbles` swings each way, fading out with the skid; 0 at both ends.
        public static float RainSkidWobble(float k, float wobbles)
            => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * 2f * Mathf.Max(0f, wobbles) * k) * (1f - k);

        partial void StepRainSkid(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null) return;
            bool dead = _body != null && _body.IsDead;
            _rsPeak = RainSkidPeak(_rsPeak, _energy, P.RainSkidPeakFall, dt);
            if (_rsT < 0f)
            {
                RainSkidZero();
                float wet = RainSkidWetOverride ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
                if (!RainSkidDue(P.RainSkidEnabled, wet, P.RainSkidWetFrom, _rsPeak, P.RainSkidRunEnergy, _energy, P.RainSkidStopEnergy,
                                 dead, Time.time, _rsNext)) return;
                _rsT = 0f;
                _rsPeak = 0f;   // this stop is spent
                _rsNext = Time.time + Mathf.Max(0f, P.RainSkidCooldown);
                _rsTwistSign = Random.value < 0.5f ? -1f : 1f;
                RainSkids++;
                var fx = HitFeedback.Instance;
                if (fx != null && P.RainSkidDrops > 0) fx.Burst(transform.position + Vector3.up * 0.1f, P.RainSkidDrops, P.RainSkidDropColor);
            }
            _rsT += dt;
            float k = _rsT / Mathf.Max(0.05f, P.RainSkidSeconds);
            if (k >= 1f || dead || !P.RainSkidEnabled) { _rsT = -1f; RainSkidZero(); return; }
            float e = RainSkidEnv(k);
            RainSkidLeanNow = P.RainSkidLeanDeg * e;
            RainSkidWobbleNow = P.RainSkidWobbleDeg * RainSkidWobble(k, P.RainSkidWobbles);
            RainSkidFlatNow = Mathf.Max(0f, P.RainSkidFlatten) * e;
            euler.x -= RainSkidLeanNow;   // a positive pitch tips the face forward, so leaning back is negative
            euler.z += RainSkidWobbleNow;
            euler.y += P.RainSkidTwistDeg * e * _rsTwistSign;
            scale.x *= 1f + RainSkidFlatNow; scale.z *= 1f + RainSkidFlatNow;
            scale.y *= 1f / (1f + RainSkidFlatNow);
        }

        void RainSkidZero() { RainSkidLeanNow = 0f; RainSkidWobbleNow = 0f; RainSkidFlatNow = 0f; }
        internal void RainSkidPeakForTest(float peak) => _rsPeak = peak;
        internal void RainSkidClearForTest() { _rsT = -1f; _rsPeak = 0f; _rsNext = 0f; RainSkidWetOverride = null; RainSkidZero(); }
    }
}
