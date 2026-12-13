using UnityEngine;

namespace Morion.Combat
{
    // At night a creature standing about gets drowsy: slower, deeper breaths, a slight sag and a forward droop. It
    // wakes at once when it moves, attacks, is startled or hit. Night follows the same curve as the night motes
    // (AmbientMotes.NightWeight). Numbers: CreatureMotionProfile.Drowsy.
    public partial class MonsterBounce
    {
        float _drowsy;
        [System.NonSerialized] public float? NightOverride;   // self-tests: pretend it is this much night

        public float DrowsyWeight => _drowsy;
        public float DrowsyTargetNow { get; private set; }
        public float DrowsyNightNow { get; private set; }

        // How drowsy it should be: night, standing still, and nothing going on.
        public static float DrowsyTarget(bool enabled, float night, float energy, bool busy)
            => enabled && !busy ? Mathf.Clamp01(night) * Mathf.Clamp01(1f - energy * 2f) : 0f;

        bool DrowsyBusy()
        {
            if (_ai == null) return false;
            return _ai.Attacking || _ai.Noticing || _ai.GivingUp || _ai.FallenFlinching || _ai.Provoked;
        }

        partial void DrowsyBreath(ref float rate, ref float amp)
        {
            var P = Profile;
            float night = NightOverride ?? (Morion.Systems.DayNightCycle.Instance != null ? Morion.Systems.AmbientMotes.NightWeight(Morion.Systems.DayNightCycle.Instance.Time01) : 0f);
            DrowsyNightNow = night;   // MMOTION_DAWNWAKE reads it
            DrowsyTargetNow = DrowsyTarget(P.DrowsyEnabled, night, _energy, DrowsyBusy());
            float k = DrowsyTargetNow < _drowsy ? 4f : 1f;   // wakes faster than it nods off
            _drowsy = Mathf.MoveTowards(_drowsy, DrowsyTargetNow, Time.deltaTime * Mathf.Max(0.05f, P.DrowsyRate) * k);
            rate *= Mathf.Lerp(1f, P.DrowsyBreathRateMul, _drowsy);
            amp *= Mathf.Lerp(1f, P.DrowsyBreathAmpMul, _drowsy);
        }

        partial void StepDrowsy(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_drowsy <= 1e-3f) return;
            var P = Profile;
            float w = Mathf.SmoothStep(0f, 1f, _drowsy);
            scale = Vector3.Scale(scale, new Vector3(1f + P.DrowsySag * w * 0.5f, 1f - P.DrowsySag * w, 1f + P.DrowsySag * w * 0.5f));
            euler.x += P.DrowsyDroopDeg * w;
        }
    }
}
