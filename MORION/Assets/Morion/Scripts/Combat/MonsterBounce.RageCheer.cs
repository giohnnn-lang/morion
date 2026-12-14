using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_RAGECHEER: when the boss roars into its second wind, the small creatures round it catch the roar a
    // moment later (the farther, the later) and bounce, fired up: a few quick hops in place, stretching tall in the
    // air, face tipped up toward the roar and wiggling side to side, then they settle. Pure look; position and facing
    // are the AI's. Numbers: CreatureMotionProfile.RageCheer*.
    public partial class MonsterBounce
    {
        float _rcT = -1f, _rcWait;
        public int RageCheers { get; private set; }
        public bool RageCheerNow => _rcT >= 0f;
        public bool RageCheerWaitingNow => _rcT >= 0f && _rcWait > 0f;
        public float RageCheerLiftNow { get; private set; }     // m
        public float RageCheerLookNow { get; private set; }     // + face up (deg)
        public float RageCheerWiggleNow { get; private set; }   // roll (deg, both ways)

        // Rules over the cheer's progress k (0..1). The hops: `hops` (whole, at least 1) bumps, each 0 on the ground,
        // so the cheer starts and ends grounded. The look up: up by 0.15, held, down from 0.75. The wiggle: one swing
        // each way per hop under a soft 0..1..0 envelope. All 0 at both ends.
        public static int RageCheerHopCount(float hops) => Mathf.Max(1, Mathf.RoundToInt(hops));
        public static float RageCheerHop(float k, float hops)
            => k <= 0f || k >= 1f ? 0f : Mathf.Abs(Mathf.Sin(Mathf.PI * RageCheerHopCount(hops) * k));
        public static float RageCheerLook(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.15f) return Mathf.SmoothStep(0f, 1f, k / 0.15f);
            if (k < 0.75f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.75f) / 0.25f);
        }
        public static float RageCheerWiggle(float k, float hops)
            => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * k) * Mathf.Sin(Mathf.PI * RageCheerHopCount(hops) * k);
        // How long the roar takes to reach a creature `dist` metres away.
        public static float RageCheerDelay(float dist, float speed, float maxWait)
            => Mathf.Min(Mathf.Max(0f, maxWait), Mathf.Max(0f, dist) / Mathf.Max(0.1f, speed));

        // Heard the boss roar at `at`; false when out of reach, dead, off, or already cheering.
        internal bool RageCheer(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.RageCheerEnabled || (_body != null && _body.IsDead) || _rcT >= 0f) return false;
            var d = at - transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist > Mathf.Max(0f, P.RageCheerRadius)) return false;
            _rcWait = RageCheerDelay(dist, P.RageCheerRingSpeed, P.RageCheerMaxWait);
            _rcT = 0f;
            RageCheers++;
            return true;
        }

        partial void StepRageCheer(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_rcT < 0f) { RageCheerZero(); return; }
            var P = Profile;
            if (P == null || !P.RageCheerEnabled || (_body != null && _body.IsDead)) { RageCheerClearForTest(); return; }
            if (_rcWait > 0f) { _rcWait -= dt; RageCheerZero(); return; }
            float len = Mathf.Max(0.1f, P.RageCheerSeconds);
            _rcT += dt;
            float k = _rcT / len;
            if (k >= 1f) { RageCheerClearForTest(); return; }
            float hop = RageCheerHop(k, P.RageCheerHops);
            RageCheerLiftNow = Mathf.Max(0f, P.RageCheerHeight) * hop;
            RageCheerLookNow = P.RageCheerLookUpDeg * RageCheerLook(k);
            RageCheerWiggleNow = P.RageCheerWiggleDeg * RageCheerWiggle(k, P.RageCheerHops);
            pos.y += RageCheerLiftNow;
            euler.x -= RageCheerLookNow;     // a positive pitch tips the face forward, so face up is negative
            euler.z += RageCheerWiggleNow;
            float st = Mathf.Max(0f, P.RageCheerStretch) * hop;
            scale.y *= 1f + st;
            float w = 1f / Mathf.Sqrt(1f + st);   // keep its volume
            scale.x *= w; scale.z *= w;
        }

        void RageCheerZero() { RageCheerLiftNow = 0f; RageCheerLookNow = 0f; RageCheerWiggleNow = 0f; }
        internal void RageCheerClearForTest() { _rcT = -1f; _rcWait = 0f; RageCheerZero(); }
    }
}
