using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public partial class GrassField
    {
        // Flower clumps whose base lies within r of p (horizontally), among the cells already grown: the base
        // point on the ground and the height of the heads above it (stems reach about 0.9 of the clump height).
        // Fills both lists and returns the count. Used by PetalPuffs.
        public int FlowersNear(Vector3 p, float r, List<Vector3> bases, List<float> heads)
        {
            bases.Clear(); heads.Clear();
            var D = Data;
            if (D == null || r <= 0f) return 0;
            float size = Mathf.Max(2f, D.GrassCellSize), r2 = r * r;
            int x0 = Mathf.FloorToInt((p.x - r) / size), x1 = Mathf.FloorToInt((p.x + r) / size);
            int z0 = Mathf.FloorToInt((p.z - r) / size), z1 = Mathf.FloorToInt((p.z + r) / size);
            for (int kx = x0; kx <= x1; kx++)
                for (int kz = z0; kz <= z1; kz++)
                {
                    if (!_cells.TryGetValue(new Vector2Int(kx, kz), out var c) || c.Flowers == null) continue;
                    foreach (var m in c.Flowers)
                    {
                        Vector3 b = m.GetColumn(3);
                        float dx = b.x - p.x, dz = b.z - p.z;
                        if (dx * dx + dz * dz > r2) continue;
                        bases.Add(b);
                        heads.Add(((Vector3)m.GetColumn(1)).magnitude * 0.9f);
                    }
                }
            return bases.Count;
        }
    }
}
