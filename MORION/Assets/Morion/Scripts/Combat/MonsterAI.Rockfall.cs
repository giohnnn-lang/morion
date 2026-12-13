using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // BOSS_ROCKFALL: once the boss has enraged and she is within RockRange, every RockEvery seconds it brings a
    // volley of rocks down (Combat/FallingRock): the first on the spot where she stands, the rest scattered around
    // her, each glowing on the ground first. It does not stop what the boss is doing. Not while it is frozen, launched,
    // knocked down, groggy or cowering (Update returns before this), never in the automated runs.
    // Numbers: CreatureMotionProfile.Rock*.
    public partial class MonsterAI
    {
        public int RockVolleys { get; private set; }
        public int RocksSent { get; private set; }
        float _rkCd = -1f;

        public static bool RockDue(CreatureMotionProfile M, bool boss, bool enraged, float dist, float cooldownLeft)
            => M != null && M.RockEnabled && boss && M.RockCount > 0 && (enraged || !M.RockOnlyEnraged)
               && dist <= M.RockRange && cooldownLeft <= 0f;

        // Where rock i of a volley lands, from her spot: the first right on it, the rest spread around on a golden-angle
        // spiral between RockMinGap and RockSpread, turned by the volley's seed so each volley differs.
        public static Vector3 RockSpot(CreatureMotionProfile M, int i, int seed)
        {
            if (M == null || i <= 0) return Vector3.zero;
            float lo = Mathf.Max(0f, M.RockMinGap), hi = Mathf.Max(lo, M.RockSpread);
            float h = Mathf.Sin((i * 7.13f + seed * 3.71f) * 12.9898f) * 43758.5453f;
            h -= Mathf.Floor(h);
            float ang = i * 137.50776f + seed * 53f;
            float r = Mathf.Lerp(lo, hi, h);
            return Quaternion.Euler(0f, ang, 0f) * Vector3.forward * r;
        }

        void TickRockfall()
        {
            var M = Motion;
            if (M == null || !AutoCharge || !M.RockEnabled) return;
            bool boss = GetComponent<BossPulse>() != null;
            if (!boss) return;
            if (M.RockOnlyEnraged && !Enraged) { _rkCd = Mathf.Max(0f, M.RockFirstDelay); return; }
            if (_rkCd < 0f) _rkCd = Mathf.Max(0f, M.RockFirstDelay);
            _rkCd -= Time.deltaTime;
            Vector3 gap = _target.position - transform.position; gap.y = 0f;
            if (!RockDue(M, boss, Enraged, gap.magnitude, _rkCd)) return;
            _rkCd = Mathf.Max(0.5f, M.RockEvery);
            SendRocks(M, _target.position, _target.GetComponent<Combatant>(), null);
        }

        // A volley around 'at' (her feet). Returns the rocks made (also added to 'made' when given).
        int SendRocks(CreatureMotionProfile M, Vector3 at, Combatant victim, List<FallingRock> made)
        {
            int n = Mathf.Clamp(M.RockCount, 0, 12);
            if (n == 0) return 0;
            RockVolleys++;
            float dmg = (Data != null ? Data.Attack : 8f) * AttackMul * Mathf.Max(0f, M.RockDamageMul);
            int seed = RockVolleys * 31 + Mathf.RoundToInt(at.x * 7f + at.z * 13f);
            int sent = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = at + RockSpot(M, i, seed);
                p.y = RockGroundY(p, at.y);
                var r = FallingRock.Spawn(p, M, dmg, victim, i * Mathf.Max(0f, M.RockStagger), seed + i * 17);
                if (r == null) continue;
                sent++;
                made?.Add(r);
            }
            RocksSent += sent;
            return sent;
        }

        static readonly RaycastHit[] _rkHits = new RaycastHit[8];
        static float RockGroundY(Vector3 p, float fallback)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, _rkHits, 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue, y = fallback;
            for (int i = 0; i < n; i++)
            {
                var h = _rkHits[i];
                if (h.collider.attachedRigidbody != null || h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return y;
        }

        // Self-test: a volley around a given spot, without waiting for the boss to enrage.
        internal int RockfallForTest(Vector3 at, Combatant victim, List<FallingRock> made) => SendRocks(Motion, at, victim, made);
    }
}
