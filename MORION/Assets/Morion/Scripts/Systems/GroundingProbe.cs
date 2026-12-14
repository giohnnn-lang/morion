using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    // Measures how far a character's lowest skinned vertex sits above the ground under it (baked mesh, world
    // space). Used by the playtest to catch "walking on air" (gap > a few cm) and "sinking" (gap < 0).
    public static class GroundingProbe
    {
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        static Mesh _bake;

        public static bool GroundY(Transform root, out float y)
        {
            y = 0f;
            Vector3 o = root.position + Vector3.up * 1.0f;
            int n = Physics.RaycastNonAlloc(o, Vector3.down, Hits, 40f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                if (c == null || c is CharacterController || c.transform.IsChildOf(root)) continue;
                if (c.GetComponentInParent<Combatant>() != null) continue;
                if (Hits[i].distance < best) { best = Hits[i].distance; y = Hits[i].point.y; }
            }
            return best < float.MaxValue;
        }

        // Lowest world-space Y of all skinned/static meshes under root (particles/blob quads skipped).
        public static float LowestMeshY(Transform root)
        {
            float min = float.MaxValue;
            _bake ??= new Mesh();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!smr.enabled || smr.sharedMesh == null) continue;
                smr.BakeMesh(_bake, true);
                var m = smr.transform.localToWorldMatrix;
                foreach (var v in _bake.vertices) { float wy = m.MultiplyPoint3x4(v).y; if (wy < min) min = wy; }
            }
            if (min < float.MaxValue) return min;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                if (mf.sharedMesh.isReadable)
                {
                    var m = mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices) { float wy = m.MultiplyPoint3x4(v).y; if (wy < min) min = wy; }
                }
                else
                {
                    float wy = r.bounds.min.y;
                    if (wy < min) min = wy;
                }
            }
            return min;
        }

        public static string Report(string tag, Transform root)
        {
            bool g = GroundY(root, out float gy);
            float low = LowestMeshY(root);
            float gap = g && low < float.MaxValue ? low - gy : float.NaN;
            string extra = "";
            float footMin = float.MaxValue;
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t.name == "L_Foot" || t.name == "R_Foot") footMin = Mathf.Min(footMin, t.position.y);
            if (footMin < float.MaxValue) extra += $" footBoneY={footMin:F3}";
            var hm = root.GetComponent<Morion.Player.HeroineMotion>();
            if (hm != null) extra += $" ik={hm.FootIKWeight:F2} pelvis={hm.PelvisOffset:F3} sole={hm.SoleContact:F3}";
            var vis = root.Find("Visual");
            if (vis != null) extra += $" visualLocalY={vis.localPosition.y:F3}";
            return $"[GROUND] {tag} rootY={root.position.y:F3} groundY={(g ? gy.ToString("F3") : "none")} lowY={low:F3} gap={gap:F3} rootGap={(g ? (root.position.y - gy).ToString("F3") : "nan")}{extra}";
        }
    }
}
