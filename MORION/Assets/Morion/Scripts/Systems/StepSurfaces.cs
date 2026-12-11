using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public enum StepSurface { Soil, Stone, Wood }

    // What the foot lands on, read from the ground under it: the grass field's ground is soil; otherwise the
    // object's and material's names are matched against the word lists in SfxProfile (wood first, then stone),
    // and anything unmatched is soil. Answers are cached per collider, so a step costs one short raycast.
    public static class StepSurfaces
    {
        static readonly RaycastHit[] Hits = new RaycastHit[8];
        static readonly Dictionary<Collider, StepSurface> Cache = new Dictionary<Collider, StepSurface>();
        static string _stoneKeys, _woodKeys;
        static string[] _stone = new string[0], _wood = new string[0];

        public static int CacheSize => Cache.Count;
        public static string LastName { get; private set; } = "";

        // Surface under a foot. `self` = the walker's root, whose own colliders are skipped.
        public static StepSurface At(Vector3 foot, Transform self)
        {
            var P = Sfx.Profile;
            if (P == null || !P.StepSurfacesEnabled) return StepSurface.Soil;
            int n = Physics.RaycastNonAlloc(foot + Vector3.up * 0.4f, Vector3.down, Hits, 1.0f, ~0, QueryTriggerInteraction.Ignore);
            Collider best = null; float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i].collider;
                if (c == null || (self != null && c.transform.IsChildOf(self))) continue;
                if (Hits[i].distance < bestD) { bestD = Hits[i].distance; best = c; }
            }
            if (best == null) { LastName = ""; return StepSurface.Soil; }
            LastName = best.name;
            if (Cache.TryGetValue(best, out var s)) return s;
            var g = GrassField.Instance;
            if (g != null && g.IsGroundCollider(best)) s = StepSurface.Soil;
            else if (best is TerrainCollider) s = StepSurface.Soil;
            else
            {
                var r = best.GetComponent<Renderer>();
                string mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
                LastName = best.name + "/" + mat;
                s = Classify(best.name + " " + mat, P);
            }
            if (Cache.Count > 512) Cache.Clear();
            Cache[best] = s;
            return s;
        }

        // Name -> surface by the profile's word lists (wood first). Empty lists = always soil.
        public static StepSurface Classify(string name, Morion.Data.SfxProfile P)
        {
            if (string.IsNullOrEmpty(name) || P == null) return StepSurface.Soil;
            Refresh(P);
            string low = name.ToLowerInvariant();
            foreach (var k in _wood) if (low.Contains(k)) return StepSurface.Wood;
            foreach (var k in _stone) if (low.Contains(k)) return StepSurface.Stone;
            return StepSurface.Soil;
        }

        static void Refresh(Morion.Data.SfxProfile P)
        {
            if (P.StepStoneKeys != _stoneKeys) { _stoneKeys = P.StepStoneKeys; _stone = Split(_stoneKeys); Cache.Clear(); }
            if (P.StepWoodKeys != _woodKeys) { _woodKeys = P.StepWoodKeys; _wood = Split(_woodKeys); Cache.Clear(); }
        }

        static string[] Split(string keys)
        {
            var list = new List<string>();
            if (!string.IsNullOrEmpty(keys))
                foreach (var k in keys.Split(','))
                {
                    var t = k.Trim().ToLowerInvariant();
                    if (t.Length > 0) list.Add(t);
                }
            return list.ToArray();
        }

        public static void ClearCache() => Cache.Clear();
    }
}
