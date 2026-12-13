using UnityEngine;
using Morion.Player;

namespace Morion.Combat
{
    // MMOTION_DAWNDREAD: while her ultimate gathers its light (UltimateStrike, Gather), the creatures inside its reach
    // feel it coming: they cower down, lean away from her and shiver, more the further the gather has gone. The shiver
    // runs on real time so it still shows in the slow motion; when the light bursts they let go at once (and the
    // bloom throws them). Pure look. Numbers: CreatureMotionProfile.DawnDread*.
    public partial class MonsterBounce
    {
        float _ddW, _ddT;
        [System.NonSerialized] public float? DawnGatherOverride;   // self-tests: pretend a gather this far along, with it inside

        public float DawnDreadWeight => _ddW;
        public float DawnDreadShiverNow { get; private set; }

        // Rule: how much it should cower: only while the gather runs and it is inside the reach, growing with the gather.
        public static float DawnDreadTarget(bool enabled, bool gathering, bool inside, float share)
            => enabled && gathering && inside ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share)) : 0f;

        partial void StepDawnDread(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null) return;
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool gathering = false, inside = false; float share = 0f;
            Vector3 from = Vector3.zero;
            if (DawnGatherOverride.HasValue) { gathering = true; inside = true; share = DawnGatherOverride.Value; }
            else
            {
                var u = UltimateStrike.Instance;
                var D = UltimateStrike.Feel;
                if (u != null && D != null && u.Now == UltimateStrike.Phase.Gather)
                {
                    gathering = true; share = u.GatherShare;
                    from = transform.position - u.Center; from.y = 0f;
                    inside = from.magnitude <= D.UltRadius;
                }
            }
            float target = DawnDreadTarget(P.DawnDreadEnabled, gathering, inside, share);
            float k = target < _ddW ? 3f : 1f;   // lets go faster than it cowers
            _ddW = Mathf.MoveTowards(_ddW, target, udt * Mathf.Max(0.1f, P.DawnDreadRate) * k);
            if (_ddW <= 1e-3f) { _ddT = 0f; DawnDreadShiverNow = 0f; return; }
            _ddT += udt;
            float w = _ddW;
            scale = Vector3.Scale(scale, new Vector3(1f + P.DawnDreadCrouch * w * 0.4f, 1f - P.DawnDreadCrouch * w, 1f + P.DawnDreadCrouch * w * 0.4f));
            if (from.sqrMagnitude > 1e-4f)
            {
                Vector3 l = transform.InverseTransformDirection(from.normalized);   // lean its top away from her
                euler.x += l.z * P.DawnDreadLeanDeg * w;
                euler.z -= l.x * P.DawnDreadLeanDeg * w;
            }
            DawnDreadShiverNow = Mathf.Sin(_ddT * Mathf.Max(0.5f, P.DawnDreadShiverHz) * Mathf.PI * 2f) * P.DawnDreadShiverDeg * w;
            euler.z += DawnDreadShiverNow;
        }
    }
}
