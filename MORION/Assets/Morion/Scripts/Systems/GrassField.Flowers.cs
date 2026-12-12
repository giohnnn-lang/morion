using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Wildflowers: small clumps of 3 stems with a 5-petal flower each, grown in meadow patches (Perlin
    // noise) on the same ground cells as the grass, never on the paths, drawn instanced with a copy of the
    // grass material in flower mode (petals marked by vertex colour, colour picked per clump). They sway
    // and part around the heroine with the grass. Tunables: LookProfile (Flower*, Petal*).
    public partial class GrassField
    {
        Mesh _flowerMesh;
        Material _flowerMat;
        int _flowerMeshKey, _flowerBudget;

        public int DrawnFlowers { get; private set; }

        public int CachedFlowers
        {
            get { int n = 0; foreach (var c in _cells.Values) n += c.Flowers.Length; return n; }
        }

        public IEnumerable<Vector3> AllFlowers()
        {
            foreach (var c in _cells.Values)
                foreach (var m in c.Flowers) yield return m.GetColumn(3);
        }

        // The flower clump nearest to a point (within reach, horizontally): the top of its stems, where the
        // heads are (stems reach about 0.9 of the clump height). Used by butterflies to land on.
        public bool NearestFlowerTop(Vector3 near, float reach, out Vector3 top)
        {
            top = near;
            float best = reach * reach; bool found = false;
            foreach (var c in _cells.Values)
                foreach (var m in c.Flowers)
                {
                    Vector3 p = m.GetColumn(3);
                    float dx = p.x - near.x, dz = p.z - near.z, d = dx * dx + dz * dz;
                    if (d >= best) continue;
                    best = d; found = true;
                    top = p + Vector3.up * (((Vector3)m.GetColumn(1)).magnitude * 0.9f);
                }
            return found;
        }

        public static bool InMeadow(float x, float z, LookProfile D)
        {
            float s = Mathf.Max(0.5f, D.FlowerPatchSize);
            return Mathf.PerlinNoise(x / s + 31.7f, z / s + 12.3f) > D.FlowerPatchThreshold;
        }

        partial void GrowFlowers(Vector2Int key, LookProfile D, Cell cell)
        {
            if (!D.FlowersEnabled || D.FlowerDensity <= 0f) return;
            float size = Mathf.Max(2f, D.GrassCellSize);
            var rng = new System.Random(key.x * 92837111 ^ key.y * 689287499 ^ 0x2c1b3c6d);
            int want = Mathf.Clamp(Mathf.RoundToInt(D.FlowerDensity * size * size), 0, 2000);
            var list = new List<Matrix4x4>();
            float keep = PathKeepOut;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < want; i++)
            {
                float x = (key.x + (float)rng.NextDouble()) * size;
                float z = (key.y + (float)rng.NextDouble()) * size;
                float yaw = (float)rng.NextDouble() * 360f, hr = (float)rng.NextDouble();
                if (!InMeadow(x, z, D)) continue;
                if (PathDistance(new Vector3(x, 0f, z)) < keep) continue;
                if (WaterPonds.Covers(x, z, D.WaterGrassMargin)) continue;
                if (!GroundAt(x, z, D, out Vector3 hit)) continue;
                float h = Mathf.Lerp(D.FlowerHeightMin, D.FlowerHeightMax, hr);
                list.Add(Matrix4x4.TRS(hit, Quaternion.Euler(0f, yaw, 0f), new Vector3(1f, h, 1f)));
                minY = Mathf.Min(minY, hit.y); maxY = Mathf.Max(maxY, hit.y);
            }
            cell.Flowers = list.ToArray();
            if (list.Count > 0 && cell.Tufts.Length == 0)
            {
                var center = new Vector3((key.x + 0.5f) * size, (minY + maxY) * 0.5f + D.FlowerHeightMax * 0.5f, (key.y + 0.5f) * size);
                cell.Bounds = new Bounds(center, new Vector3(size + 2f, (maxY - minY) + D.FlowerHeightMax + 2f, size + 2f));
            }
        }

        void EnsureFlowerMesh(LookProfile D)
        {
            int key = Mathf.RoundToInt(D.FlowerPetalRadius * 1e4f);
            if (_flowerMesh != null && key == _flowerMeshKey) return;
            _flowerMeshKey = key;
            if (_flowerMesh != null) Destroy(_flowerMesh);
            _flowerMesh = BuildFlowerClump(D.FlowerPetalRadius);
        }

        // 3 stems (uv.y 0 root .. 1 top, vertex alpha 0) each topped by a 5-petal flower (alpha 1) with a
        // small centre (alpha 0.75). Height 1; the instance y scale sets the real height.
        public static Mesh BuildFlowerClump(float petal)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var n = new List<Vector3>(); var t = new List<int>();
            var rng = new System.Random(4321);
            void Vert(Vector3 p, float h, float a) { v.Add(p); uv.Add(new Vector2(0.5f, h)); col.Add(new Color(1f, 1f, 1f, a)); n.Add(Vector3.up); }
            for (int s = 0; s < 3; s++)
            {
                float ang = s * 2.094f + (float)rng.NextDouble() * 0.6f;
                var root = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.05f;
                float hMul = 0.75f + 0.25f * (float)rng.NextDouble();
                var lean = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.06f;
                var side = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 0.006f;
                int b = v.Count;
                for (int k = 0; k <= 2; k++)
                {
                    float h = k / 2f;
                    var c = root + Vector3.up * (h * hMul) + lean * (h * h);
                    Vert(c - side, h * hMul, 0f); Vert(c + side, h * hMul, 0f);
                }
                for (int k = 0; k < 2; k++) { int a = b + k * 2; t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3); }

                // flower head at the stem top, tipped a little toward the outside so the 3/4 camera sees it
                var top = root + Vector3.up * hMul + lean;
                float uvTop = hMul;
                var tilt = Quaternion.AngleAxis(18f, new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)));
                float r = petal * (0.85f + 0.3f * (float)rng.NextDouble());
                int ci = v.Count;
                Vert(top + Vector3.up * 0.004f, uvTop, 1f);
                float rot = (float)rng.NextDouble() * 6.283f;
                for (int p = 0; p < 5; p++)
                {
                    float a0 = rot + p * 1.2566f;
                    Vector3 Dir(float a) => tilt * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int i0 = v.Count;
                    Vert(top + Dir(a0 - 0.42f) * r * 0.55f, uvTop, 1f);
                    Vert(top + Dir(a0) * r + Vector3.up * 0.008f, uvTop, 1f);
                    Vert(top + Dir(a0 + 0.42f) * r * 0.55f, uvTop, 1f);
                    t.Add(ci); t.Add(i0); t.Add(i0 + 1);
                    t.Add(ci); t.Add(i0 + 1); t.Add(i0 + 2);
                }
                // centre: a small raised triangle pair marked alpha 0.75
                int cc = v.Count; float cr = r * 0.28f;
                Vert(top + Vector3.up * 0.012f + tilt * new Vector3(-cr, 0f, -cr), uvTop, 0.75f);
                Vert(top + Vector3.up * 0.012f + tilt * new Vector3(cr, 0f, -cr), uvTop, 0.75f);
                Vert(top + Vector3.up * 0.012f + tilt * new Vector3(-cr, 0f, cr), uvTop, 0.75f);
                Vert(top + Vector3.up * 0.012f + tilt * new Vector3(cr, 0f, cr), uvTop, 0.75f);
                t.Add(cc); t.Add(cc + 2); t.Add(cc + 1); t.Add(cc + 1); t.Add(cc + 2); t.Add(cc + 3);
            }
            var m = new Mesh { name = "FlowerClump" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        partial void PushFlowerMaterial(LookProfile D)
        {
            DrawnFlowers = 0;
            _flowerBudget = Mathf.Max(0, D.FlowerMax);
            if (!D.FlowersEnabled || _mat == null) return;
            EnsureFlowerMesh(D);
            if (_flowerMat == null) _flowerMat = new Material(_mat) { name = "Flowers (runtime)", enableInstancing = true };
            else _flowerMat.CopyPropertiesFromMaterial(_mat);
            _flowerMat.SetFloat("_FlowerMode", 1f);
            _flowerMat.SetColor("_PetalA", D.PetalA);
            _flowerMat.SetColor("_PetalB", D.PetalB);
            _flowerMat.SetColor("_PetalC", D.PetalC);
            _flowerMat.SetVector("_PetalWeights", new Vector4(D.PetalWeights.x, D.PetalWeights.y, D.PetalWeights.z, 0f));
            _flowerMat.SetColor("_CenterColor", D.FlowerCenter);
            _flowerMat.SetFloat("_TipBlend", 0f);
        }

        partial void DrawFlowers(Cell cell, RenderParams rp)
        {
            if (_flowerMat == null || _flowerMesh == null || cell.Flowers.Length == 0 || _flowerBudget <= 0 || !Data.FlowersEnabled) return;
            int n = Mathf.Min(cell.Flowers.Length, _flowerBudget);
            if (InstancingAvailable)
            {
                var fp = rp;
                fp.material = _flowerMat;
                try
                {
                    for (int s = 0; s < n; s += 1023)
                        Graphics.RenderMeshInstanced(fp, _flowerMesh, 0, cell.Flowers, Mathf.Min(1023, n - s), s);
                }
                catch (System.InvalidOperationException e)
                {
                    InstancingAvailable = false;
                    Debug.LogWarning("[MORION] GrassField: instanced flower draw refused (" + e.Message + "); flowers are grown but not drawn.");
                }
            }
            _flowerBudget -= n;
            DrawnFlowers += n;
        }

        partial void DestroyFlowers()
        {
            if (_flowerMat != null) Destroy(_flowerMat);
            if (_flowerMesh != null) Destroy(_flowerMesh);
        }
    }
}
