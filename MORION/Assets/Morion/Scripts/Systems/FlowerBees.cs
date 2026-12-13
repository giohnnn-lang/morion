using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // Bees on the wildflowers. By day a few bees visit the flowers (GrassField flowers) near the heroine: one flies
    // in from the side, hovers over a flower head with a small buzzing wander, then bumbles off to another flower
    // close by along a bowed, weaving path, its body tipped nose-down while it flies. When she comes close (or runs
    // past) it darts away and up, then settles on another flower out of her way. At dusk or in rain they rise and fly
    // off. Procedural meshes (yellow body, dark stripes and head, pale wings beating fast) drawn instanced; no
    // objects or assets. Tunables: LookProfile.Bees (Bee*). Boots itself.
    public partial class FlowerBees : MonoBehaviour
    {
        public static FlowerBees Instance { get; private set; }

        public enum State { Arrive, Visit, Fly, Flee, Leave }

        public class Bee
        {
            public Vector3 Pos, From, To, Away;
            public State State;
            public float T, Dur, Dwell, Seed, Yaw, Pitch, Wing, WingPhase, Cycles, VisitYaw;
            public bool Test, Gone;
            public int Visits, Hops, Flees;
        }

        readonly List<Bee> _bees = new();
        readonly List<Vector3> _bases = new();
        readonly List<float> _heads = new();
        readonly List<Vector3> _flowers = new();   // flower heads near her (world)
        readonly List<Matrix4x4> _bodyM = new(), _darkM = new(), _wingM = new();
        readonly System.Random _rng = new System.Random(5113);
        Mesh _body, _dark, _wing;
        Material _bodyMat, _darkMat, _wingMat;
        Transform _player;
        float _findPlayer, _scanFlowers, _nextSpawn, _nextLeave;
        Vector3 _lastHer, _herVel; bool _hadHer;

        public IReadOnlyList<Bee> Bees => _bees;
        public int Drawn { get; private set; }
        public int FlowersSeen => _flowers.Count;

        // Self-tests: a stand-in for her and the flowers, used by test bees only (natural bees use the real ones).
        internal Vector3? HerForTest;
        internal List<Vector3> FlowersForTest;
        internal float DwellMulForTest = 1f;

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        // Where the wings' shoulders sit, in the bee's own frame at size 1 (m).
        static readonly Vector3 Shoulder = new Vector3(0.003f, 0.007f, 0.004f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("FlowerBees").AddComponent<FlowerBees>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in new[] { _body, _dark, _wing }) if (m != null) Destroy(m);
            foreach (var m in new[] { _bodyMat, _darkMat, _wingMat }) if (m != null) Destroy(m);
        }

        float R(float a, float b) => Mathf.Lerp(Mathf.Min(a, b), Mathf.Max(a, b), (float)_rng.NextDouble());
        float R(Vector2 r) => R(r.x, r.y);

        // ---- pure rules ---------------------------------------------------------------------------------------
        // A flight from `from` to `to`, u = 0..1: eases in and out along the way, bows up by `lift` mid-way and weaves
        // side to side by up to `zig`, `cycles` times; exactly at both ends.
        public static Vector3 FlightPath(Vector3 from, Vector3 to, float u, float lift, float zig, float cycles)
        {
            u = Mathf.Clamp01(u);
            float e = u * u * (3f - 2f * u), bow = 4f * u * (1f - u);
            Vector3 p = Vector3.Lerp(from, to, e);
            p.y += lift * bow;
            Vector3 d = to - from; d.y = 0f;
            Vector3 side = d.sqrMagnitude > 1e-6f ? new Vector3(-d.z, 0f, d.x).normalized : Vector3.right;
            return p + side * (zig * Mathf.Sin(u * cycles * 2f * Mathf.PI) * bow);
        }

        // The small wander while it hovers: each axis stays within amp (up and down a little less).
        public static Vector3 Buzz(float t, float seed, float amp, float hz)
        {
            float w = 2f * Mathf.PI * Mathf.Max(0f, hz) * t;
            float x = 0.6f * Mathf.Sin(w + seed) + 0.4f * Mathf.Sin(w * 1.73f + seed * 2.1f);
            float y = 0.6f * Mathf.Sin(w * 1.31f + seed * 3.7f) + 0.4f * Mathf.Sin(w * 2.17f + seed);
            float z = 0.6f * Mathf.Sin(w * 0.87f + seed * 5.3f) + 0.4f * Mathf.Sin(w * 1.59f + seed * 1.3f);
            return new Vector3(x, y * 0.6f, z) * amp;
        }

        // She is too close: within the flee radius, or a little farther when she runs.
        public static bool Scared(float dist, float speed, LookProfile D)
            => dist < D.BeeFleeRadius || (speed > D.BeeRunSpeed && dist < D.BeeFleeRadius * Mathf.Max(1f, D.BeeRunMul));

        // How far it has darted u = 0..1 into a flee: away from her across the ground and up, fast at first.
        public static Vector3 FleeOffset(Vector3 away, float speed, float seconds, float rise, float u)
        {
            u = Mathf.Clamp01(u);
            float e = 1f - (1f - u) * (1f - u);
            Vector3 a = away; a.y = 0f;
            a = a.sqrMagnitude > 1e-6f ? a.normalized : Vector3.right;
            return a * (Mathf.Max(0f, speed) * Mathf.Max(0f, seconds) * 0.6f * e) + Vector3.up * (Mathf.Max(0f, rise) * e);
        }

        // A flower to go to next: within reach of `at`, not the one it is on, not within avoidR of `avoid` (flat),
        // and not taken; picked at random among those. -1 when there is none.
        public static int PickFlower(IReadOnlyList<Vector3> flowers, Vector3 at, float reach, Vector3 current, Vector3? avoid, float avoidR,
            System.Func<Vector3, bool> taken, System.Random rng)
        {
            if (flowers == null || flowers.Count == 0) return -1;
            int found = 0, pick = -1;
            float r2 = reach * reach, a2 = avoidR * avoidR;
            for (int i = 0; i < flowers.Count; i++)
            {
                Vector3 f = flowers[i];
                if ((f - at).sqrMagnitude > r2 || (f - current).sqrMagnitude < 0.0025f) continue;
                if (avoid.HasValue) { float dx = f.x - avoid.Value.x, dz = f.z - avoid.Value.z; if (dx * dx + dz * dz < a2) continue; }
                if (taken != null && taken(f)) continue;
                found++;
                if (rng == null ? pick < 0 : rng.Next(found) == 0) pick = i;   // reservoir pick: each equally likely
            }
            return pick;
        }

        // ---- test hooks -----------------------------------------------------------------------------------------
        internal Bee SpawnForTest(Vector3 flower)
        {
            var D = Data;
            var b = NewBee(D, flower, true);
            _bees.Add(b);
            return b;
        }

        internal void SendHomeForTest(Bee b) { if (b != null && !b.Gone) StartLeave(Data, b); }

        internal void DropTestBeesForTest() { _bees.RemoveAll(b => b.Test); }

        // ---- update ---------------------------------------------------------------------------------------------
        void Update()
        {
            var D = Data;
            Drawn = 0;
            if (D == null || !D.BeesEnabled) { if (_bees.Count > 0) _bees.Clear(); return; }
            float dt = Time.deltaTime, now = Time.time;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            Vector3? her = _player != null ? _player.position : (Vector3?)null;
            if (her.HasValue && dt > 1e-4f)
            {
                if (_hadHer)
                {
                    Vector3 v = (her.Value - _lastHer) / dt;
                    _herVel = v.magnitude > 20f ? Vector3.zero : Vector3.Lerp(_herVel, v, 1f - Mathf.Exp(-10f * dt));
                }
                _lastHer = her.Value; _hadHer = true;
            }
            else if (!her.HasValue) { _hadHer = false; _herVel = Vector3.zero; }
            float herSpeed = new Vector2(_herVel.x, _herVel.z).magnitude;

            _scanFlowers -= dt;
            if (_scanFlowers <= 0f)
            {
                _scanFlowers = 0.5f;
                _flowers.Clear();
                var g = GrassField.Instance;
                if (g != null && her.HasValue && g.FlowersNear(her.Value, Mathf.Max(1f, D.BeeRange), _bases, _heads) > 0)
                    for (int i = 0; i < _bases.Count; i++) _flowers.Add(_bases[i] + Vector3.up * _heads[i]);
            }

            // how many natural bees the day wants: none at night or in rain
            var motes = AmbientMotes.Instance;
            float day = 1f - (motes != null ? motes.Night : 0f);
            var weather = WeatherSystem.Instance;
            bool rain = weather != null && weather.State == WeatherSystem.WeatherState.Rain;
            int want = rain ? 0 : Mathf.RoundToInt(Mathf.Max(0, D.BeeMax) * Mathf.SmoothStep(0f, 1f, (day - 0.3f) / 0.5f));
            int natural = 0;
            foreach (var b in _bees) if (!b.Test && b.State != State.Leave) natural++;
            if (natural < want && her.HasValue && _flowers.Count > 0 && now >= _nextSpawn)
            {
                _nextSpawn = now + R(0.4f, 1.2f);
                int i = PickFlower(_flowers, her.Value, D.BeeRange, Vector3.one * 1e6f, her.Value, Mathf.Max(2f, D.BeeFleeRadius * 2f), Taken, _rng);
                if (i >= 0) _bees.Add(NewBee(D, _flowers[i], false));
            }
            else if (natural > want && now >= _nextLeave)
            {
                _nextLeave = now + R(0.3f, 0.9f);
                foreach (var b in _bees) if (!b.Test && b.State != State.Leave) { StartLeave(D, b); break; }
            }

            float hover = Mathf.Max(0f, D.BeeHover);
            for (int i = _bees.Count - 1; i >= 0; i--)
            {
                var b = _bees[i];
                Vector3? h = b.Test ? HerForTest : her;
                float hs = b.Test ? 0f : herSpeed;
                var list = b.Test ? (IReadOnlyList<Vector3>)FlowersForTest : _flowers;
                Vector3 before = b.Pos;

                // out of her way: too far from her (natural bees), or she comes close
                if (!b.Test && her.HasValue && b.State != State.Leave)
                {
                    float far = Flat(b.Pos - her.Value);
                    if (far > D.BeeRange * 2f) { _bees.RemoveAt(i); continue; }
                    if (far > D.BeeRange * 1.3f) StartLeave(D, b);
                }
                if (h.HasValue && (b.State == State.Visit || b.State == State.Fly || b.State == State.Arrive)
                    && Scared(Flat(b.Pos - h.Value), hs, D))
                {
                    b.State = State.Flee; b.From = b.Pos; b.T = 0f; b.Flees++;
                    b.Away = b.Pos - h.Value; b.Away.y = 0f;
                    if (b.Away.sqrMagnitude < 1e-4f) b.Away = new Vector3(Mathf.Cos(b.Seed), 0f, Mathf.Sin(b.Seed));
                    BeeStartled(b);                              // FlowerBees.Startle: tells anyone who cares (her duck)
                }

                b.T += dt;
                switch (b.State)
                {
                    case State.Arrive:
                    case State.Fly:
                    case State.Leave:
                    {
                        float u = b.Dur > 1e-4f ? b.T / b.Dur : 1f;
                        float lift = b.State == State.Fly ? D.BeeLift : D.BeeLift * 0.4f;
                        b.Pos = FlightPath(b.From, b.To, u, lift, D.BeeZig, b.Cycles);
                        if (u >= 1f)
                        {
                            if (b.State == State.Leave) { b.Gone = true; break; }
                            b.State = State.Visit; b.T = 0f; b.Visits++;
                            b.Dwell = R(D.BeeDwell) * Mathf.Max(0.01f, b.Test ? DwellMulForTest : 1f);
                            b.VisitYaw = b.Yaw + R(-50f, 50f);
                        }
                        break;
                    }
                    case State.Visit:
                    {
                        b.Pos = b.To + Buzz(b.T, b.Seed, D.BeeBuzz, D.BeeBuzzHz);
                        if (b.T >= b.Dwell)
                        {
                            Vector3 flower = b.To - Vector3.up * hover;
                            int k = PickFlower(list, flower, D.BeeHopReach, flower, h, D.BeeFleeRadius * 1.5f, Taken, _rng);
                            if (k >= 0) { StartFlight(D, b, list[k] + Vector3.up * hover); b.Hops++; }
                            else if (!b.Test && list != null && list.Count == 0) StartLeave(D, b);
                            else b.T = 0f;   // nowhere to go yet: stay a little longer
                        }
                        break;
                    }
                    case State.Flee:
                    {
                        float secs = Mathf.Max(0.1f, D.BeeFleeSeconds), u = b.T / secs;
                        b.Pos = b.From + FleeOffset(b.Away, D.BeeFleeSpeed, secs, D.BeeFleeRise, u);
                        if (u >= 1f)
                        {
                            int k = PickFlower(list, b.Pos, D.BeeHopReach * 1.5f, b.Pos, h, D.BeeFleeRadius * 1.6f, Taken, _rng);
                            if (k >= 0) StartFlight(D, b, list[k] + Vector3.up * hover);
                            else StartLeave(D, b);
                        }
                        break;
                    }
                }
                if (b.Gone) { _bees.RemoveAt(i); continue; }

                // facing, tip and wings
                Vector3 v = dt > 1e-5f ? (b.Pos - before) / dt : Vector3.zero; v.y = 0f;
                float want01 = b.State == State.Visit ? 0f : 1f;
                float targetYaw = b.State == State.Visit || v.sqrMagnitude < 0.01f ? b.VisitYaw : Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                b.Yaw = Mathf.LerpAngle(b.Yaw, targetYaw, 1f - Mathf.Exp(-(b.State == State.Visit ? 3f : 10f) * dt));
                b.Pitch = Mathf.Lerp(b.Pitch, Mathf.Max(0f, D.BeeFlyPitch) * want01 + 4f * (1f - want01), 1f - Mathf.Exp(-8f * dt));
                b.WingPhase = (b.WingPhase + dt * Mathf.Max(0f, D.BeeWingHz) * 2f * Mathf.PI) % (2f * Mathf.PI);
                b.Wing = Mathf.Sin(b.WingPhase) * D.BeeWingDeg;
            }

            Draw(D);
        }

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        bool Taken(Vector3 flowerHead)
        {
            foreach (var o in _bees)
            {
                if (o.Gone || o.State == State.Leave || o.State == State.Flee) continue;
                float dx = o.To.x - flowerHead.x, dz = o.To.z - flowerHead.z;
                if (dx * dx + dz * dz < 0.01f) return true;
            }
            return false;
        }

        Bee NewBee(LookProfile D, Vector3 flower, bool test)
        {
            float a = R(0f, Mathf.PI * 2f);
            var b = new Bee { Test = test, Seed = R(0f, 100f), WingPhase = R(0f, 6.28f) };
            Vector3 hoverAt = flower + Vector3.up * Mathf.Max(0f, D.BeeHover);
            b.From = b.Pos = hoverAt + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Max(0.1f, D.BeeArriveFar) + Vector3.up * Mathf.Max(0f, D.BeeArriveHigh);
            b.To = hoverAt;
            b.State = State.Arrive; b.T = 0f;
            b.Dur = Mathf.Max(0.3f, (b.To - b.From).magnitude / Mathf.Max(0.1f, D.BeeSpeed));
            b.Cycles = Mathf.Max(0f, D.BeeZigHz) * b.Dur;
            Vector3 d = b.To - b.From;
            b.Yaw = b.VisitYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return b;
        }

        void StartFlight(LookProfile D, Bee b, Vector3 to)
        {
            b.State = State.Fly; b.From = b.Pos; b.To = to; b.T = 0f;
            b.Dur = Mathf.Max(0.25f, (to - b.From).magnitude / Mathf.Max(0.1f, D.BeeSpeed));
            b.Cycles = Mathf.Max(0f, D.BeeZigHz) * b.Dur;
        }

        void StartLeave(LookProfile D, Bee b)
        {
            float a = R(0f, Mathf.PI * 2f);
            b.State = State.Leave; b.From = b.Pos; b.T = 0f;
            b.To = b.Pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Max(0.1f, D.BeeArriveFar) + Vector3.up * Mathf.Max(0.2f, D.BeeArriveHigh);
            b.Dur = Mathf.Max(0.3f, (b.To - b.From).magnitude / Mathf.Max(0.1f, D.BeeSpeed));
            b.Cycles = Mathf.Max(0f, D.BeeZigHz) * b.Dur;
        }

        // ---- drawing ----------------------------------------------------------------------------------------------
        void Draw(LookProfile D)
        {
            if (_bees.Count == 0) return;
            if (_body == null) BuildMeshes();
            if (_bodyMat == null) _bodyMat = Mat("BeeBody", 0.35f);
            if (_darkMat == null) _darkMat = Mat("BeeStripe", 0.3f);
            if (_wingMat == null) _wingMat = Mat("BeeWing", 0.85f);
            Tint(_bodyMat, D.BeeBody); Tint(_darkMat, D.BeeStripe); Tint(_wingMat, D.BeeWing);
            _bodyM.Clear(); _darkM.Clear(); _wingM.Clear();
            float s = Mathf.Max(0.05f, D.BeeSize);
            foreach (var b in _bees)
            {
                if (b.Gone) continue;
                var M = Matrix4x4.TRS(b.Pos, Quaternion.Euler(b.Pitch, b.Yaw, 0f), Vector3.one * s);
                _bodyM.Add(M); _darkM.Add(M);
                _wingM.Add(M * Matrix4x4.TRS(Shoulder, Quaternion.Euler(0f, 18f, b.Wing), Vector3.one));
                _wingM.Add(M * Matrix4x4.TRS(new Vector3(-Shoulder.x, Shoulder.y, Shoulder.z), Quaternion.Euler(0f, -18f, -b.Wing), new Vector3(-1f, 1f, 1f)));
                Drawn++;
            }
            var cam = UnityEngine.Camera.main;
            Render(_bodyMat, _body, _bodyM, cam);
            Render(_darkMat, _dark, _darkM, cam);
            Render(_wingMat, _wing, _wingM, cam);
        }

        void Render(Material mat, Mesh mesh, List<Matrix4x4> list, UnityEngine.Camera cam)
        {
            if (mat == null || mesh == null || list.Count == 0) return;
            var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
            if (SystemInfo.supportsInstancing) Graphics.RenderMeshInstanced(rp, mesh, 0, list);
            else foreach (var m in list) Graphics.RenderMesh(rp, mesh, 0, m);   // no instancing (headless runs, old GPUs)
        }

        static Material Mat(string name, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        static void Tint(Material m, Color c) { if (m != null) { m.SetColor("_BaseColor", c); m.color = c; } }

        void BuildMeshes()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Ellipsoid(v, t, Vector3.zero, new Vector3(0.0085f, 0.0085f, 0.015f), 6, 10);
            _body = Make("BeeBody", v, t);

            // two dark bands round the body (a hair wider than it where they sit) and a dark head in front
            v = new List<Vector3>(); t = new List<int>();
            Ellipsoid(v, t, new Vector3(0f, 0f, -0.002f), new Vector3(0.0089f, 0.0089f, 0.0022f), 4, 10);
            Ellipsoid(v, t, new Vector3(0f, 0f, -0.0085f), new Vector3(0.0074f, 0.0074f, 0.0021f), 4, 10);
            Ellipsoid(v, t, new Vector3(0f, 0.001f, 0.0165f), Vector3.one * 0.0065f, 5, 8);
            _dark = Make("BeeStripe", v, t);

            v = new List<Vector3> { new Vector3(0f, 0f, 0.003f), new Vector3(0.017f, 0f, 0.001f), new Vector3(0.015f, 0f, -0.009f), new Vector3(0f, 0f, -0.006f) };
            t = new List<int> { 0, 1, 2, 0, 2, 3 };
            _wing = Make("BeeWing", v, t);
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static void Ellipsoid(List<Vector3> v, List<int> t, Vector3 c, Vector3 r, int rings, int segs)
        {
            int start = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float th = Mathf.PI * i / rings;
                for (int j = 0; j <= segs; j++)
                {
                    float ph = Mathf.PI * 2f * j / segs;
                    v.Add(c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Sin(th) * Mathf.Sin(ph) * r.y, Mathf.Cos(th) * r.z));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = start + i * (segs + 1) + j, b = a + segs + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
        }
    }
}
