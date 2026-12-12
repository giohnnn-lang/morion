using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Monsters after her no longer pile into one spot: each is pushed away from packmates closer than SpacingRadius,
    // harder the closer they are. Once it is in biting range the push only slides it sideways around her, so a pack
    // fans out around her instead of queueing behind the first one. Numbers: CreatureMotionProfile.Spacing.
    public partial class MonsterAI
    {
        static readonly List<Vector3> SpacingOthers = new List<Vector3>();

        public float SpacingNow { get; private set; }   // push speed this frame (m/s)

        // Flat push away from one neighbour: weight 1 when touching, 0 at the radius and beyond.
        public static Vector3 SpacingPush(Vector3 self, Vector3 other, float radius)
        {
            Vector3 d = self - other; d.y = 0f;
            float m = d.magnitude;
            if (radius <= 0f || m >= radius || m < 1e-3f) return Vector3.zero;
            return d / m * (1f - m / radius);
        }

        // Sum of the pushes, kept to the sideways part when in range of the target, capped at 1.
        public static Vector3 SpacingSum(Vector3 self, IList<Vector3> others, float radius, Vector3 toTarget, bool inRange)
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < others.Count; i++) push += SpacingPush(self, others[i], radius);
            toTarget.y = 0f;
            if (inRange && toTarget.sqrMagnitude > 1e-4f) { Vector3 n = toTarget.normalized; push -= n * Vector3.Dot(push, n); }
            return Vector3.ClampMagnitude(push, 1f);
        }

        void SpacingSteer(ref Vector3 move, Vector3 toTarget, bool engaged, bool inRange)
        {
            var M = Motion;
            SpacingNow = 0f;
            if (M == null || !M.SpacingEnabled || !engaged || Data == null) return;
            SpacingOthers.Clear();
            Vector3 me = transform.position;
            float r2 = M.SpacingRadius * M.SpacingRadius;
            foreach (var o in Live)
            {
                if (o == null || o == this || o.Vanished || (o._body != null && o._body.IsDead)) continue;
                Vector3 p = o.transform.position;
                if ((p - me).sqrMagnitude < r2) SpacingOthers.Add(p);
            }
            if (SpacingOthers.Count == 0) return;
            Vector3 push = SpacingSum(me, SpacingOthers, M.SpacingRadius, toTarget, inRange) * Data.MoveSpeed * M.SpacingStrength;
            SpacingNow = push.magnitude;
            move = Vector3.ClampMagnitude(move + push, Data.MoveSpeed);
        }
    }
}
