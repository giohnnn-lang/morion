using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Villagers no longer stand frozen while she is away: every few seconds one looks off to a side for a moment
    // and back, and all of them shift their weight with a slow, slight lean from side to side. When she comes near
    // a glance is dropped and they face her as before. Numbers: LookProfile.NpcGlance*.
    public partial class NpcLife
    {
        public partial class Npc
        {
            public float GlanceWait = -1f, GlanceLeft, GlanceYaw, Roll;
        }

        public int Glances { get; private set; }

        // Pure: a glance angle (deg) from two 0..1 numbers: side from r1, size from r2, kept within maxTurn.
        public static float GlanceYawFor(float r1, float r2, float minDeg, float maxDeg, float maxTurn)
        {
            float lo = Mathf.Max(0f, minDeg), hi = Mathf.Max(lo, maxDeg);
            float a = Mathf.Min(Mathf.Lerp(lo, hi, Mathf.Clamp01(r2)), Mathf.Abs(maxTurn));
            return r1 < 0.5f ? -a : a;
        }

        // Pure: the weight-shift lean (deg) at time `phase`; never beyond deg.
        public static float SwayRoll(float phase, float deg, float hz)
        {
            float w = phase * Mathf.Max(0f, hz) * 2f * Mathf.PI;
            return Mathf.Abs(deg) * Mathf.Sin(w) * (0.75f + 0.25f * Mathf.Sin(w * 0.31f + 1.3f));
        }

        partial void StepGlance(Npc n, LookProfile L, float dt, bool away, ref float want, ref float roll)
        {
            if (!L.NpcGlanceEnabled) { n.GlanceLeft = 0f; n.Roll = 0f; return; }
            roll = n.Roll = SwayRoll(n.Phase, L.NpcSwayDeg, L.NpcSwayHz);
            if (!away) { n.GlanceLeft = 0f; return; }
            if (n.GlanceLeft > 0f)
            {
                n.GlanceLeft -= dt;
                want = n.GlanceYaw;
                if (n.GlanceLeft <= 0f) n.GlanceWait = RangeOf(L.NpcGlanceWait);
                return;
            }
            if (n.GlanceWait < 0f) n.GlanceWait = RangeOf(L.NpcGlanceWait);
            n.GlanceWait -= dt;
            if (n.GlanceWait > 0f) return;
            n.GlanceYaw = GlanceYawFor(Random.value, Random.value, L.NpcGlanceMinDeg, L.NpcGlanceMaxDeg, L.NpcMaxTurn);
            n.GlanceLeft = Mathf.Max(0.2f, RangeOf(L.NpcGlanceHold));
            want = n.GlanceYaw;
            Glances++;
        }

        static float RangeOf(Vector2 r) => Random.Range(Mathf.Max(0.1f, Mathf.Min(r.x, r.y)), Mathf.Max(0.1f, Mathf.Max(r.x, r.y)));
    }
}
