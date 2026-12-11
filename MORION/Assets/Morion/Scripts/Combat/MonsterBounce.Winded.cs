using UnityEngine;

namespace Morion.Combat
{
    // A long chase winds a creature: once it stops it pants, faster and deeper than its calm breath, and hangs its
    // head a little, getting its breath back over several seconds. Numbers: CreatureMotionProfile.Winded.
    public partial class MonsterBounce
    {
        float _winded;
        [System.NonSerialized] public bool? WindedChasingOverride;   // self-tests: pretend it is (or is not) chasing

        public float WindedWeight => _winded;
        public float BreathRateNow { get; private set; }   // breaths' rate this frame after drowsiness and panting

        // Is it moving at a chase? speed against its move speed.
        public static bool WindedChasing(float speed, float moveSpeed, float share)
            => moveSpeed > 0.01f && speed > moveSpeed * share;

        // One step of the winded weight: gains while chasing, recovers otherwise.
        public static float WindedStep(float w, bool chasing, float dt, float gain, float recover)
            => Mathf.Clamp01(chasing ? w + dt * Mathf.Max(0f, gain) : w - dt * Mathf.Max(0f, recover));

        partial void WindedBreath(float speed, ref float rate, ref float amp)
        {
            var P = Profile;
            if (!P.WindedEnabled) _winded = 0f;
            else
            {
                bool chasing = WindedChasingOverride ?? (_ai != null && _ai.Data != null && WindedChasing(speed, _ai.Data.MoveSpeed, P.WindedChaseShare));
                _winded = WindedStep(_winded, chasing, Time.deltaTime, P.WindedGainPerSecond, P.WindedRecoverPerSecond);
            }
            rate *= Mathf.Lerp(1f, P.WindedBreathRateMul, _winded);
            amp *= Mathf.Lerp(1f, P.WindedBreathAmpMul, _winded);
            BreathRateNow = rate;
        }

        partial void StepWinded(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_winded <= 1e-3f) return;
            float w = Mathf.SmoothStep(0f, 1f, _winded);
            euler.x += Profile.WindedHangDeg * w * (1f - _energy);
        }
    }
}
