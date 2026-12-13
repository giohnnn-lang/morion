using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_PANICPOND: a creature running about in a burning panic (MonsterAI.BurnPanic) makes for the nearest pond
    // when one is close: the run turns toward the water with a smaller zigzag, so it looks like it knows where to go,
    // and once it is in the water the fire goes out (Burning.Wet) and the panic ends with it. Ponds come from the
    // look profile's pond list (WaterPonds). It changes where a creature goes, so it runs only in play
    // (MonsterAI.AutoRuns) or when a test asks. Numbers: CreatureMotionProfile.PanicPond*.
    public partial class MonsterAI
    {
        public bool HeadingToPond { get; private set; }
        public Vector3 PondAim { get; private set; }
        public int PondRuns { get; private set; }   // panics that turned toward water

        internal static bool PanicPondLiveForTest;
        internal static List<PondSpec> PondsOverrideForTest;
        static bool PanicPondLive => AutoRuns || PanicPondLiveForTest;
        int _ppPanicSeen = -1;

        // Rule: the centre of the nearest pond whose shore is within `reach` of p (XZ), if any.
        public static bool NearestPond(Vector3 p, IList<PondSpec> ponds, float reach, out Vector3 aim)
        {
            aim = p;
            if (ponds == null) return false;
            float best = float.MaxValue; bool found = false;
            foreach (var s in ponds)
            {
                if (s == null) continue;
                float dx = s.Center.x - p.x, dz = s.Center.y - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float shore = d - Mathf.Max(0f, s.Radius);
                if (shore > reach || d >= best) continue;
                best = d; found = true;
                aim = new Vector3(s.Center.x, p.y, s.Center.y);
            }
            return found;
        }

        // Rule: the panic heading turned toward the pond by `share` (flat, unit length).
        public static Vector3 PondSteer(Vector3 panicDir, Vector3 toPond, float share)
        {
            panicDir.y = 0f; toPond.y = 0f;
            if (toPond.sqrMagnitude < 1e-6f) return panicDir.sqrMagnitude > 1e-6f ? panicDir.normalized : Vector3.forward;
            if (panicDir.sqrMagnitude < 1e-6f) return toPond.normalized;
            Vector3 v = Vector3.Slerp(panicDir.normalized, toPond.normalized, Mathf.Clamp01(share));
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : toPond.normalized;
        }

        internal int PanicStepsForTest;   // panic steps that reached the pond check (self-test read-out)

        partial void PanicToPond(ref Vector3 dir, float t)
        {
            PanicStepsForTest++;
            HeadingToPond = false;
            var M = Motion;
            if (M == null || !M.PanicPondEnabled || !PanicPondLive) return;
            var L = Morion.UiSkin.Look;
            IList<PondSpec> ponds = PondsOverrideForTest ?? (L != null && L.WaterEnabled ? L.Ponds : null);
            if (!NearestPond(transform.position, ponds, Mathf.Max(0f, M.PanicPondReach), out var aim)) return;
            Vector3 to = aim - transform.position; to.y = 0f;
            if (to.sqrMagnitude < 0.04f) return;   // already at the middle: let the run carry on
            Vector3 zig = PanicDir(to, t, M.PanicZigDeg * Mathf.Clamp01(M.PanicPondZigScale), M.PanicZigHz);
            dir = PondSteer(dir, zig, M.PanicPondShare);
            PondAim = aim;
            HeadingToPond = true;
            if (_ppPanicSeen != Panics) { _ppPanicSeen = Panics; PondRuns++; }
        }

        internal static void PanicPondClearForTest() { PanicPondLiveForTest = false; PondsOverrideForTest = null; }
    }
}
