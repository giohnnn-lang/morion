using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // Footprints. Each of the heroine's planted steps on dry land (HeroineMotion calls Leave from its footfall)
    // lays a soft sole-shaped print on the ground under that foot, turned the way she faces and mirrored for the
    // left foot. Prints stay a while and then fade; in rain they are darker and last longer, like mud. All prints
    // live in one dynamic mesh drawn with the Morion/Print shader, so the whole trail is a single draw call.
    public partial class Footprints : MonoBehaviour
    {
        public static Footprints Instance { get; private set; }

        struct Print { public Vector3 P, Right, Fwd; public float Born, Stay, Alpha; public bool Left; }

        readonly List<Print> _prints = new();
        readonly List<Vector3> _v = new();
        readonly List<Vector2> _uv = new();
        readonly List<Color> _c = new();
        readonly List<int> _tri = new();
        readonly RaycastHit[] _hits = new RaycastHit[8];
        Mesh _mesh;
        Material _mat;
        Transform _ignore;

        public int Count => _prints.Count;
        public int Made { get; private set; }
        public int Refused { get; private set; }
        public int Drawn { get; private set; }
        public bool HasMaterial => _mat != null;
        public float AlphaOf(int i) => i >= 0 && i < _prints.Count ? Strength(_prints[i], Time.time) : 0f;
        public Vector3 PointOf(int i) => i >= 0 && i < _prints.Count ? _prints[i].P : Vector3.zero;
        public bool LeftOf(int i) => i >= 0 && i < _prints.Count && _prints[i].Left;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Footprints").AddComponent<Footprints>();
            else Instance.ClearForTest();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var asset = Resources.Load<Material>("MorionFeel/Print");
            if (asset != null) _mat = new Material(asset);
            else { var sh = Shader.Find("Morion/Print"); if (sh != null) _mat = new Material(sh); }
            _mesh = new Mesh { name = "Footprints" };
            _mesh.MarkDynamic();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }

        // Called on each planted step. side 0 = left, 1 = right; root = her root transform (its colliders are
        // skipped when looking for the ground); groundY is used when no ground is found under the foot.
        public static void Leave(int side, Vector3 foot, Vector3 facing, float speed, Transform root, float groundY)
        {
            var L = Look;
            if (Instance == null || !L.PrintsEnabled || speed < L.PrintMinSpeed) return;
            if (Wading.InWater(foot)) return;
            Instance._ignore = root;
            Instance.Add(side == 0, foot, facing, groundY);
        }

        internal bool Add(bool left, Vector3 foot, Vector3 facing, float groundY)
        {
            var L = Look;
            if (!Lay(left, foot, facing, groundY, out var print)) { Refused++; return false; }
            WetFeet(ref print);   // just out of a pond: darker, longer (Footprints.WetFeet)
            while (_prints.Count >= Mathf.Max(1, L.PrintMax)) _prints.RemoveAt(0);
            _prints.Add(print);
            Made++;
            return true;
        }

        // A print on the ground under foot, facing that way (false on ground too steep for one). Shared by her
        // soles and the creatures' paws (Footprints.Paws).
        bool Lay(bool left, Vector3 foot, Vector3 facing, float groundY, out Print print)
        {
            var L = Look;
            print = default;
            Vector3 point = new Vector3(foot.x, groundY, foot.z), normal = Vector3.up;
            if (FindGround(foot, out var hit)) { point = hit.point; normal = hit.normal; }
            if (Vector3.Angle(normal, Vector3.up) > L.PrintMaxSlope) return false;

            facing.y = 0f;
            if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward;
            var fwd = Vector3.ProjectOnPlane(facing.normalized, normal).normalized;
            var right = Vector3.Cross(normal, fwd).normalized;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            print = new Print
            {
                P = point + normal * L.PrintLift,
                Right = right, Fwd = fwd, Left = left, Born = Time.time,
                Stay = L.PrintStay + L.PrintWetStay * wet,
                Alpha = Mathf.Clamp01(L.PrintColor.a + L.PrintWetAlpha * wet),
            };
            return true;
        }

        bool FindGround(Vector3 foot, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(foot + Vector3.up * 0.6f, Vector3.down, _hits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (_ignore != null && h.collider.transform.IsChildOf(_ignore)) continue;
                if (h.collider.attachedRigidbody != null) continue;   // not on monsters or loose props
                if (h.distance < bestD) { bestD = h.distance; best = h; }
            }
            return bestD < float.MaxValue;
        }

        static float Strength(Print p, float now)
        {
            var L = Look;
            float age = now - p.Born;
            if (age <= p.Stay) return p.Alpha;
            float k = (age - p.Stay) / Mathf.Max(0.05f, L.PrintFade);
            return k >= 1f ? 0f : p.Alpha * (1f - k) * (1f - k);
        }

        void Update()
        {
            var L = Look;
            float now = Time.time;
            StepWetFeet(Time.deltaTime);
            for (int i = _prints.Count - 1; i >= 0; i--)
                if (Strength(_prints[i], now) <= 0.002f && now - _prints[i].Born > _prints[i].Stay) _prints.RemoveAt(i);
            ExpirePaws(now);
            Drawn = 0;
            if (_mat == null || (_prints.Count == 0 && !HasPaws)) return;

            _v.Clear(); _uv.Clear(); _c.Clear(); _tri.Clear();
            float hw = L.PrintSize.x * 0.5f, hl = L.PrintSize.y * 0.5f;
            var tint = L.PrintColor;
            for (int i = 0; i < _prints.Count; i++)
            {
                var p = _prints[i];
                float a = Strength(p, now);
                if (a <= 0.002f) continue;
                Vector3 r = p.Right * hw, f = p.Fwd * hl;
                int b = _v.Count;
                _v.Add(p.P - r - f); _v.Add(p.P + r - f); _v.Add(p.P + r + f); _v.Add(p.P - r + f);
                float x = p.Left ? -1f : 1f;   // the arch sits on the inner side of each foot
                _uv.Add(new Vector2(-x, -1f)); _uv.Add(new Vector2(x, -1f)); _uv.Add(new Vector2(x, 1f)); _uv.Add(new Vector2(-x, 1f));
                var c = new Color(tint.r, tint.g, tint.b, a);
                _c.Add(c); _c.Add(c); _c.Add(c); _c.Add(c);
                _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
                Drawn++;
            }
            DrawPaws(now);   // creatures' paw prints go into the same mesh (Footprints.Paws)
            if (_v.Count == 0) return;
            _mesh.Clear();
            _mesh.SetVertices(_v); _mesh.SetUVs(0, _uv); _mesh.SetColors(_c); _mesh.SetTriangles(_tri, 0);
            _mesh.RecalculateBounds();
            _mat.SetFloat("_Softness", L.PrintSoftness);
            _mat.SetFloat("_Rim", L.PrintRim);
            var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            Graphics.RenderMesh(rp, _mesh, 0, Matrix4x4.identity);
        }

        // ---- test helpers ----
        internal void ClearForTest() { _prints.Clear(); Made = 0; Refused = 0; Drawn = 0; ClearPaws(); }
        internal void AgeForTest(float seconds)
        {
            for (int i = 0; i < _prints.Count; i++) { var p = _prints[i]; p.Born -= seconds; _prints[i] = p; }
            AgePaws(seconds);
        }

        partial void ExpirePaws(float now);
        partial void StepWetFeet(float dt);
        partial void WetFeet(ref Print p);
        partial void DrawPaws(float now);
        partial void ClearPaws();
        partial void AgePaws(float seconds);
    }
}
