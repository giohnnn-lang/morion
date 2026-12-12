using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Morion.Data;

namespace Morion.Systems
{
    // Lily pads float on each pond (bobbing a little and turning slowly, some with a pink flower) and clumps of
    // reeds, some with cattails, stand along its shoreline and sway with the shared wind. Wading among the pads
    // she nudges them aside; walking through the reeds she bends them away, and both settle back after her.
    // Everything is procedural meshes drawn with RenderMesh, laid out from each pond's seed, so there are no
    // objects, assets or scene edits. Tunables: LookProfile.PondPlants (Lily*, Reed*, Cattail*). Boots itself.
    public class PondPlants : MonoBehaviour
    {
        public static PondPlants Instance { get; private set; }

        public class Pad
        {
            public int Pond;
            public Vector2 Home, Push;   // XZ centre on the water, and how far she has nudged it
            public float Size, Yaw, Phase, Y;
            public bool Flower;
        }

        public class Clump
        {
            public int Pond, Variant;
            public Vector3 Base;
            public float Yaw, Height, Phase;
            public bool Cattail;
            public Vector2 Lean;         // push bend (deg, as a vector toward where the tips go)
        }

        // the wind the grass shader sways along (posWS.x += sway; posWS.z += sway * 0.55)
        public static readonly Vector2 WindDir = new Vector2(1f, 0.55f).normalized;
        const int Variants = 3;

        readonly List<Pad> _pads = new();
        readonly List<Clump> _clumps = new();
        Mesh _padMesh, _flowerMesh;
        readonly Mesh[] _reed = new Mesh[Variants], _stalk = new Mesh[Variants], _head = new Mesh[Variants];
        Material _padMat, _flowerMat, _reedMat, _headMat;
        int _builtHash = int.MinValue;
        Scene _scene; bool _sceneSeen;   // rebuild on a scene change (ground heights differ); compared like WaterPonds does
        Transform _player;
        float _findPlayer;
        LookProfile _fallback;
        internal Vector3? PusherForTest;   // self-test: push from here instead of from her

        public IReadOnlyList<Pad> Pads => _pads;
        public IReadOnlyList<Clump> Clumps => _clumps;
        public int Drawn { get; private set; }
        public int Layouts { get; private set; }

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("PondPlants").AddComponent<PondPlants>();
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
            DropMeshes();
            foreach (var m in new[] { _padMat, _flowerMat, _reedMat, _headMat }) if (m != null) Destroy(m);
        }

        void DropMeshes()
        {
            if (_padMesh != null) Destroy(_padMesh);
            if (_flowerMesh != null) Destroy(_flowerMesh);
            for (int i = 0; i < Variants; i++)
            {
                if (_reed[i] != null) Destroy(_reed[i]);
                if (_stalk[i] != null) Destroy(_stalk[i]);
                if (_head[i] != null) Destroy(_head[i]);
                _reed[i] = _stalk[i] = _head[i] = null;
            }
            _padMesh = _flowerMesh = null;
        }

        // ---- layout (pure, from the pond's seed) ------------------------------------------------------------
        static float Rnd(System.Random r) => (float)r.NextDouble();

        public static List<Pad> LayoutPads(PondSpec s, int pond, LookProfile D)
        {
            var list = new List<Pad>();
            if (s == null || s.Radius <= 0.1f || D == null) return list;
            var rng = new System.Random(s.Seed * 7919 + pond * 131 + D.PondPlantsSeed * 17 + 1);
            int want = Mathf.Clamp(Mathf.RoundToInt(s.Radius * Mathf.Max(0f, D.LilyPadsPerRadius)), 0, 40);
            float lo = Mathf.Clamp(Mathf.Min(D.LilyPadBand.x, D.LilyPadBand.y), 0f, 0.95f);
            float hi = Mathf.Clamp(Mathf.Max(D.LilyPadBand.x, D.LilyPadBand.y), 0f, 0.95f);
            float sMin = Mathf.Max(0.05f, Mathf.Min(D.LilyPadSize.x, D.LilyPadSize.y)), sMax = Mathf.Max(sMin, Mathf.Max(D.LilyPadSize.x, D.LilyPadSize.y));
            for (int tries = 0; list.Count < want && tries < want * 30; tries++)
            {
                float a = Rnd(rng) * Mathf.PI * 2f;
                float size = Mathf.Lerp(sMin, sMax, Rnd(rng));
                float shore = WaterPonds.ShoreRadius(s, a);
                float r = Mathf.Min(shore * Mathf.Lerp(lo, hi, Rnd(rng)), shore - 0.05f - size);
                if (r < 0f) continue;
                var home = new Vector2(s.Center.x + Mathf.Cos(a) * r, s.Center.y + Mathf.Sin(a) * r);
                bool clash = false;
                foreach (var p in list) if ((p.Home - home).magnitude < (p.Size + size) * 1.05f) { clash = true; break; }
                if (clash) continue;
                list.Add(new Pad { Pond = pond, Home = home, Size = size, Yaw = Rnd(rng) * 360f, Phase = Rnd(rng) * 10f, Flower = Rnd(rng) < D.LilyFlowerShare });
            }
            return list;
        }

        public static List<Clump> LayoutReeds(PondSpec s, int pond, LookProfile D)
        {
            var list = new List<Clump>();
            if (s == null || s.Radius <= 0.1f || D == null) return list;
            var rng = new System.Random(s.Seed * 104729 + pond * 197 + D.PondPlantsSeed * 23 + 2);
            int want = Mathf.Clamp(Mathf.RoundToInt(s.Radius * Mathf.Max(0f, D.ReedClumpsPerRadius)), 0, 40);
            float bLo = Mathf.Min(D.ReedShoreBand.x, D.ReedShoreBand.y), bHi = Mathf.Max(D.ReedShoreBand.x, D.ReedShoreBand.y);
            float hLo = Mathf.Max(0.1f, Mathf.Min(D.ReedHeight.x, D.ReedHeight.y)), hHi = Mathf.Max(hLo, Mathf.Max(D.ReedHeight.x, D.ReedHeight.y));
            for (int i = 0; i < want; i++)
            {
                float a = (i + 0.5f + (Rnd(rng) - 0.5f) * 0.7f) / want * Mathf.PI * 2f;
                float shore = WaterPonds.ShoreRadius(s, a);
                float r = Mathf.Max(0.1f, shore + Mathf.Lerp(bLo, bHi, Rnd(rng)));
                list.Add(new Clump
                {
                    Pond = pond, Base = new Vector3(s.Center.x + Mathf.Cos(a) * r, 0f, s.Center.y + Mathf.Sin(a) * r),
                    Yaw = Rnd(rng) * 360f, Height = Mathf.Lerp(hLo, hHi, Rnd(rng)), Phase = Rnd(rng) * 10f,
                    Variant = rng.Next(Variants), Cattail = Rnd(rng) < D.CattailShare,
                });
            }
            return list;
        }

        // Wind lean of a reed clump (deg, as a vector along the wind): sway plus a gust lean, scaled by the shared wind.
        public static Vector2 WindLean(float swayDeg, float hz, float gustDeg, float gust01, float strength, float t, float phase)
        {
            float w = Mathf.Sin((t * hz + phase) * Mathf.PI * 2f) + 0.35f * Mathf.Sin((t * hz * 2.3f + phase * 1.7f) * Mathf.PI * 2f);
            float g = Mathf.Clamp01(gust01);
            return WindDir * ((Mathf.Abs(swayDeg) * w / 1.35f + Mathf.Abs(gustDeg) * g * g) * Mathf.Max(0f, strength));
        }

        // Where a pad is drawn at time t (centre on the water, bobbing) and how it is turned; frogs sit on this.
        public static Vector3 PadPose(Pad p, LookProfile D, float t, out Quaternion rot)
        {
            Vector2 at = p.Home + p.Push;
            float bob = Mathf.Sin((t * D.LilyBobHz + p.Phase) * Mathf.PI * 2f) * D.LilyBob;
            rot = Quaternion.Euler(0f, p.Yaw + t * D.LilyTurn * (p.Phase > 5f ? 1f : -1f), 0f);
            return new Vector3(at.x, p.Y + bob, at.y);
        }

        // Push away from the pusher: full `most` at the pusher, nothing at `reach`; points from the pusher to `at`.
        public static Vector2 PushAway(Vector2 at, Vector2 pusher, float reach, float most)
        {
            Vector2 d = at - pusher;
            float m = d.magnitude;
            if (reach <= 0f || m >= reach) return Vector2.zero;
            Vector2 dir = m > 1e-4f ? d / m : Vector2.right;
            return dir * most * (1f - m / reach);
        }

        static int LayoutHash(LookProfile D)
        {
            unchecked
            {
                int h = D.PondPlantsEnabled && D.WaterEnabled ? 17 : 3;
                if (D.Ponds != null)
                    foreach (var s in D.Ponds)
                        if (s != null) h = h * 31 + s.Center.GetHashCode() * 7 + s.Radius.GetHashCode() + s.Seed * 13 + s.Wobble.GetHashCode();
                h = h * 31 + D.PondPlantsSeed;
                h = h * 31 + D.LilyPadsPerRadius.GetHashCode(); h = h * 31 + D.LilyPadSize.GetHashCode(); h = h * 31 + D.LilyPadBand.GetHashCode();
                h = h * 31 + D.LilyFlowerShare.GetHashCode(); h = h * 31 + D.ReedClumpsPerRadius.GetHashCode(); h = h * 31 + D.ReedBlades;
                h = h * 31 + D.ReedHeight.GetHashCode(); h = h * 31 + D.ReedSpread.GetHashCode(); h = h * 31 + D.ReedShoreBand.GetHashCode();
                h = h * 31 + D.CattailShare.GetHashCode();
                return h;
            }
        }

        void Build(LookProfile D)
        {
            _pads.Clear(); _clumps.Clear();
            DropMeshes();
            if (!D.PondPlantsEnabled || !D.WaterEnabled || D.Ponds == null) return;
            for (int i = 0; i < D.Ponds.Count; i++)
            {
                var s = D.Ponds[i];
                if (s == null) continue;
                float surface = (WaterPonds.GroundHeight(s.Center.x, s.Center.y, out float gy) ? gy : 0f) + D.WaterLift + 0.012f;
                foreach (var p in LayoutPads(s, i, D)) { p.Y = surface + 0.004f + Mathf.Abs(D.LilyBob); _pads.Add(p); }
                foreach (var c in LayoutReeds(s, i, D))
                {
                    c.Base.y = WaterPonds.GroundHeight(c.Base.x, c.Base.z, out float cy) ? cy : surface;
                    _clumps.Add(c);
                }
            }
            Layouts++;
        }

        // ---- meshes (unit size; scaled per draw) -------------------------------------------------------------
        static Mesh PadMesh()
        {
            // a round leaf with a notch cut to the centre, rim turned up a little
            const int seg = 24; const float notch = 0.16f;
            var v = new List<Vector3> { Vector3.zero };
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(notch, Mathf.PI * 2f - notch, i / (float)seg);
                v.Add(new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)));
            }
            var t = new List<int>();
            for (int i = 1; i <= seg; i++) { t.Add(0); t.Add(i + 1); t.Add(i); }
            var m = new Mesh { name = "LilyPad" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh FlowerMesh()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Ring(int n, float len, float lift, float width, float turn)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = (i + turn) / n * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = new Vector3(-d.z, 0f, d.x);
                    int b = v.Count;
                    v.Add(d * 0.1f);
                    v.Add(d * len * 0.55f + Vector3.up * lift * 0.45f - side * width);
                    v.Add(d * len + Vector3.up * lift);
                    v.Add(d * len * 0.55f + Vector3.up * lift * 0.45f + side * width);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                }
            }
            Ring(8, 1f, 0.45f, 0.24f, 0f);
            Ring(6, 0.62f, 0.75f, 0.2f, 0.5f);
            var m = new Mesh { name = "LilyFlower" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // A blade from `b` up to unit height h, bending toward `lean`, tapering to a point.
        static void Blade(List<Vector3> v, List<int> t, Vector3 b, Vector3 lean, float h, float bend, float width)
        {
            Vector3 side = Vector3.Cross(Vector3.up, lean).normalized;
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            const int seg = 4;
            int start = v.Count;
            for (int k = 0; k <= seg; k++)
            {
                float u = k / (float)seg;
                Vector3 c = b + Vector3.up * (h * u) + lean * (bend * u * u);
                float w = width * (1f - u) + 0.0015f;
                v.Add(c - side * w); v.Add(c + side * w);
            }
            for (int k = 0; k < seg; k++)
            {
                int i = start + k * 2;
                t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3);
            }
        }

        static void ReedMeshes(int variant, LookProfile D, out Mesh reed, out Mesh stalk, out Mesh head)
        {
            var rng = new System.Random(4241 + variant * 61 + D.PondPlantsSeed * 7);
            var v = new List<Vector3>(); var t = new List<int>();
            int blades = Mathf.Clamp(D.ReedBlades, 1, 24);
            float spread = Mathf.Max(0f, D.ReedSpread);
            for (int i = 0; i < blades; i++)
            {
                float a = Rnd(rng) * Mathf.PI * 2f, r = Mathf.Sqrt(Rnd(rng)) * spread * 0.5f;
                Vector3 b = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Vector3 lean = b.sqrMagnitude > 1e-6f ? b.normalized : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float h = Mathf.Lerp(0.6f, 1f, Rnd(rng));
                Blade(v, t, b, lean, h, Mathf.Lerp(0.04f, 0.2f, Rnd(rng)) * h, Mathf.Lerp(0.012f, 0.02f, Rnd(rng)));
            }
            reed = new Mesh { name = "Reeds" };
            reed.SetVertices(v); reed.SetTriangles(t, 0); reed.RecalculateNormals(); reed.RecalculateBounds();

            // one or two straight cattail stalks with a brown head near the top
            var sv = new List<Vector3>(); var st = new List<int>();
            var hv = new List<Vector3>(); var ht = new List<int>();
            int n = 1 + (Rnd(rng) < 0.5f ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                float a = Rnd(rng) * Mathf.PI * 2f, r = Rnd(rng) * spread * 0.25f;
                Vector3 b = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Vector3 lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float top = Mathf.Lerp(0.95f, 1.08f, Rnd(rng)), lean01 = Mathf.Lerp(0.01f, 0.05f, Rnd(rng));
                Blade(sv, st, b, lean, top, lean01, 0.006f);
                // head: a six-sided body from 74% to 90% of the stalk, following its lean
                const int sides = 6; const float rad = 0.022f;
                float u0 = 0.74f, u1 = 0.9f;
                Vector3 c0 = b + Vector3.up * top * u0 + lean * lean01 * u0 * u0, c1 = b + Vector3.up * top * u1 + lean * lean01 * u1 * u1;
                int s0 = hv.Count;
                for (int k = 0; k < sides; k++)
                {
                    float ang = k / (float)sides * Mathf.PI * 2f;
                    Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * rad;
                    hv.Add(c0 + o); hv.Add(c1 + o);
                }
                int capB = hv.Count; hv.Add(c0 - Vector3.up * 0.01f);
                int capT = hv.Count; hv.Add(c1 + Vector3.up * 0.012f);
                for (int k = 0; k < sides; k++)
                {
                    int a0 = s0 + k * 2, a1 = s0 + ((k + 1) % sides) * 2;
                    ht.Add(a0); ht.Add(a0 + 1); ht.Add(a1); ht.Add(a1); ht.Add(a0 + 1); ht.Add(a1 + 1);
                    ht.Add(capB); ht.Add(a0); ht.Add(a1);
                    ht.Add(capT); ht.Add(a1 + 1); ht.Add(a0 + 1);
                }
            }
            stalk = new Mesh { name = "CattailStalks" };
            stalk.SetVertices(sv); stalk.SetTriangles(st, 0); stalk.RecalculateNormals(); stalk.RecalculateBounds();
            head = new Mesh { name = "CattailHeads" };
            head.SetVertices(hv); head.SetTriangles(ht, 0); head.RecalculateNormals(); head.RecalculateBounds();
        }

        static Material LitMat(string name, float smooth, bool twoSided)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name };
            if (twoSided) m.SetFloat("_Cull", 0f);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        void EnsureAssets(LookProfile D)
        {
            if (_padMesh == null) _padMesh = PadMesh();
            if (_flowerMesh == null) _flowerMesh = FlowerMesh();
            for (int i = 0; i < Variants; i++) if (_reed[i] == null) ReedMeshes(i, D, out _reed[i], out _stalk[i], out _head[i]);
            if (_padMat == null) _padMat = LitMat("LilyPadMat", 0.45f, true);
            if (_flowerMat == null) _flowerMat = LitMat("LilyFlowerMat", 0.2f, true);
            if (_reedMat == null) _reedMat = LitMat("ReedMat", 0.15f, true);
            if (_headMat == null) _headMat = LitMat("CattailMat", 0.1f, false);
        }

        static void Tint(Material m, Color c) { if (m != null) { m.SetColor("_BaseColor", c); m.color = c; } }

        // ---- per frame -------------------------------------------------------------------------------------
        void LateUpdate()
        {
            var D = Data;
            Drawn = 0;
            int hash = LayoutHash(D);
            var scene = SceneManager.GetActiveScene();
            if (hash != _builtHash || !_sceneSeen || scene != _scene) { _builtHash = hash; _sceneSeen = true; _scene = scene; Build(D); }
            if (_pads.Count == 0 && _clumps.Count == 0) return;
            EnsureAssets(D);
            if (_padMat == null) return;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            Vector3? pusher = PusherForTest ?? (_player != null ? _player.position : (Vector3?)null);
            Vector2 push2 = pusher.HasValue ? new Vector2(pusher.Value.x, pusher.Value.z) : new Vector2(1e6f, 1e6f);
            float dt = Time.deltaTime, t = Time.time;

            Tint(_padMat, D.LilyPadColor); Tint(_flowerMat, D.LilyFlowerColor); Tint(_reedMat, D.ReedColor); Tint(_headMat, D.CattailColor);
            var cam = UnityEngine.Camera.main;
            var flat = new RenderParams(_padMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
            var flowerRp = new RenderParams(_flowerMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
            var castMode = D.ReedCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var reedRp = new RenderParams(_reedMat) { shadowCastingMode = castMode, receiveShadows = true, layer = gameObject.layer, camera = cam };
            var headRp = new RenderParams(_headMat) { shadowCastingMode = castMode, receiveShadows = true, layer = gameObject.layer, camera = cam };

            float padK = 1f - Mathf.Exp(-Mathf.Max(0.1f, D.LilyPushRate) * dt);
            foreach (var p in _pads)
            {
                Vector2 want = PushAway(p.Home, push2, p.Size + Mathf.Max(0f, D.LilyPushReach), Mathf.Max(0f, D.LilyPushMax));
                p.Push = Vector2.Lerp(p.Push, want, padK);
                var pos = PadPose(p, D, t, out var rot);
                Graphics.RenderMesh(flat, _padMesh, 0, Matrix4x4.TRS(pos, rot, Vector3.one * p.Size));
                Drawn++;
                if (p.Flower && _flowerMat != null)
                {
                    Vector3 off = rot * new Vector3(-0.3f * p.Size, 0.012f, 0.1f * p.Size);
                    Graphics.RenderMesh(flowerRp, _flowerMesh, 0, Matrix4x4.TRS(pos + off, rot, Vector3.one * Mathf.Max(0.01f, D.LilyFlowerSize)));
                    Drawn++;
                }
            }

            var wd = WindDirector.Instance;
            float gust = wd != null ? wd.Gust01 : 0.5f, strength = WindDirector.Current;
            float reedK = 1f - Mathf.Exp(-Mathf.Max(0.1f, D.ReedPushRate) * dt);
            foreach (var c in _clumps)
            {
                Vector2 want = PushAway(new Vector2(c.Base.x, c.Base.z), push2, D.ReedPushReach, D.ReedPushDeg);
                c.Lean = Vector2.Lerp(c.Lean, want, reedK);
                Vector2 lean = WindLean(D.ReedSwayDeg, D.ReedSwayHz, D.ReedGustDeg, gust, strength, t, c.Phase) + c.Lean;
                float deg = lean.magnitude;
                Quaternion tilt = deg > 1e-3f ? Quaternion.AngleAxis(deg, Vector3.Cross(Vector3.up, new Vector3(lean.x, 0f, lean.y) / deg)) : Quaternion.identity;
                var m = Matrix4x4.TRS(c.Base, tilt * Quaternion.Euler(0f, c.Yaw, 0f), new Vector3(1f, c.Height, 1f));
                int v = Mathf.Clamp(c.Variant, 0, Variants - 1);
                if (_reedMat != null) { Graphics.RenderMesh(reedRp, _reed[v], 0, m); Drawn++; }
                if (c.Cattail && _reedMat != null && _headMat != null)
                {
                    Graphics.RenderMesh(reedRp, _stalk[v], 0, m);
                    Graphics.RenderMesh(headRp, _head[v], 0, m);
                    Drawn += 2;
                }
            }
        }

        internal void RebuildForTest() { _builtHash = int.MinValue; }
    }
}
