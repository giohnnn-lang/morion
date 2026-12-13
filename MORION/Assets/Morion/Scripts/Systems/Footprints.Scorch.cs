using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Scorch marks: where a fireball bursts (FireBlast.Spawn calls LeaveScorch) the ground under it keeps a round
    // sooty patch, and where a heavy creature's slam lands (MonsterAI.Slam) a wider dusty dent. A mark stays a few
    // seconds and fades. The ground is looked for straight down from the burst (creatures and loose props are
    // skipped), so a burst high in the air leaves nothing; no mark on water or on ground too steep. Each mark is
    // turned by a hash of where it lies, so the wobbly edge differs. Drawn into the shared print mesh with the
    // wet-patch shape of the Morion/Print shader (uv x 7..9), in its own colour. Numbers: LookProfile.Scorch*.
    public partial class Footprints
    {
        struct Scorch { public Print P; public Color C; }
        readonly List<Scorch> _scorches = new();

        public int ScorchCount => _scorches.Count;
        public int ScorchesMade { get; private set; }
        public int ScorchesDrawn { get; private set; }
        public int ScorchesRefused { get; private set; }   // no ground under it, water, or too steep
        public Vector3 ScorchPointOf(int i) => i >= 0 && i < _scorches.Count ? _scorches[i].P.P : Vector3.zero;
        public float ScorchWidthOf(int i) => i >= 0 && i < _scorches.Count ? _scorches[i].P.Right.magnitude * 2f : 0f;
        public float ScorchAlphaOf(int i) => i >= 0 && i < _scorches.Count ? ScorchStrength(_scorches[i].P, Time.time, Look) : 0f;
        public Color ScorchColorOf(int i) => i >= 0 && i < _scorches.Count ? _scorches[i].C : Color.clear;
        bool HasScorches => _scorches.Count > 0;

        // How strong a mark is t seconds after it was laid: full while it stays, then easing out over ScorchFade.
        public static float ScorchStrength(float age, float stay, float alpha, LookProfile L)
        {
            if (age <= stay) return alpha;
            float k = (age - stay) / Mathf.Max(0.05f, L.ScorchFade);
            return k >= 1f ? 0f : alpha * (1f - k) * (1f - k);
        }

        static float ScorchStrength(Print p, float now, LookProfile L) => ScorchStrength(now - p.Born, p.Stay, p.Alpha, L);

        // Called where a fireball bursts (slam = false) or a heavy slam lands (slam = true).
        public static void LeaveScorch(Vector3 at, bool slam)
        {
            var L = Look;
            if (Instance == null || L == null || !L.ScorchEnabled || !L.PrintsEnabled) return;
            Instance._ignore = null;
            Instance.AddScorch(at, slam, float.NaN);
        }

        // groundY: the height to use when no ground is found below (NaN = leave no mark then).
        internal bool AddScorch(Vector3 at, bool slam, float groundY)
        {
            var L = Look;
            Vector3 point;
            if (ScorchGround(at, L, out var hit)) point = hit;
            else if (!float.IsNaN(groundY)) point = new Vector3(at.x, groundY, at.z);
            else { ScorchesRefused++; return false; }
            if (Wading.InWater(point)) { ScorchesRefused++; return false; }
            Vector3 facing = Quaternion.Euler(0f, SmearTurn(point), 0f) * Vector3.forward;
            if (!Lay(false, point, facing, point.y, out var p)) { ScorchesRefused++; return false; }
            float half = Mathf.Max(0.05f, slam ? L.ScorchSlamSize : L.ScorchFireSize) * 0.5f;
            p.Right *= half; p.Fwd *= half;
            var c = slam ? L.ScorchSlamColor : L.ScorchFireColor;
            p.Stay = Mathf.Max(0f, L.ScorchStay);
            p.Alpha = Mathf.Clamp01(c.a);
            while (_scorches.Count >= Mathf.Max(1, L.ScorchMax)) _scorches.RemoveAt(0);
            _scorches.Add(new Scorch { P = p, C = c });
            ScorchesMade++;
            return true;
        }

        bool ScorchGround(Vector3 at, LookProfile L, out Vector3 point)
        {
            point = at;
            float reach = Mathf.Max(0.5f, L.ScorchReach);
            int n = Physics.RaycastNonAlloc(at + Vector3.up * 0.3f, Vector3.down, _hits, reach + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.attachedRigidbody != null) continue;                 // not on creatures or loose props
                if (h.collider.GetComponentInParent<Morion.Combat.Combatant>() != null) continue;
                if (h.distance < bestD) { bestD = h.distance; point = h.point; }
            }
            return bestD < float.MaxValue;
        }

        partial void ExpireScorches(float now)
        {
            var L = Look;
            for (int i = _scorches.Count - 1; i >= 0; i--)
            {
                var p = _scorches[i].P;
                if (ScorchStrength(p, now, L) <= 0.002f && now - p.Born > p.Stay) _scorches.RemoveAt(i);
            }
            ScorchesDrawn = 0;
        }

        partial void DrawScorches(float now)
        {
            var L = Look;
            for (int i = 0; i < _scorches.Count; i++)
            {
                var s = _scorches[i];
                float a = ScorchStrength(s.P, now, L);
                if (a <= 0.002f) continue;
                Vector3 r = s.P.Right, f = s.P.Fwd, at = s.P.P;
                int b = _v.Count;
                _v.Add(at - r - f); _v.Add(at + r - f); _v.Add(at + r + f); _v.Add(at - r + f);
                // uv x 7..9: the shader's round wobbly patch (centred on 8)
                _uv.Add(new Vector2(7f, -1f)); _uv.Add(new Vector2(9f, -1f)); _uv.Add(new Vector2(9f, 1f)); _uv.Add(new Vector2(7f, 1f));
                var c = new Color(s.C.r, s.C.g, s.C.b, a);
                _c.Add(c); _c.Add(c); _c.Add(c); _c.Add(c);
                _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
                ScorchesDrawn++;
            }
        }

        internal void ClearScorchesForTest() => ClearScorches();

        partial void ClearScorches() { _scorches.Clear(); ScorchesMade = 0; ScorchesDrawn = 0; ScorchesRefused = 0; }

        partial void AgeScorches(float seconds)
        {
            for (int i = 0; i < _scorches.Count; i++) { var s = _scorches[i]; s.P.Born -= seconds; _scorches[i] = s; }
        }
    }
}
