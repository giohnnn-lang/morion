using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // FX_DAWNSPROUTS: as the Dawn Bloom's ring of light petals sweeps out across the ground, little flowers spring up
    // behind it: each one pops up from the ground with a small overshoot a moment after the wave passes its spot,
    // stands swaying gently in soft dawn colours (petals round a golden middle, two leaves on the stem), then droops,
    // shrinks and fades away. Spread evenly over the ground the wave crosses, never right at her feet, only on solid
    // ground. All flowers are one mesh rebuilt each frame (one draw), in the shared soft-alpha material. Watches
    // UltimateStrike (Phase, Center, WaveRadiusNow); changes nothing. Tunables: LookProfile.Sprout*.
    public class DawnSprouts : MonoBehaviour
    {
        public static DawnSprouts Instance { get; private set; }

        // read-outs for the self-test
        public int Sprouted { get; private set; }
        public int Out => _live.Count;
        public int VertsNow => _mesh != null ? _mesh.vertexCount : 0;

        struct Sprout { public Vector3 At; public float Age, Delay, Life, Size, Yaw, Phase; public int Colour; }
        readonly List<Sprout> _live = new();
        Mesh _mesh;
        Material _mat;
        MeshRenderer _r;
        float _prevR, _carry;
        bool _blooming;
        System.Random _rng = new System.Random(4242);
        static readonly RaycastHit[] _hits = new RaycastHit[8];
        // the flower's parts, built once: stem (+leaves) and head, each with which vertices take the petal colour
        static Vector3[] _stemV, _headV; static Color[] _stemC, _headC; static bool[] _headPetal; static int[] _stemT, _headT;
        readonly List<Vector3> _v = new(); readonly List<Color> _c = new(); readonly List<int> _t = new();

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("DawnSprouts").AddComponent<DawnSprouts>();
            else Instance.ClearForTest();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mesh = new Mesh { name = "DawnSprouts" };
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _r = gameObject.AddComponent<MeshRenderer>();
            var baseMat = SweatDrop.DropMat();
            if (baseMat != null)
            {
                // the soft-alpha look, but writing depth so flowers in the one mesh hide the ones behind them
                _mat = new Material(baseMat) { name = "DawnSprouts" };
                _mat.SetInt("_ZWrite", 1);
                _mat.renderQueue = 3000;
                _r.sharedMaterial = _mat;
            }
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _r.receiveShadows = false;
            _r.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; if (_mesh != null) Destroy(_mesh); if (_mat != null) Destroy(_mat); }

        // ---- pure rules ----
        // How many flowers belong in the ring the wave crossed from `r0` to `r1` (m): `density` per m², leaving out
        // the disc of radius `minR` round her.
        public static float SproutCount(float r0, float r1, float minR, float density)
        {
            float a = Mathf.Max(Mathf.Max(0f, r0), minR), b = Mathf.Max(r1, minR);
            if (b <= a) return 0f;
            return Mathf.Max(0f, density) * Mathf.PI * (b * b - a * a);
        }

        // A spot in that ring for an even 0..1 number `u`: spread evenly over the ring's area.
        public static float SproutRadius(float u, float r0, float r1, float minR)
        {
            float a = Mathf.Max(Mathf.Max(0f, r0), minR), b = Mathf.Max(r1, a);
            return Mathf.Sqrt(Mathf.Lerp(a * a, b * b, Mathf.Clamp01(u)));
        }

        // A flower `t` s after the wave passed: waits `delay`, grows over `grow` (with a small overshoot), stands until
        // `life`, then wilts over `wilt`: its size (share), how far its head has drooped (0..1) and how visible it is.
        public static void SproutPose(float t, float delay, float grow, float life, float wilt, out float scale, out float droop, out float alpha)
        {
            float g = Mathf.Max(0.01f, grow), w = Mathf.Max(0.01f, wilt);
            float u = t - Mathf.Max(0f, delay);
            if (u <= 0f || u >= life + w) { scale = 0f; droop = 0f; alpha = 0f; return; }
            if (u < g)
            {
                float k = u / g;
                scale = Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.22f * Mathf.Sin(k * Mathf.PI));
                droop = 0f; alpha = 1f;
                return;
            }
            if (u < life) { scale = 1f; droop = 0f; alpha = 1f; return; }
            float q = (u - life) / w;
            droop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(q * 1.6f));
            scale = 1f - 0.45f * q * q;
            alpha = 1f - q * q;
        }

        // ---- watch the ultimate ----
        void Update()
        {
            var u = UltimateStrike.Instance;
            if (u != null) Step(u.Now, u.Center, u.WaveRadiusNow);
            Age(Time.deltaTime);
        }

        void Step(UltimateStrike.Phase now, Vector3 center, float radius)
        {
            var L = Look;
            if (now != UltimateStrike.Phase.Bloom) { _blooming = false; return; }
            if (!_blooming) { _blooming = true; _prevR = 0f; _carry = 0f; }
            if (!L.SproutsEnabled || radius <= _prevR) return;
            Ring(L, center, _prevR, radius);
            _prevR = radius;
        }

        void Ring(LookProfile L, Vector3 center, float r0, float r1)
        {
            _carry += SproutCount(r0, r1, L.SproutMinRadius, L.SproutDensity);
            int cap = Mathf.Max(0, L.SproutMax);
            while (_carry >= 1f)
            {
                _carry -= 1f;
                if (_live.Count >= cap) continue;
                float r = SproutRadius((float)_rng.NextDouble(), r0, r1, L.SproutMinRadius);
                float a = (float)_rng.NextDouble() * Mathf.PI * 2f;
                var p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                if (!Ground(p, out var at)) continue;
                int colours = L.SproutPetals != null ? L.SproutPetals.Length : 0;
                _live.Add(new Sprout
                {
                    At = at, Age = 0f,
                    Delay = (float)_rng.NextDouble() * Mathf.Max(0f, L.SproutDelayMax),
                    Life = Mathf.Max(0.1f, L.SproutLife) * (1f + ((float)_rng.NextDouble() * 2f - 1f) * Mathf.Clamp01(L.SproutLifeSpread)),
                    Size = Mathf.Max(0.02f, L.SproutHeight) * (1f + ((float)_rng.NextDouble() * 2f - 1f) * Mathf.Clamp01(L.SproutSizeSpread)),
                    Yaw = (float)_rng.NextDouble() * 360f,
                    Phase = (float)_rng.NextDouble() * Mathf.PI * 2f,
                    Colour = colours > 0 ? _rng.Next(colours) : 0,
                });
                Sprouted++;
            }
        }

        static bool Ground(Vector3 p, out Vector3 at)
        {
            at = p;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 2f, Vector3.down, _hits, 5f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider == null || h.collider.GetComponentInParent<Combatant>() != null || h.collider.attachedRigidbody != null) continue;
                if (Vector3.Angle(h.normal, Vector3.up) > 35f) continue;   // no flowers up walls or steep rock
                if (h.distance < best) { best = h.distance; at = h.point; found = true; }
            }
            return found;
        }

        void Age(float dt)
        {
            var L = Look;
            if (_live.Count == 0) { if (_r.enabled) { _r.enabled = false; _mesh.Clear(); } return; }
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var s = _live[i];
                s.Age += dt;
                if (s.Age >= s.Delay + s.Life + Mathf.Max(0.01f, L.SproutWilt) || !L.SproutsEnabled) { _live.RemoveAt(i); continue; }
                _live[i] = s;
            }
            Rebuild(L);
        }

        void Rebuild(LookProfile L)
        {
            Templates(L);
            _v.Clear(); _c.Clear(); _t.Clear();
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var s in _live)
            {
                SproutPose(s.Age, s.Delay, L.SproutGrow, s.Life, L.SproutWilt, out float k, out float droop, out float alpha);
                if (k <= 0f || alpha <= 0f) continue;
                float sway = Mathf.Sin(s.Age * Mathf.Max(0f, L.SproutSwayHz) * Mathf.PI * 2f + s.Phase) * L.SproutSwayDeg;
                var root = Matrix4x4.TRS(s.At, Quaternion.Euler(sway * 0.5f, s.Yaw, sway), Vector3.one * (s.Size * k));
                var head = root * Matrix4x4.TRS(new Vector3(0f, 0.82f, 0f), Quaternion.Euler(droop * L.SproutDroopDeg + sway * 0.6f, 0f, 0f), Vector3.one);
                Color petal = L.SproutPetals != null && L.SproutPetals.Length > 0 ? L.SproutPetals[Mathf.Clamp(s.Colour, 0, L.SproutPetals.Length - 1)] : Color.white;
                Append(root, _stemV, _stemC, null, petal, _stemT, alpha, ref lo, ref hi);
                Append(head, _headV, _headC, _headPetal, petal, _headT, alpha, ref lo, ref hi);
            }
            _mesh.Clear();
            if (_v.Count == 0) { _r.enabled = false; return; }
            _mesh.indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.SetVertices(_v); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0, false);
            _mesh.bounds = new Bounds((lo + hi) * 0.5f, hi - lo + Vector3.one * 0.2f);
            _r.enabled = true;
        }

        void Append(Matrix4x4 m, Vector3[] v, Color[] c, bool[] petalAt, Color petal, int[] t, float alpha, ref Vector3 lo, ref Vector3 hi)
        {
            int b = _v.Count;
            for (int i = 0; i < v.Length; i++)
            {
                var p = m.MultiplyPoint3x4(v[i]);
                _v.Add(p);
                lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                var col = petalAt != null && petalAt[i] ? petal : c[i];
                col.a *= alpha;
                _c.Add(col);
            }
            for (int i = 0; i < t.Length; i++) _t.Add(b + t[i]);
        }

        // ---- the flower, about 1 unit tall: stem from the ground to 0.82 with two leaves; the head (pivot at its
        // middle) is five petals round a golden middle, tipped up a little so they read from above ----
        static void Templates(LookProfile L)
        {
            if (_stemV != null) return;
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color stem = L.SproutStem, leaf = Color.Lerp(L.SproutStem, Color.white, 0.12f);
            for (int q = 0; q < 2; q++)   // two crossed strips make the stem read from any side
            {
                Vector3 side = q == 0 ? new Vector3(0.025f, 0f, 0f) : new Vector3(0f, 0f, 0.025f);
                Quad(v, c, t, -side, side, side + Vector3.up * 0.84f, -side + Vector3.up * 0.84f, stem);
            }
            Leaf(v, c, t, new Vector3(0f, 0.28f, 0f), 35f, leaf);
            Leaf(v, c, t, new Vector3(0f, 0.44f, 0f), 215f, leaf);
            _stemV = v.ToArray(); _stemC = c.ToArray(); _stemT = t.ToArray();

            v.Clear(); c.Clear(); t.Clear();
            var petalAt = new List<bool>();
            float head = Mathf.Clamp(L.SproutHeadShare, 0.3f, 1.5f) * 0.5f;
            for (int k = 0; k < 5; k++)
            {
                float yaw = k * 72f;
                var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-28f, 0f, 0f);   // tipped up toward the sky
                int s0 = v.Count;
                Ellipse(v, c, t, rot, new Vector3(0f, 0f, head * 0.55f), head * 0.45f, head * 0.3f, Color.white);
                for (int i = s0; i < v.Count; i++) petalAt.Add(true);
            }
            int m0 = v.Count;
            Ellipse(v, c, t, Quaternion.identity, new Vector3(0f, 0.02f, 0f), head * 0.24f, head * 0.24f, L.SproutMiddle);
            for (int i = m0; i < v.Count; i++) petalAt.Add(false);
            _headV = v.ToArray(); _headC = c.ToArray(); _headT = t.ToArray(); _headPetal = petalAt.ToArray();
        }

        static void Tri2(List<int> t, int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(b); }

        static void Quad(List<Vector3> v, List<Color> c, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color col)
        {
            int b = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            for (int i = 0; i < 4; i++) c.Add(col);
            Tri2(t, b, b + 1, b + 2); Tri2(t, b, b + 2, b + 3);
        }

        static void Leaf(List<Vector3> v, List<Color> c, List<int> t, Vector3 at, float yaw, Color col)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-35f, 0f, 0f);
            Ellipse(v, c, t, rot, at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.04f, 0.09f), 0.1f, 0.045f, col, true);
        }

        // A flat ellipse lying in its own xz plane (long along z), turned by `rot`, its middle at `mid`.
        static void Ellipse(List<Vector3> v, List<Color> c, List<int> t, Quaternion rot, Vector3 mid, float along, float across, Color col, bool midIsWorld = false)
        {
            const int n = 10;
            int b = v.Count;
            Vector3 centre = midIsWorld ? mid : rot * mid;
            v.Add(centre); c.Add(col);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                v.Add(centre + rot * new Vector3(Mathf.Sin(a) * across, 0f, Mathf.Cos(a) * along));
                c.Add(col);
            }
            for (int i = 0; i < n; i++) Tri2(t, b, b + 1 + i, b + 1 + (i + 1) % n);
        }

        internal void ClearForTest() { _live.Clear(); _blooming = false; _prevR = 0f; _carry = 0f; if (_mesh != null) _mesh.Clear(); if (_r != null) _r.enabled = false; }
        internal void StepForTest(UltimateStrike.Phase now, Vector3 center, float radius) => Step(now, center, radius);
        internal bool AllWithinForTest(Vector3 center, float minR, float maxR)
        {
            foreach (var s in _live)
            {
                Vector3 d = s.At - center; d.y = 0f;
                float r = d.magnitude;
                if (r < minR - 0.01f || r > maxR + 0.01f) return false;
            }
            return true;
        }
        internal void AgeForTest(float seconds) => Age(seconds);
        internal static int StemVertsForTest { get { Templates(Look); return _stemV.Length; } }
        internal static int HeadVertsForTest { get { Templates(Look); return _headV.Length; } }
        internal static float HeadReachForTest { get { Templates(Look); float m = 0f; foreach (var p in _headV) m = Mathf.Max(m, new Vector2(p.x, p.z).magnitude); return m; } }
    }
}
