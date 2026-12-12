using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Slime trail: a hopping slime leaves a round wet patch on the ground at each touchdown (MonsterBounce.TouchdownFx
    // calls LeaveSmear), bigger for a bigger slime, on any dry ground. Patches dry off quicker than prints fade. Each
    // is turned by a hash of where it lies, so the shader's wobbly edge differs from patch to patch. Drawn into the
    // shared print mesh; the Morion/Print shader draws a patch when the quad's uv x sits at 7..9.
    public partial class Footprints
    {
        readonly List<Print> _smears = new();   // Right and Fwd carry the patch's half width and half length

        public int SmearCount => _smears.Count;
        public int SmearsMade { get; private set; }
        public int SmearsDrawn { get; private set; }
        public int SmearsRefused { get; private set; }   // ground too steep under it
        public Vector3 SmearPointOf(int i) => i >= 0 && i < _smears.Count ? _smears[i].P : Vector3.zero;
        public float SmearAlphaOf(int i) => i >= 0 && i < _smears.Count ? SmearStrength(_smears[i], Time.time, Look) : 0f;
        public float SmearWidthOf(int i) => i >= 0 && i < _smears.Count ? _smears[i].Right.magnitude * 2f : 0f;

        // Does this species leave wet patches (the comma list in LookProfile.SlimeTrailSpecies)?
        public static bool SmearsFor(LookProfile L, string species)
        {
            if (L == null || string.IsNullOrEmpty(species) || string.IsNullOrEmpty(L.SlimeTrailSpecies)) return false;
            foreach (var part in L.SlimeTrailSpecies.Split(','))
                if (string.Equals(part.Trim(), species, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // A stable turn (deg) for a patch at this spot, so the same spot always gets the same wobble.
        public static float SmearTurn(Vector3 at)
        {
            float h = Mathf.Sin(at.x * 12.9898f + at.z * 78.233f) * 43758.5453f;
            return (h - Mathf.Floor(h)) * 360f;
        }

        static float SmearStrength(Print p, float now, LookProfile L)
        {
            float age = now - p.Born;
            if (age <= p.Stay) return p.Alpha;
            float k = (age - p.Stay) / Mathf.Max(0.05f, L.SlimeTrailFade);
            return k >= 1f ? 0f : p.Alpha * (1f - k) * (1f - k);
        }

        // Called at a creature's touchdown; scale is the creature's size against a plain one.
        public static void LeaveSmear(string species, Vector3 at, float scale, Transform root, float groundY)
        {
            var L = Look;
            if (Instance == null || L == null || !L.SlimeTrailEnabled || !L.PrintsEnabled || !SmearsFor(L, species)) return;
            if (Wading.InWater(at)) return;
            Instance._ignore = root;
            Instance.AddSmear(at, scale, groundY);
        }

        internal bool AddSmear(Vector3 at, float scale, float groundY)
        {
            var L = Look;
            Vector3 facing = Quaternion.Euler(0f, SmearTurn(at), 0f) * Vector3.forward;
            if (!Lay(false, at, facing, groundY, out var p)) { SmearsRefused++; return false; }
            float s = Mathf.Clamp(scale, 0.25f, Mathf.Max(0.25f, L.SlimeTrailMaxScale));
            p.Right *= L.SlimeTrailSize.x * 0.5f * s;
            p.Fwd *= L.SlimeTrailSize.y * 0.5f * s;
            p.Stay = Mathf.Max(0f, L.SlimeTrailStay);
            p.Alpha = Mathf.Clamp01(p.Alpha * Mathf.Max(0f, L.SlimeTrailStrength));
            while (_smears.Count >= Mathf.Max(1, L.SlimeTrailMax)) _smears.RemoveAt(0);
            _smears.Add(p);
            SmearsMade++;
            return true;
        }

        partial void ExpireSmears(float now)
        {
            var L = Look;
            for (int i = _smears.Count - 1; i >= 0; i--)
                if (SmearStrength(_smears[i], now, L) <= 0.002f && now - _smears[i].Born > _smears[i].Stay) _smears.RemoveAt(i);
            SmearsDrawn = 0;
        }

        partial void DrawSmears(float now)
        {
            var L = Look;
            var tint = L.PrintColor;
            for (int i = 0; i < _smears.Count; i++)
            {
                var p = _smears[i];
                float a = SmearStrength(p, now, L);
                if (a <= 0.002f) continue;
                Vector3 r = p.Right, f = p.Fwd;
                int b = _v.Count;
                _v.Add(p.P - r - f); _v.Add(p.P + r - f); _v.Add(p.P + r + f); _v.Add(p.P - r + f);
                // uv x 7..9 marks a wet patch for the shader (centred on 8)
                _uv.Add(new Vector2(7f, -1f)); _uv.Add(new Vector2(9f, -1f)); _uv.Add(new Vector2(9f, 1f)); _uv.Add(new Vector2(7f, 1f));
                var c = new Color(tint.r, tint.g, tint.b, a);
                _c.Add(c); _c.Add(c); _c.Add(c); _c.Add(c);
                _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
                SmearsDrawn++;
            }
        }

        partial void ClearSmears() { _smears.Clear(); SmearsMade = 0; SmearsDrawn = 0; SmearsRefused = 0; }

        partial void AgeSmears(float seconds)
        {
            for (int i = 0; i < _smears.Count; i++) { var p = _smears[i]; p.Born -= seconds; _smears[i] = p; }
        }
    }
}
