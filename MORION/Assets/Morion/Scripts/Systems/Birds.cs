using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // Now and then by day a small flock crosses the sky over the heroine in a loose V, beating its wings and
    // gliding in turns, each bird weaving a little on its own, their shadows sweeping across the ground. Each
    // bird is three small procedural meshes (body, two wings) drawn with RenderMesh, so there are no objects
    // or assets. No flock at night or in the areas listed in BirdsSkipRegions. Tunables: LookProfile.Birds*.
    public class Birds : MonoBehaviour
    {
        public static Birds Instance { get; private set; }

        public class Bird
        {
            public Vector3 Offset;          // place in the V: x side, z back (m)
            public Vector3 Pos;
            public float Phase, Flap, WeaveT, Scale, SchedT, Mix;   // Mix: 1 beating .. 0 gliding
            public bool Flapping;
            public float WingAngle;         // degrees, + is up
        }

        readonly List<Bird> _birds = new();
        Vector3 _origin, _dir;
        float _alt, _travel, _length, _next;
        Mesh _body, _wingL, _wingR;
        Material _mat;
        Transform _player;
        System.Random _rng = new System.Random(5);
        Matrix4x4[] _mB = new Matrix4x4[8], _mR = new Matrix4x4[8], _mL = new Matrix4x4[8];

        // read-outs for the self-test
        public int Flights { get; private set; }
        public bool Flying => _birds.Count > 0;
        public IReadOnlyList<Bird> Flock => _birds;
        public Vector3 Direction => _dir;
        public float Travel => _travel;
        public float Length => _length;
        public int Drawn { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Birds").AddComponent<Birds>();
            else Instance.OnSceneStart();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildMeshes();
            OnSceneStart();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_body != null) Destroy(_body);
            if (_wingL != null) Destroy(_wingL);
            if (_wingR != null) Destroy(_wingR);
            if (_mat != null) Destroy(_mat);
        }

        void OnSceneStart()
        {
            _birds.Clear(); _player = null;
            _next = Mathf.Max(1f, Look.BirdsEvery.x);
        }

        float Range(Vector2 r) => Mathf.Lerp(Mathf.Min(r.x, r.y), Mathf.Max(r.x, r.y), (float)_rng.NextDouble());

        void BuildMeshes()
        {
            // body: a small stretched diamond, beak forward (+z), tail back
            _body = new Mesh { name = "BirdBody" };
            var v = new[]
            {
                new Vector3(0f, 0f, 0.26f), new Vector3(0f, 0f, -0.22f),          // beak, tail
                new Vector3(-0.07f, 0f, 0.02f), new Vector3(0.07f, 0f, 0.02f),     // sides
                new Vector3(0f, 0.06f, 0.03f), new Vector3(0f, -0.05f, 0.03f),     // back, belly
                new Vector3(-0.09f, 0f, -0.3f), new Vector3(0.09f, 0f, -0.3f),     // tail fan
            };
            int[] t =
            {
                0,4,2, 0,3,4, 0,2,5, 0,5,3,
                1,2,4, 1,4,3, 1,5,2, 1,3,5,
                1,6,7, 1,7,6,
            };
            _body.vertices = v; _body.triangles = t; _body.RecalculateNormals(); _body.RecalculateBounds();
            _wingR = Wing(1f); _wingL = Wing(-1f);
        }

        // one wing reaching out along +x (or -x), swept back, tapering to the tip
        static Mesh Wing(float side)
        {
            var m = new Mesh { name = side > 0f ? "BirdWingR" : "BirdWingL" };
            var v = new[]
            {
                new Vector3(0f, 0f, 0.12f), new Vector3(0f, 0f, -0.12f),
                new Vector3(0.3f * side, 0.01f, 0.06f), new Vector3(0.3f * side, 0.01f, -0.12f),
                new Vector3(0.58f * side, 0f, -0.1f),
            };
            int[] t = side > 0f ? new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3 } : new[] { 0, 1, 2, 1, 3, 2, 2, 3, 4 };
            m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        Material Mat()
        {
            if (_mat != null) return _mat;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            _mat = new Material(sh) { name = "BirdMat" };
            _mat.SetFloat("_Cull", 0f); // wings are single sheets
            _mat.SetFloat("_Smoothness", 0.1f);
            // whole flock in one call per mesh where the device can instance; headless / unsupported devices
            // throw "Instancing is not supported" every frame, so they draw bird by bird instead
            _mat.enableInstancing = SystemInfo.supportsInstancing;
            return _mat;
        }

        static float Daylight()
        {
            var d = DayNightCycle.Instance;
            if (d == null) return 1f;
            return Mathf.Clamp01(Mathf.Sin(d.Time01 * Mathf.PI * 2f) * 1.7f + 0.12f);
        }

        bool Allowed(LookProfile L)
        {
            if (!L.BirdsEnabled || Daylight() < L.BirdsMinDaylight) return false;
            var rt = Morion.RegionTitle.Instance;
            if (rt != null && L.BirdsSkipRegions != null)
                foreach (var s in L.BirdsSkipRegions) if (!string.IsNullOrEmpty(s) && s == rt.Current) return false;
            return true;
        }

        public bool StartFlight()
        {
            var L = Look;
            if (_player == null) { var pc = FindAnyObjectByType<Morion.Player.PlayerController>(); if (pc != null) _player = pc.transform; }
            Vector3 centre = _player != null ? _player.position : Vector3.zero;
            float yaw = (float)_rng.NextDouble() * 360f;
            _dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, _dir);
            float d = Mathf.Max(5f, L.BirdsDistance);
            _origin = centre - _dir * d + side * ((float)_rng.NextDouble() * 2f - 1f) * L.BirdsSideOffset;
            _alt = centre.y + Range(L.BirdsHeight);
            _origin.y = _alt;
            _length = d * 2f;
            _travel = 0f;
            _birds.Clear();
            int lo = Mathf.Max(1, Mathf.Min(L.BirdsCount.x, L.BirdsCount.y)), hi = Mathf.Max(lo, Mathf.Max(L.BirdsCount.x, L.BirdsCount.y));
            int n = lo + _rng.Next(hi - lo + 1);
            for (int i = 0; i < n; i++)
            {
                // leader at the tip, then alternate left/right ranks
                int rank = (i + 1) / 2;
                float s = i == 0 ? 0f : (i % 2 == 1 ? -1f : 1f);
                var b = new Bird
                {
                    Offset = new Vector3(s * rank * L.BirdsSpacing.y, ((float)_rng.NextDouble() - 0.5f) * 0.6f, -rank * L.BirdsSpacing.x)
                           + new Vector3(((float)_rng.NextDouble() - 0.5f), 0f, ((float)_rng.NextDouble() - 0.5f)) * L.BirdsJitter,
                    Phase = (float)_rng.NextDouble() * Mathf.PI * 2f,
                    Flap = L.BirdsFlapHz * (0.9f + 0.2f * (float)_rng.NextDouble()),
                    WeaveT = (float)_rng.NextDouble() * 10f,
                    Scale = L.BirdsSize * (0.88f + 0.24f * (float)_rng.NextDouble()),
                    Flapping = _rng.NextDouble() < 0.7,
                };
                b.Mix = b.Flapping ? 1f : 0f;
                b.SchedT = b.Flapping ? Range(L.BirdsFlapSeconds) : Range(L.BirdsGlideSeconds);
                _birds.Add(b);
            }
            Flights++;
            Place(L, 0f);
            return true;
        }

        void Update()
        {
            var L = Look;
            float dt = Time.deltaTime;
            if (dt <= 0f) { Draw(L); return; }
            if (_birds.Count == 0)
            {
                _next -= dt;
                if (_next <= 0f)
                {
                    _next = Range(L.BirdsEvery);
                    if (Allowed(L)) StartFlight();
                }
            }
            else Step(L, dt);
            Draw(L);
        }

        // advance the flock; also used by the self-test with its own dt
        public void Step(LookProfile L, float dt)
        {
            if (_birds.Count == 0) return;
            _travel += Mathf.Max(0.1f, L.BirdsSpeed) * dt;
            if (_travel >= _length) { _birds.Clear(); return; }
            Place(L, dt);
        }

        void Place(LookProfile L, float dt)
        {
            Vector3 side = Vector3.Cross(Vector3.up, _dir);
            Vector3 lead = _origin + _dir * _travel;
            foreach (var b in _birds)
            {
                b.WeaveT += dt;
                b.SchedT -= dt;
                if (b.SchedT <= 0f)
                {
                    b.Flapping = !b.Flapping;
                    b.SchedT = b.Flapping ? Range(L.BirdsFlapSeconds) : Range(L.BirdsGlideSeconds);
                }
                b.Phase += dt * b.Flap * Mathf.PI * 2f;
                // ease between beating and the held glide so the switch never snaps; the beat itself stays full
                b.Mix = dt > 0f ? Mathf.MoveTowards(b.Mix, b.Flapping ? 1f : 0f, dt * 5f) : (b.Flapping ? 1f : 0f);
                b.WingAngle = Mathf.Lerp(L.BirdsGlideAngle, Mathf.Sin(b.Phase) * L.BirdsFlapAngle, b.Mix);
                float sway = Mathf.Sin(b.WeaveT * 0.9f) * L.BirdsWeave;
                // a beat lifts the body a touch on the downstroke, a glide sinks slowly
                float bob = Mathf.Sin(b.WeaveT * 1.3f + 1f) * L.BirdsBob + (b.Flapping ? Mathf.Cos(b.Phase) * 0.04f : 0f);
                b.Pos = lead + side * (b.Offset.x + sway) + _dir * b.Offset.z + Vector3.up * (b.Offset.y + bob);
            }
        }

        void Draw(LookProfile L)
        {
            Drawn = 0;
            if (_birds.Count == 0) return;
            var mat = Mat();
            if (mat == null) return;
            mat.SetColor("_BaseColor", L.BirdsColor); mat.color = L.BirdsColor;
            var rp = new RenderParams(mat)
            {
                shadowCastingMode = L.BirdsCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = false,
                layer = gameObject.layer,
                camera = UnityEngine.Camera.main,   // main view only, not the minimap
            };
            Vector3 side = Vector3.Cross(Vector3.up, _dir);
            foreach (var b in _birds)
            {
                // bank into the weave (its rate of change), nose follows the sway a little
                float swayRate = Mathf.Cos(b.WeaveT * 0.9f) * 0.9f * L.BirdsWeave;
                var rot = Quaternion.LookRotation(_dir + side * swayRate * 0.15f, Vector3.up) * Quaternion.Euler(0f, 0f, -swayRate * 14f);
                var body = Matrix4x4.TRS(b.Pos, rot, Vector3.one * b.Scale);
                var shoulderR = Matrix4x4.TRS(new Vector3(0.04f, 0.02f, 0.03f), Quaternion.Euler(0f, 0f, b.WingAngle), Vector3.one);
                var shoulderL = Matrix4x4.TRS(new Vector3(-0.04f, 0.02f, 0.03f), Quaternion.Euler(0f, 0f, -b.WingAngle), Vector3.one);
                if (Drawn >= _mB.Length) { System.Array.Resize(ref _mB, Drawn * 2); System.Array.Resize(ref _mR, Drawn * 2); System.Array.Resize(ref _mL, Drawn * 2); }
                _mB[Drawn] = body; _mR[Drawn] = body * shoulderR; _mL[Drawn] = body * shoulderL;
                Drawn++;
            }
            if (mat.enableInstancing)
            {
                try
                {
                    Graphics.RenderMeshInstanced(rp, _body, 0, _mB, Drawn);
                    Graphics.RenderMeshInstanced(rp, _wingR, 0, _mR, Drawn);
                    Graphics.RenderMeshInstanced(rp, _wingL, 0, _mL, Drawn);
                    return;
                }
                catch (System.InvalidOperationException)
                {
                    // the device said it could instance but refused: stop trying (once, not every frame)
                    mat.enableInstancing = false;
                    InstancingRefused = true;
                }
            }
            for (int i = 0; i < Drawn; i++)
            {
                Graphics.RenderMesh(rp, _body, 0, _mB[i]);
                Graphics.RenderMesh(rp, _wingR, 0, _mR[i]);
                Graphics.RenderMesh(rp, _wingL, 0, _mL[i]);
            }
        }

        public bool Instanced => _mat != null && _mat.enableInstancing;
        public bool InstancingRefused { get; private set; }
        internal void ClearForTest() { _birds.Clear(); }
    }
}
