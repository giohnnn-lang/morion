using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Skid marks: while a knockback slide carries someone over soil, each skid-dust puff (Combatant.KnockPuff)
    // also scrapes the ground from the last puff's point to this one, so a hard hit leaves two short grooves
    // behind the one it shoved. Points of one slider within SkidJoin seconds join into one streak. Drawn into the
    // shared print mesh; the Morion/Print shader draws a scraped strip when the quad's uv x sits at 11..13
    // (uv y runs along the streak in metres, so the grooves' wobble carries on from piece to piece).
    public partial class Footprints
    {
        struct Skid { public Vector3 A, B, Right; public float Born, Alpha, V0, V1; }
        struct SkidHead { public Vector3 P; public float T, V; }

        readonly List<Skid> _skids = new();
        readonly Dictionary<int, SkidHead> _skidHeads = new();

        public int SkidCount => _skids.Count;
        public int SkidsMade { get; private set; }
        public int SkidsDrawn { get; private set; }
        public int SkidStreaks { get; private set; }
        public Vector3 SkidStartOf(int i) => i >= 0 && i < _skids.Count ? _skids[i].A : Vector3.zero;
        public Vector3 SkidEndOf(int i) => i >= 0 && i < _skids.Count ? _skids[i].B : Vector3.zero;
        public float SkidWidthOf(int i) => i >= 0 && i < _skids.Count ? _skids[i].Right.magnitude * 2f : 0f;
        public float SkidAlphaOf(int i) => i >= 0 && i < _skids.Count ? SkidStrength(_skids[i], Time.time, Look) : 0f;

        // Only soil takes a scrape (stone and wood just dust, water splashes).
        public static bool SkidOn(StepSurface s) => s == StepSurface.Soil;

        static float SkidStrength(Skid k, float now, LookProfile L) => SkidFadeAt(k.Alpha, now - k.Born, L);

        // Full strength for SkidStay seconds, then an eased fade over SkidFade seconds.
        public static float SkidFadeAt(float alpha, float age, LookProfile L)
        {
            float stay = Mathf.Max(0f, L.SkidStay);
            if (age <= stay) return alpha;
            float u = (age - stay) / Mathf.Max(0.05f, L.SkidFade);
            return u >= 1f ? 0f : alpha * (1f - u) * (1f - u);
        }

        // Called by a sliding combatant at each skid puff (key = the slider, root = its transform).
        public static void LeaveSkid(int key, Vector3 feet, Transform root, float groundY)
        {
            var L = Look;
            if (Instance == null || L == null || !L.SkidMarksEnabled || !L.PrintsEnabled) return;
            if (Wading.InWater(feet)) return;
            Instance._ignore = root;
            Instance.AddSkidPoint(key, feet, groundY, Time.time);
        }

        // Adds a slide point; returns true when it laid a piece from the slider's last point.
        internal bool AddSkidPoint(int key, Vector3 feet, float groundY, float now)
        {
            var L = Look;
            Vector3 point = new Vector3(feet.x, groundY, feet.z), normal = Vector3.up;
            if (FindGround(feet, out var hit)) { point = hit.point; normal = hit.normal; }
            point += normal * (L.PrintLift + 0.002f);   // just above her prints
            bool flat = Vector3.Angle(normal, Vector3.up) <= L.PrintMaxSlope;

            if (!_skidHeads.TryGetValue(key, out var head) || now - head.T > Mathf.Max(0.01f, L.SkidJoin) || !flat
                || Vector3.Distance(head.P, point) > Mathf.Max(0.05f, L.SkidMaxStep))
            {
                if (flat) { _skidHeads[key] = new SkidHead { P = point, T = now, V = 0f }; SkidStreaks++; }
                else _skidHeads.Remove(key);
                return false;
            }
            Vector3 dir = point - head.P;
            float len = dir.magnitude;
            if (len < Mathf.Max(0.001f, L.SkidMinStep)) { head.T = now; _skidHeads[key] = head; return false; }
            Vector3 along = Vector3.ProjectOnPlane(dir, normal);
            if (along.sqrMagnitude < 1e-8f) along = dir;
            var right = Vector3.Cross(normal, along.normalized).normalized * (Mathf.Max(0.01f, L.SkidWidth) * 0.5f);
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            var k = new Skid
            {
                A = head.P, B = point, Right = right, Born = now, V0 = head.V, V1 = head.V + len,
                Alpha = Mathf.Clamp01(L.SkidAlpha + L.PrintWetAlpha * wet),
            };
            while (_skids.Count >= Mathf.Max(1, L.SkidMax)) _skids.RemoveAt(0);
            _skids.Add(k);
            SkidsMade++;
            _skidHeads[key] = new SkidHead { P = point, T = now, V = k.V1 };
            return true;
        }

        partial void ExpireSkids(float now)
        {
            var L = Look;
            for (int i = _skids.Count - 1; i >= 0; i--)
                if (SkidStrength(_skids[i], now, L) <= 0.002f && now - _skids[i].Born > L.SkidStay) _skids.RemoveAt(i);
            SkidsDrawn = 0;
        }

        partial void DrawSkids(float now)
        {
            var L = Look;
            var tint = L.PrintColor;
            for (int i = 0; i < _skids.Count; i++)
            {
                var k = _skids[i];
                float a = SkidStrength(k, now, L);
                if (a <= 0.002f) continue;
                int b = _v.Count;
                _v.Add(k.A - k.Right); _v.Add(k.A + k.Right); _v.Add(k.B + k.Right); _v.Add(k.B - k.Right);
                // uv x 11..13 marks a scraped strip for the shader (centred on 12); y = metres along the streak
                _uv.Add(new Vector2(11f, k.V0)); _uv.Add(new Vector2(13f, k.V0)); _uv.Add(new Vector2(13f, k.V1)); _uv.Add(new Vector2(11f, k.V1));
                var c = new Color(tint.r, tint.g, tint.b, a);
                _c.Add(c); _c.Add(c); _c.Add(c); _c.Add(c);
                _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
                SkidsDrawn++;
            }
        }

        partial void ClearSkids() { _skids.Clear(); _skidHeads.Clear(); SkidsMade = 0; SkidsDrawn = 0; SkidStreaks = 0; }

        partial void AgeSkids(float seconds)
        {
            for (int i = 0; i < _skids.Count; i++) { var k = _skids[i]; k.Born -= seconds; _skids[i] = k; }
        }
    }
}
