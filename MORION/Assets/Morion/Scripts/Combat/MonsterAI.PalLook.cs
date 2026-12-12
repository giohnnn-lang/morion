using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Resting monsters are a little social: when it looks around, now and then it turns to face the nearest calm
    // packmate close by (one not already in front) instead of a random way, so a group at rest reads as a group. Numbers: CreatureMotionProfile.PalLook.
    public partial class MonsterAI
    {
        public int PalLooks { get; private set; }
        public MonsterAI LastPal { get; private set; }

        // Index of the nearest point within range on the ground plane (-1: none). Points on top of `me` are skipped.
        public static int NearestWithin(Vector3 me, IList<Vector3> others, float range)
        {
            int best = -1; float bestD = range;
            for (int i = 0; i < others.Count; i++)
            {
                Vector3 d = others[i] - me; d.y = 0f;
                float m = d.magnitude;
                if (m < 1e-3f || m > bestD) continue;
                bestD = m; best = i;
            }
            return best;
        }

        // A packmate already in front (less than a usual look-around turn away) is not worth turning to.
        public static bool PalWorthTurning(Vector3 facing, Vector3 to, float minDeg)
        {
            facing.y = 0f; to.y = 0f;
            if (to.sqrMagnitude < 1e-6f) return false;
            if (facing.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(facing, to) >= minDeg;
        }

        static readonly List<Vector3> _palPts = new List<Vector3>();
        static readonly List<MonsterAI> _palAis = new List<MonsterAI>();

        // The nearest living, calm (not attacking) packmate within range, or null.
        public MonsterAI NearestPal(float range)
        {
            _palPts.Clear(); _palAis.Clear();
            foreach (var o in Live)
            {
                if (o == null || o == this || o.Vanished || !o.isActiveAndEnabled || o.Attacking) continue;
                if (o._body != null && o._body.IsDead) continue;
                _palPts.Add(o.transform.position); _palAis.Add(o);
            }
            int i = NearestWithin(transform.position, _palPts, range);
            return i >= 0 ? _palAis[i] : null;
        }

        partial void PalLook(ref Vector3 dir)
        {
            var M = Motion;
            if (M == null || !M.PalLookEnabled || Random.value >= M.PalLookChance) return;
            var pal = NearestPal(Mathf.Max(0f, M.PalLookRange));
            if (pal == null) return;
            Vector3 to = pal.transform.position - transform.position; to.y = 0f;
            if (!PalWorthTurning(FacingFlat, to, M.LookAroundMinDeg)) return;   // already in view: a random look instead
            dir = to.normalized;
            LastPal = pal;
            PalLooks++;
        }
    }
}
