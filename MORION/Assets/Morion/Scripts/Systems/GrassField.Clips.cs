using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    // Cut grass flies when a swing's blade point is over the grass field: one short raycast down from the point
    // must land on the field's own ground (flat enough to grow grass) inside the drawn radius. The bits are
    // the hit-spark particles in two greens, so there is no extra particle system. Creatures and villagers
    // standing at the point are looked through, since most swings land on one.
    public partial class GrassField
    {
        static readonly RaycastHit[] ClipHits = new RaycastHit[8];

        public static int ClipBursts { get; private set; }
        public static int LastClipCount { get; private set; }

        // True when `p` is over grass that is drawn now; `ground` = the point on the ground under it.
        public static bool OverGrass(Vector3 p, Transform self, out Vector3 ground)
        {
            ground = p;
            var g = Instance;
            if (g == null || g._groundCol == null) return false;
            var D = g.Data;
            if (!D.GrassEnabled) return false;
            float dx = p.x - g.Focus.x, dz = p.z - g.Focus.z;
            if (dx * dx + dz * dz > D.GrassRadius * D.GrassRadius) return false;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, ClipHits, 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool onGrass = false;
            for (int i = 0; i < n; i++)
            {
                var c = ClipHits[i].collider;
                if (c == null || (self != null && c.transform.IsChildOf(self))) continue;
                if (c.GetComponentInParent<Combatant>() != null || c.GetComponentInParent<NpcLife>() != null) continue;   // the creature being hit stands on the grass, it is not the ground
                if (ClipHits[i].distance >= best) continue;
                best = ClipHits[i].distance;
                onGrass = c == g._groundCol && ClipHits[i].normal.y >= D.GrassMinUp;
                ground = ClipHits[i].point;
            }
            return onGrass;
        }

        // A spot on the drawn grass near `centre`: `centre` itself, else rings 2 m apart in 16 directions out to
        // `maxR` (the heroine may stand on a path or plaza). Used by the self-tests.
        public static bool FindGrassNear(Vector3 centre, float maxR, Transform self, out Vector3 spot, out Vector3 ground)
        {
            spot = centre;
            if (OverGrass(spot, self, out ground)) return true;
            for (float r = 2f; r < maxR; r += 2f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    spot = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (OverGrass(spot, self, out ground)) return true;
                }
            spot = centre;
            return false;
        }

        // How many bits a swing throws: swing 2 is the finisher, -1 the spin skill.
        public static int ClipsFor(Morion.Data.LookProfile D, int swing)
        {
            if (D == null || !D.GrassClipsEnabled) return 0;
            return Mathf.Max(0, swing < 0 ? D.GrassClipsSkill : swing == 2 ? D.GrassClipsFinisher : D.GrassClips);
        }

        // Throw clippings at the blade point if it is over grass; returns how many were thrown.
        public static int Clip(Vector3 point, int swing, Transform self)
        {
            var g = Instance;
            if (g == null) return 0;
            var D = g.Data;
            int count = ClipsFor(D, swing);
            if (count <= 0 || !OverGrass(point, self, out var ground)) return 0;
            LastClipCount = count;
            ClipBursts++;
            var fx = HitFeedback.Instance;
            if (fx != null)
            {
                Vector3 at = ground + Vector3.up * Mathf.Max(0f, D.GrassClipLift);
                int fresh = (count + 1) / 2;
                fx.Burst(at, fresh, D.GrassClipColor);
                if (count - fresh > 0) fx.Burst(at, count - fresh, D.GrassClipColorDark);
            }
            return count;
        }
    }
}
