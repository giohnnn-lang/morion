using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Turning on the spot (looking around, facing a packmate or the heroine) used to rotate a creature like a
    // turntable: the gait only moves with distance travelled. Now the turn itself drives small hops, one per
    // TurnStepDegPerHop degrees, so it steps round. Not while attacking (the windup crouch stays still).
    // Numbers: CreatureMotionProfile.TurnStep.
    public partial class MonsterBounce
    {
        [System.NonSerialized] public float? TurnYawRateOverride;   // self-tests: pretend it turns this fast on the spot

        public float TurnStepAdvanceNow { get; private set; }   // gait phase added by turning this frame

        // Gait phase to add for turning at `yawRate` (deg/s) while moving at `speed`; one hop is π of phase.
        public static float TurnStepAdvance(float yawRate, float speed, float dt, CreatureMotionProfile P)
        {
            if (P == null || !P.TurnStepEnabled || dt <= 0f) return 0f;
            float a = Mathf.Abs(yawRate);
            if (a < P.TurnStepMinDegS || speed > P.TurnStepMaxSpeed) return 0f;
            return a * dt / Mathf.Max(1f, P.TurnStepDegPerHop) * Mathf.PI;
        }

        partial void StepTurnInPlace(float dt, float speed)
        {
            var P = Profile;
            bool forced = TurnYawRateOverride.HasValue;
            bool busy = !forced && _ai != null && _ai.Attacking;
            float adv = busy ? 0f : TurnStepAdvance(forced ? TurnYawRateOverride.Value : _yawRate, forced ? 0f : speed, dt, P);
            TurnStepAdvanceNow = adv;
            if (adv <= 0f) return;
            _phase += adv;
            _energy = Mathf.Max(_energy, P.TurnStepEnergy);
        }
    }
}
