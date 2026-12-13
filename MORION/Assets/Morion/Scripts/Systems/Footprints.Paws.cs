using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Paw prints: a creature with paws (the fox) leaves a pair of small four-toed prints side by side at each
    // touchdown of its hop gait (MonsterBounce.TouchdownFx calls LeavePaws), on soft dry ground only. They age
    // and fade like her prints, but have their own list so her trail is untouched. Drawn into the same mesh; the
    // Morion/Print shader tells a paw from a sole by the paw quad's uv, which sits 4 to the right.
    public partial class Footprints
    {
        readonly List<Print> _paws = new();

        public int PawCount => _paws.Count;
        public int PawsMade { get; private set; }
        public int PawsDrawn { get; private set; }
        public int PawsRefused { get; private set; }   // ground too steep under a paw
        public Vector3 PawPointOf(int i) => i >= 0 && i < _paws.Count ? _paws[i].P : Vector3.zero;
        public float PawAlphaOf(int i) => i >= 0 && i < _paws.Count ? Strength(_paws[i], Time.time) : 0f;
        bool HasPaws => _paws.Count > 0 || _smears.Count > 0 || _skids.Count > 0 || HasScorches;   // any creature print (paws, slime patches, skid marks) or scorch mark

        // Does this species leave paw prints (the comma list in LookProfile.PawPrintSpecies)?
        public static bool PawsFor(LookProfile L, string species)
        {
            if (L == null || string.IsNullOrEmpty(species) || string.IsNullOrEmpty(L.PawPrintSpecies)) return false;
            foreach (var part in L.PawPrintSpecies.Split(','))
                if (string.Equals(part.Trim(), species, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // Called at a creature's touchdown: a pair of prints either side of where it stands.
        public static void LeavePaws(string species, Vector3 at, Vector3 facing, StepSurface ground, Transform root, float groundY)
        {
            var L = Look;
            if (Instance == null || L == null || !L.PawPrintsEnabled || !PawsFor(L, species)) return;
            if (L.PawPrintsSoftOnly && ground != StepSurface.Soil) return;
            if (Wading.InWater(at)) return;
            Instance._ignore = root;
            Instance.AddPawPair(at, facing, groundY);
        }

        internal int AddPawPair(Vector3 at, Vector3 facing, float groundY)
        {
            var L = Look;
            facing.y = 0f;
            if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, facing.normalized) * (L.PawPrintGap * 0.5f);
            int made = 0;
            for (int side = 0; side < 2; side++)
            {
                if (!Lay(side == 0, at + (side == 0 ? -across : across), facing, groundY, out var p)) { PawsRefused++; continue; }
                p.Alpha = Mathf.Clamp01(p.Alpha * Mathf.Max(0f, L.PawPrintStrength));
                while (_paws.Count >= Mathf.Max(2, L.PawPrintMax)) _paws.RemoveAt(0);
                _paws.Add(p);
                made++;
            }
            PawsMade += made;
            return made;
        }

        partial void ExpirePaws(float now)
        {
            for (int i = _paws.Count - 1; i >= 0; i--)
                if (Strength(_paws[i], now) <= 0.002f && now - _paws[i].Born > _paws[i].Stay) _paws.RemoveAt(i);
            PawsDrawn = 0;
            ExpireSmears(now);
            ExpireSkids(now);
            ExpireScorches(now);
        }

        // Smears live in Footprints.Smears; the paw hooks pass on to them.
        partial void ExpireSmears(float now);
        partial void DrawSmears(float now);
        partial void ClearSmears();
        partial void AgeSmears(float seconds);
        // Skid marks live in Footprints.Skids.
        partial void ExpireSkids(float now);
        partial void DrawSkids(float now);
        partial void ClearSkids();
        partial void AgeSkids(float seconds);
        // Scorch marks live in Footprints.Scorch.
        partial void ExpireScorches(float now);
        partial void DrawScorches(float now);
        partial void ClearScorches();
        partial void AgeScorches(float seconds);

        partial void DrawPaws(float now)
        {
            var L = Look;
            float hw = L.PawPrintSize.x * 0.5f, hl = L.PawPrintSize.y * 0.5f;
            var tint = L.PrintColor;
            for (int i = 0; i < _paws.Count; i++)
            {
                var p = _paws[i];
                float a = Strength(p, now);
                if (a <= 0.002f) continue;
                Vector3 r = p.Right * hw, f = p.Fwd * hl;
                int b = _v.Count;
                _v.Add(p.P - r - f); _v.Add(p.P + r - f); _v.Add(p.P + r + f); _v.Add(p.P - r + f);
                // uv x 3..5 marks a paw for the shader (centred on 4); y runs heel to toe as for a sole
                _uv.Add(new Vector2(3f, -1f)); _uv.Add(new Vector2(5f, -1f)); _uv.Add(new Vector2(5f, 1f)); _uv.Add(new Vector2(3f, 1f));
                var c = new Color(tint.r, tint.g, tint.b, a);
                _c.Add(c); _c.Add(c); _c.Add(c); _c.Add(c);
                _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
                PawsDrawn++;
            }
            DrawSmears(now);
            DrawSkids(now);
            DrawScorches(now);
        }

        partial void ClearPaws() { _paws.Clear(); PawsMade = 0; PawsDrawn = 0; PawsRefused = 0; ClearSmears(); ClearSkids(); ClearScorches(); }

        partial void AgePaws(float seconds)
        {
            for (int i = 0; i < _paws.Count; i++) { var p = _paws[i]; p.Born -= seconds; _paws[i] = p; }
            AgeSmears(seconds);
            AgeSkids(seconds);
            AgeScorches(seconds);
        }
    }
}
