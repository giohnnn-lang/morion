using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // Soft sun shafts slanting from the nearest tree crowns along the sun's direction, by day (fade out with
    // AmbientMotes.Night). One camera-facing quad per beam in a single small mesh, drawn additively with
    // Art/Shaders/MorionShaft (Resources/MorionFeel/Shaft) so the HDR colour catches the bloom. Trees and the
    // sun come from CanopyDapple. Tunables: LookProfile.Shaft*. Boots itself; no scene edit.
    public class LightShafts : MonoBehaviour
    {
        public static LightShafts Instance { get; private set; }
        public struct Beam { public Vector3 Top, Bottom; public float Alpha, GroundY; }

        readonly List<(Vector3 crown, float halfWidth, float groundY, int id)> _crowns = new List<(Vector3, float, float, int)>();
        readonly List<Beam> _beams = new List<Beam>();
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<Color> _c = new List<Color>();
        readonly List<int> _t = new List<int>();
        Mesh _mesh;
        Material _mat;

        public IReadOnlyList<Beam> Beams => _beams;
        public int ActiveCount => _beams.Count;

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("LightShafts").AddComponent<LightShafts>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mat = Resources.Load<Material>("MorionFeel/Shaft");
            if (_mat == null) { var sh = Shader.Find("Morion/Shaft"); if (sh != null) _mat = new Material(sh); }
            _mesh = new Mesh { name = "LightShafts" };
            _mesh.MarkDynamic();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mesh != null) Destroy(_mesh);
        }

        static float Hash(int i, int k) { uint h = (uint)(i * 73856093) ^ (uint)(k * 19349663) ^ 0x9e3779b9u; h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; return (h & 0xffff) / 65535f; }

        void LateUpdate()
        {
            _beams.Clear();
            var D = Data;
            var cd = CanopyDapple.Instance;
            var motes = AmbientMotes.Instance;
            var cam = UnityEngine.Camera.main;
            if (!D.ShaftsEnabled || D.ShaftMax <= 0 || cd == null || cd.Sun == null || cam == null || _mat == null) return;

            Vector3 L = cd.Sun.transform.forward;
            if (L.y > -0.1f) return;                                   // sun on the horizon or below
            float day = 1f - (motes != null ? motes.Night : 0f);
            float low = 1f + D.ShaftLowSunBoost * Mathf.Clamp01((0.85f + L.y) / 0.6f);   // brighter at a low sun
            float strength = D.ShaftStrength * day * low;
            if (strength < 0.005f) return;

            Vector3 focus = motes != null && motes.Player != null ? motes.Player.position : cam.transform.position;
            cd.CrownsNear(focus, D.ShaftMaxDistance, _crowns);
            float t = Time.time;
            foreach (var c in _crowns)
            {
                if (_beams.Count >= D.ShaftMax) break;
                int beamsHere = c.halfWidth > 2.2f ? 2 : 1;
                for (int k = 0; k < beamsHere && _beams.Count < D.ShaftMax; k++)
                {
                    float ang = Hash(c.id, k) * Mathf.PI * 2f, rad = Mathf.Sqrt(Hash(c.id, k + 7)) * c.halfWidth * 0.55f;
                    Vector3 top = c.crown + new Vector3(Mathf.Cos(ang) * rad, -c.halfWidth * 0.25f, Mathf.Sin(ang) * rad);
                    float toGround = (top.y - c.groundY) / -L.y + 0.4f;
                    float len = Mathf.Min(D.ShaftLength, toGround);
                    if (len < 1f) continue;
                    float pulse = 1f - D.ShaftPulseDepth * (0.5f + 0.5f * Mathf.Sin((t * D.ShaftPulseSpeed + Hash(c.id, k + 3)) * Mathf.PI * 2f));
                    _beams.Add(new Beam { Top = top, Bottom = top + L * len, Alpha = strength * pulse, GroundY = c.groundY });
                }
            }
            if (_beams.Count == 0) return;
            BuildMesh(D, cam.transform.position);
            var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            Graphics.RenderMesh(rp, _mesh, 0, Matrix4x4.identity);
        }

        void BuildMesh(LookProfile D, Vector3 camPos)
        {
            _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear();
            foreach (var b in _beams)
            {
                Vector3 axis = (b.Bottom - b.Top).normalized;
                Vector3 mid = (b.Top + b.Bottom) * 0.5f;
                Vector3 side = Vector3.Cross(axis, camPos - mid);
                if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(axis, Vector3.up);
                side.Normalize();
                Vector3 s0 = side * (D.ShaftWidth.x * 0.5f), s1 = side * (D.ShaftWidth.y * 0.5f);
                int i0 = _v.Count;
                _v.Add(b.Top - s0); _v.Add(b.Top + s0); _v.Add(b.Bottom - s1); _v.Add(b.Bottom + s1);
                _uv.Add(new Vector2(0f, 0f)); _uv.Add(new Vector2(1f, 0f)); _uv.Add(new Vector2(0f, 1f)); _uv.Add(new Vector2(1f, 1f));
                var col = D.ShaftColor; col.a = b.Alpha;
                for (int k = 0; k < 4; k++) _c.Add(col);
                _t.Add(i0); _t.Add(i0 + 1); _t.Add(i0 + 2);
                _t.Add(i0 + 1); _t.Add(i0 + 3); _t.Add(i0 + 2);
            }
            _mesh.Clear();
            _mesh.SetVertices(_v); _mesh.SetUVs(0, _uv); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }
    }
}
