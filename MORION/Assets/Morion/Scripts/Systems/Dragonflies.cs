using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Dragonflies over the ponds by day. Near a pond (LookProfile.Ponds) a few patrol the water: each hovers
    // nearly still with its wings a blur, then darts fast and straight to another spot over the water or just
    // past the shore, easing in and out of the dash, its body tipping nose-down as it speeds off and nose-up as it
    // brakes. Now and then a dash that ends over the water turns into a dip that touches it and leaves a small
    // ring (Wading.AddRing). They dart off when the heroine comes close. Body (two crossed quads) and four wings
    // are leaf-shaped quads drawn with the drifting-leaf material (Resources/MorionFeel/MoteLeaf), so there are
    // no assets or objects. Count fades with AmbientMotes.Night. Tunables: LookProfile.Dragonfly*. Boots itself.
    public class Dragonflies : MonoBehaviour
    {
        public static Dragonflies Instance { get; private set; }

        public class Fly
        {
            public Vector3 Pos, From, To, Facing = Vector3.forward, Heading = Vector3.forward;
            public float Hover, T, Dur, Scale, WingPhase, Pitch, Speed, Seed;
            public bool Darting, Dipping, Ringed;
            public int Colour, Pond = -1;
            public bool Hovering => !Darting && !Dipping;
        }

        readonly List<Fly> _flies = new List<Fly>();
        Mesh[] _bodies; Mesh _wing;
        Color[] _bodyColours; Color _wingColour; float _wingAlpha = -1f;
        Material _mat;
        Transform _player;
        float _playerScan;

        public IReadOnlyList<Fly> Flies => _flies;
        public int ActiveCount { get; private set; }
        public int Darts { get; private set; }
        public int Dips { get; private set; }
        public int Flees { get; private set; }
        public int PondIndex { get; private set; } = -1;
        public float Surface { get; private set; }
        public Transform Player => _player;
        // Tests: pick the pond as if the heroine stood here (flee still uses the real heroine).
        public Vector3? FocusForTest;

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Dragonflies").AddComponent<Dragonflies>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mat = Resources.Load<Material>("MorionFeel/MoteLeaf");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            FreeMeshes();
        }

        void FreeMeshes()
        {
            if (_bodies != null) foreach (var m in _bodies) if (m != null) Destroy(m);
            if (_wing != null) Destroy(_wing);
            _bodies = null; _wing = null;
        }

        // A leaf quad (uv.x along its length, so the leaf shape points both ways) from a to b, w wide, in the
        // plane spanned by the length and `side`.
        static void Quad(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> t, Vector3 a, Vector3 b, Vector3 side, float w, Color c)
        {
            int i0 = v.Count;
            Vector3 h = side * (w * 0.5f);
            v.Add(a - h); v.Add(b - h); v.Add(a + h); v.Add(b + h);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f));
            for (int k = 0; k < 4; k++) col.Add(c);
            t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0 + 3);
        }

        static Mesh MakeMesh(string name, List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2.5f);
            return m;
        }

        // Body, length 1 along +z: a long abdomen behind a short thorax, as two crossed quads so it reads from
        // above and from the side.
        static Mesh BodyMesh(Color c)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>();
            var a = new Vector3(0f, 0f, -0.68f); var b = new Vector3(0f, 0f, 0.32f);
            Quad(v, uv, col, t, a, b, Vector3.right, 0.11f, c);
            Quad(v, uv, col, t, a, b, Vector3.up, 0.09f, c);
            // thorax: a short wider quad where the wings join
            Quad(v, uv, col, t, new Vector3(0f, 0f, 0.02f), new Vector3(0f, 0f, 0.3f), Vector3.right, 0.16f, c);
            return MakeMesh("DragonflyBody", v, uv, col, t);
        }

        // One wing, length 1 along +x from the body, flat in XZ.
        static Mesh WingMesh(Color c)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>();
            Quad(v, uv, col, t, new Vector3(0.04f, 0f, 0f), new Vector3(1f, 0f, 0f), Vector3.forward, 0.24f, c);
            return MakeMesh("DragonflyWing", v, uv, col, t);
        }

        void EnsureMeshes(LookProfile D)
        {
            var cols = D.DragonflyColors != null && D.DragonflyColors.Length > 0 ? D.DragonflyColors : new[] { new Color(0.2f, 0.5f, 0.6f) };
            bool same = _bodies != null && _bodyColours != null && _bodyColours.Length == cols.Length && _wing != null
                        && _wingColour == D.DragonflyWingColor && Mathf.Approximately(_wingAlpha, D.DragonflyWingAlpha);
            if (same) for (int i = 0; i < cols.Length; i++) if (_bodyColours[i] != cols[i]) { same = false; break; }
            if (same) return;
            FreeMeshes();
            _bodyColours = (Color[])cols.Clone();
            _bodies = new Mesh[cols.Length];
            for (int i = 0; i < cols.Length; i++) _bodies[i] = BodyMesh(new Color(cols[i].r, cols[i].g, cols[i].b, 1f));
            _wingColour = D.DragonflyWingColor; _wingAlpha = D.DragonflyWingAlpha;
            _wing = WingMesh(new Color(_wingColour.r, _wingColour.g, _wingColour.b, Mathf.Clamp01(_wingAlpha)));
        }

        static float PondSurface(PondSpec s, LookProfile D) =>
            (WaterPonds.GroundHeight(s.Center.x, s.Center.y, out float gy) ? gy : 0f) + D.WaterLift + 0.012f;

        // The pond whose shore is nearest the point, if within DragonflyRange.
        public static int NearestPond(Vector3 p, LookProfile D)
        {
            if (!D.WaterEnabled || D.Ponds == null) return -1;
            int best = -1; float bestD = D.DragonflyRange;
            for (int i = 0; i < D.Ponds.Count; i++)
            {
                var s = D.Ponds[i];
                if (s == null) continue;
                float d = new Vector2(p.x - s.Center.x, p.z - s.Center.y).magnitude - s.Radius;
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // A spot over the pond or just past its shore, at hover height above the water or the bank.
        public static Vector3 PickSpot(PondSpec s, float surface, LookProfile D)
        {
            float a = Random.value * Mathf.PI * 2f;
            float r = Mathf.Sqrt(Random.value) * (WaterPonds.ShoreRadius(s, a) + Mathf.Max(0f, D.DragonflyShoreReach));
            float x = s.Center.x + Mathf.Cos(a) * r, z = s.Center.y + Mathf.Sin(a) * r;
            float baseY = surface;
            if (WaterPonds.GroundHeight(x, z, out float gy)) baseY = Mathf.Max(surface, gy);
            return new Vector3(x, baseY + Random.Range(D.DragonflyHeight.x, D.DragonflyHeight.y), z);
        }

        Vector3 NextSpot(PondSpec s, Fly f, LookProfile D, Vector3? fleeFrom)
        {
            Vector3 best = f.Pos; float bestScore = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                var p = PickSpot(s, Surface, D);
                float hop = new Vector2(p.x - f.Pos.x, p.z - f.Pos.z).magnitude;
                float score = fleeFrom.HasValue ? new Vector2(p.x - fleeFrom.Value.x, p.z - fleeFrom.Value.z).magnitude
                                                : (hop >= D.DragonflyDartMinDistance ? 1f : hop);
                if (score > bestScore) { bestScore = score; best = p; }
                if (!fleeFrom.HasValue && hop >= D.DragonflyDartMinDistance) break;
            }
            return best;
        }

        void StartDart(Fly f, Vector3 to, LookProfile D)
        {
            f.From = f.Pos; f.To = to; f.T = 0f;
            f.Dur = Mathf.Max(Mathf.Max(0.02f, D.DragonflyDartMin), Vector3.Distance(f.From, to) / Mathf.Max(0.1f, D.DragonflyDartSpeed));
            Vector3 h = to - f.From; h.y = 0f;
            if (h.sqrMagnitude > 1e-4f) f.Heading = h.normalized;
            f.Darting = true; f.Dipping = false;
            Darts++;
        }

        // Tests: make a hovering dragonfly dip to the water now.
        public void DipForTest(Fly f) { if (f.Hovering) StartDip(f); }

        void StartDip(Fly f) { f.From = f.Pos; f.To = f.Pos; f.T = 0f; f.Dipping = true; f.Ringed = false; }

        void Update()
        {
            var D = Data;
            _playerScan -= Time.unscaledDeltaTime;
            if (_player == null && _playerScan <= 0f)
            {
                _playerScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }
            if (_player == null || !D.DragonfliesEnabled || _mat == null) { _flies.Clear(); ActiveCount = 0; return; }
            EnsureMeshes(D);

            Vector3 focus = FocusForTest ?? _player.position;
            int pond = NearestPond(focus, D);
            PondSpec spec = pond >= 0 ? D.Ponds[pond] : null;
            if (spec != null) Surface = PondSurface(spec, D);
            PondIndex = pond;

            var motes = AmbientMotes.Instance;
            float day = 1f - (motes != null ? motes.Night : 0f);
            int want = spec == null ? 0 : Mathf.RoundToInt(D.DragonflyCount * Mathf.SmoothStep(0f, 1f, (day - 0.4f) / 0.4f));
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            while (_flies.Count < D.DragonflyCount && spec != null)
            {
                var at = PickSpot(spec, Surface, D);
                _flies.Add(new Fly { Pos = at, To = at, Pond = pond, Colour = _flies.Count, Seed = Random.value * 50f,
                                     Hover = Random.Range(D.DragonflyHover.x, D.DragonflyHover.y), WingPhase = Random.value * 6f });
            }
            while (_flies.Count > D.DragonflyCount) _flies.RemoveAt(_flies.Count - 1);

            ActiveCount = 0;
            Vector3 hp = _player.position;
            float now = Time.time;
            for (int i = 0; i < _flies.Count; i++)
            {
                var f = _flies[i];
                bool shown = i < want && f.Pond == pond;
                f.Scale = Mathf.MoveTowards(f.Scale, shown ? 1f : 0f, dt * 1.5f);
                if (f.Scale <= 0.01f)
                {
                    // folded away: move it to the current pond, unseen
                    if (spec != null && f.Pond != pond) { f.Pos = f.To = PickSpot(spec, Surface, D); f.Pond = pond; f.Darting = f.Dipping = false; f.T = 0f; f.Hover = Random.Range(D.DragonflyHover.x, D.DragonflyHover.y); }
                    continue;
                }
                ActiveCount++;
                f.WingPhase += dt * D.DragonflyWingHz * Mathf.PI * 2f;
                Vector3 prev = f.Pos;

                // startled: dash to the far side
                Vector3 toHero = f.Pos - hp; toHero.y = 0f;
                if (spec != null && !f.Darting && toHero.magnitude < D.DragonflyFleeRadius)
                {
                    StartDart(f, NextSpot(spec, f, D, hp), D);
                    Flees++;
                }

                if (f.Darting)
                {
                    f.T += dt;
                    float u = Mathf.Clamp01(f.T / f.Dur);
                    float e = u * u * (3f - 2f * u);
                    f.Pos = Vector3.Lerp(f.From, f.To, e);
                    f.Pitch = D.DragonflyPitchDeg * Mathf.Sin(u * Mathf.PI * 2f);   // + nose down (speeding off), - nose up (braking)
                    if (u >= 1f)
                    {
                        f.Darting = false;
                        if (Random.value < D.DragonflyDipChance && WaterPonds.Covers(f.Pos.x, f.Pos.z, -0.2f)) { StartDip(f); Dips++; }
                        else { f.Hover = Random.Range(D.DragonflyHover.x, D.DragonflyHover.y); f.T = 0f; }
                    }
                }
                else if (f.Dipping)
                {
                    // down to touch the water and straight back up
                    f.T += dt;
                    float u = Mathf.Clamp01(f.T / Mathf.Max(0.05f, D.DragonflyDipTime));
                    float tri = 1f - Mathf.Abs(2f * u - 1f);
                    float low = Surface + 0.03f;
                    f.Pos = new Vector3(f.From.x, Mathf.Lerp(f.From.y, low, Mathf.SmoothStep(0f, 1f, tri)), f.From.z);
                    f.Pitch = Mathf.MoveTowards(f.Pitch, 0f, dt * 120f);
                    if (u >= 0.5f && !f.Ringed)
                    {
                        f.Ringed = true;
                        if (Wading.Instance != null) Wading.Instance.AddRing(new Vector3(f.Pos.x, Surface, f.Pos.z), D.DragonflyRingScale);
                    }
                    if (u >= 1f) { f.Dipping = false; f.Hover = Random.Range(D.DragonflyHover.x, D.DragonflyHover.y); f.T = 0f; }
                }
                else
                {
                    // hover: a small wobble about its spot, growing in over the first moment so it doesn't jump
                    f.T += dt;
                    float t = now + f.Seed;
                    var wob = new Vector3(Mathf.Sin(t * 2.3f), Mathf.Sin(t * 3.1f) * 0.6f, Mathf.Cos(t * 1.7f)) * (D.DragonflyJitter * Mathf.SmoothStep(0f, 1f, f.T / 0.4f));
                    f.Pos = f.To + wob;
                    f.Pitch = Mathf.MoveTowards(f.Pitch, 0f, dt * 120f);
                    f.Hover -= dt;
                    if (f.Hover <= 0f && spec != null) StartDart(f, NextSpot(spec, f, D, null), D);
                }
                f.Facing = Vector3.RotateTowards(f.Facing, f.Heading, D.DragonflyTurnDeg * Mathf.Deg2Rad * dt, 0f);
                f.Speed = dt > 0f ? Vector3.Distance(f.Pos, prev) / dt : 0f;
            }
            Draw(D);
        }

        void Draw(LookProfile D)
        {
            var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            foreach (var f in _flies)
            {
                if (f.Scale <= 0.01f) continue;
                Vector3 fwd = f.Facing; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                var body = Quaternion.LookRotation(fwd.normalized, Vector3.up) * Quaternion.Euler(f.Pitch, 0f, 0f);
                float len = D.DragonflyLength * f.Scale, half = D.DragonflySpan * 0.5f * f.Scale;
                Graphics.RenderMesh(rp, _bodies[f.Colour % _bodies.Length], 0, Matrix4x4.TRS(f.Pos, body, Vector3.one * len));
                float beat = D.DragonflyWingDeg;
                // fore and hind pairs beat out of step
                for (int pair = 0; pair < 2; pair++)
                {
                    float ang = Mathf.Sin(f.WingPhase + pair * Mathf.PI * 0.5f) * beat + 4f;
                    float sweep = pair == 0 ? -10f : 12f;                   // fore wings swept forward, hind back
                    Vector3 root = f.Pos + body * new Vector3(0f, 0.02f, pair == 0 ? 0.24f : 0.1f) * len;
                    var r = Matrix4x4.TRS(root, body * Quaternion.Euler(0f, sweep, ang), Vector3.one * half);
                    var l = Matrix4x4.TRS(root, body * Quaternion.Euler(0f, -sweep, -ang), new Vector3(-half, half, half));
                    Graphics.RenderMesh(rp, _wing, 0, r);
                    Graphics.RenderMesh(rp, _wing, 0, l);
                }
            }
        }
    }
}
