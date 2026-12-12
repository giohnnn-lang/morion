using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Windup tremble: while a creature crouches to pounce it quivers, faintly once the crouch has settled and
    // hardest just before it springs, so the pounce reads as held tension letting go. Numbers:
    // CreatureMotionProfile.Tremble.
    public partial class MonsterBounce
    {
        float _trembleT;
        [System.NonSerialized] public float? TrembleProgressOverride;   // self-tests: pretend it is this far into a windup

        public float TrembleShare { get; private set; }     // 0..1 this frame
        public float TrembleSideNow { get; private set; }   // the side shiver added to the body this frame (local units)

        // How strong the quiver is at this share of the windup (0 before the start share, 1 at the spring).
        public static float TrembleShareAt(float progress, CreatureMotionProfile P)
        {
            if (P == null || !P.WindupTrembleEnabled) return 0f;
            float start = Mathf.Clamp(P.WindupTrembleStart, 0f, 0.95f);
            if (progress <= start) return 0f;
            float k = Mathf.Clamp01((progress - start) / (1f - start));
            return Mathf.Pow(k, Mathf.Max(0.1f, P.WindupTrembleRamp));
        }

        // Two detuned sines, so the shiver does not read as a clean wobble; stays within -1..1.
        public static float TrembleWave(float t, float hz)
        {
            float w = t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f;
            return Mathf.Sin(w) * 0.7f + Mathf.Sin(w * 1.73f + 1.3f) * 0.3f;
        }

        partial void StepWindupTremble(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            float progress = TrembleProgressOverride ?? (_ai != null && _ai.WindingUp ? _ai.WindupProgress : 0f);
            float share = TrembleShareAt(progress, P);
            TrembleShare = share;
            if (share <= 0f) { _trembleT = 0f; TrembleSideNow = 0f; return; }
            _trembleT += dt;
            float n = TrembleWave(_trembleT, P.WindupTrembleHz) * share;
            TrembleSideNow = n * P.WindupTrembleAmp;
            pos.x += TrembleSideNow;
            euler.z += n * P.WindupTrembleDeg;
        }
    }
}
