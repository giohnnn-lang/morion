using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // One jelly glob from the boss's volley. It flies in a high arc from the boss's mouth to its spot, squashing and
    // stretching along its flight and wobbling, while a circle on the ground marks the spot (rim at once, a disc
    // filling in as it falls). On landing it splats: a burst of jelly, a ring, a little shake, and whoever stands
    // inside GlobRadius is hurt (unless they are dodging). The glob is a smooth glossy jelly ball (URP Lit), the mark
    // uses the additive telegraph material, two-sided. Game time. Numbers: CreatureMotionProfile.Globs.
    public class JellyGlob : MonoBehaviour
    {
        CreatureMotionProfile _m;
        Vector3 _from, _to;
        float _t, _damage, _arc;
        Combatant _victim;
        Transform _ball, _rim, _fill;
        Mesh _rimMesh, _fillMesh;
        Color[] _rimCol, _fillCol;
        Material _mat;
        bool _landed;

        public static int Thrown { get; private set; }
        public static int Splats { get; private set; }
        public static int Hits { get; private set; }
        public static JellyGlob Last { get; private set; }
        internal static bool HarmlessForTest;
        public bool Landed => _landed;
        public float Progress => _m != null ? Mathf.Clamp01(_t / Mathf.Max(0.05f, _m.GlobFlight)) : 0f;
        public Vector3 Spot => _to;
        public float HighestShown { get; private set; } = float.MinValue;

        // Where it is at share k of its flight: straight across, plus a parabola peaking `arc` above the higher end.
        public static Vector3 ArcAt(Vector3 from, Vector3 to, float arc, float k)
        {
            k = Mathf.Clamp01(k);
            Vector3 p = Vector3.Lerp(from, to, k);
            float top = Mathf.Max(from.y, to.y) + Mathf.Max(0f, arc);
            // a parabola through from.y at 0, to.y at 1 that peaks near `top`
            float lift = 4f * k * (1f - k) * (top - Mathf.Lerp(from.y, to.y, 0.5f));
            p.y = Mathf.Lerp(from.y, to.y, k) + lift;
            return p;
        }

        // The spots of a volley of n: the first right at her, the rest on a ring around her.
        public static Vector3 SpotFor(int i, int n, Vector3 her, float spread, float turn)
        {
            if (i <= 0 || n <= 1) return her;
            float a = turn + (i - 1) * Mathf.PI * 2f / Mathf.Max(1, n - 1);
            return her + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Max(0f, spread);
        }

        public static bool Inside(Vector3 spot, Vector3 who, float radius)
        {
            Vector3 d = who - spot; d.y = 0f;
            return d.magnitude <= radius;
        }

        public static JellyGlob Throw(CreatureMotionProfile M, Vector3 from, Vector3 to, float damage, Combatant victim)
        {
            if (M == null) return null;
            var go = new GameObject("JellyGlob");
            go.transform.position = from;
            var g = go.AddComponent<JellyGlob>();
            g._m = M; g._from = from; g._to = to; g._damage = damage; g._victim = victim; g._arc = M.GlobArc;
            g.Build();
            Thrown++; Last = g;
            return g;
        }

        void Build()
        {
            var M = _m;
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Glob";
            var col = ball.GetComponent<Collider>(); if (col != null) Destroy(col);
            ball.transform.SetParent(transform, false);
            ball.transform.localScale = Vector3.one * Mathf.Max(0.05f, M.GlobSize);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh != null)
            {
                _mat = new Material(sh) { name = "JellyGlobMat" };
                _mat.SetColor("_BaseColor", M.GlobColor);
                _mat.SetFloat("_Smoothness", 0.85f);
                if (_mat.HasProperty("_EmissionColor")) { _mat.EnableKeyword("_EMISSION"); _mat.SetColor("_EmissionColor", M.GlobColor * 0.25f); }
                ball.GetComponent<Renderer>().sharedMaterial = _mat;
            }
            var r0 = ball.GetComponent<Renderer>();
            r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _ball = ball.transform;

            // the landing mark, kept in world space at the spot
            _rimMesh = Disc(0.86f, 1f, out _rimCol);
            _fillMesh = Disc(0f, 1f, out _fillCol);
            _rim = Mark("GlobRim", _rimMesh);
            _fill = Mark("GlobFill", _fillMesh);
            Step();
        }

        internal static Mesh Disc(float inner, float outer, out Color[] col)   // also SporeCloud
        {
            const int N = 40;
            var v = new Vector3[N * 2]; var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v[i * 2] = d * inner; v[i * 2 + 1] = d * outer;
                int j = (i + 1) % N;
                t.AddRange(new[] { i * 2, i * 2 + 1, j * 2 + 1, i * 2, j * 2 + 1, j * 2 });
            }
            var m = new Mesh { name = "GlobMark", vertices = v, uv = new Vector2[v.Length] };
            m.SetTriangles(MeshSides.Both(t), 0);
            col = new Color[v.Length];
            m.colors = col;
            m.RecalculateBounds(); m.MarkDynamic();
            return m;
        }

        Transform Mark(string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            return go.transform;
        }

        void Update()
        {
            if (_landed) return;
            _t += Time.deltaTime;
            Step();
            if (_t >= Mathf.Max(0.05f, _m.GlobFlight)) Land();
        }

        void Step()
        {
            var M = _m;
            float k = Progress;
            Vector3 p = ArcAt(_from, _to, _arc, k);
            Vector3 ahead = ArcAt(_from, _to, _arc, Mathf.Min(1f, k + 0.02f)) - p;
            _ball.position = p;
            HighestShown = Mathf.Max(HighestShown, p.y);
            float speed = ahead.magnitude / Mathf.Max(1e-4f, 0.02f * Mathf.Max(0.05f, M.GlobFlight));
            float stretch = Mathf.Clamp(speed * 0.02f, 0f, 0.35f);
            float wob = Mathf.Sin(_t * 26f) * 0.06f;
            float s = Mathf.Max(0.05f, M.GlobSize);
            if (ahead.sqrMagnitude > 1e-8f) _ball.rotation = Quaternion.LookRotation(ahead.normalized);
            _ball.localScale = new Vector3(s * (1f - stretch * 0.5f + wob), s * (1f - stretch * 0.5f - wob), s * (1f + stretch));

            Vector3 ground = _to + Vector3.up * 0.05f;
            float R = Mathf.Max(0.1f, M.GlobRadius);
            _rim.position = ground; _rim.rotation = Quaternion.identity; _rim.localScale = new Vector3(R, 1f, R);
            _fill.position = ground; _fill.rotation = Quaternion.identity;
            float fillR = R * Mathf.Max(0.02f, k);
            _fill.localScale = new Vector3(fillR, 1f, fillR);
            float warn = k > 0.85f ? 1.6f : 1f;
            var rc = M.GlobColor * (1.2f * warn);
            var fc = M.GlobColor * (0.35f * warn);
            for (int i = 0; i < _rimCol.Length; i++) _rimCol[i] = rc;
            for (int i = 0; i < _fillCol.Length; i++) _fillCol[i] = (i % 2 == 0 ? fc * 0.3f : fc);
            _rimMesh.colors = _rimCol; _fillMesh.colors = _fillCol;
        }

        void Land()
        {
            _landed = true;
            Splats++;
            var M = _m;
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (M.GlobSplat > 0) hf.Burst(_to + Vector3.up * 0.3f, M.GlobSplat, M.GlobColor);
                if (M.GlobShake > 0f) hf.ShakeCamera(M.GlobShake);
            }
            CombatFx.Ring(_to, M.GlobColor, M.GlobRadius);
            if (!HarmlessForTest && _victim != null && !_victim.IsDead && Inside(_to, _victim.transform.position, M.GlobRadius))
            {
                if (!_victim.TryEvade())
                {
                    Vector3 dir = _victim.transform.position - _to; dir.y = 0f;
                    _victim.TakeDamage(_damage, dir.sqrMagnitude > 1e-4f ? dir : Vector3.forward, M.GlobKnockback);
                    Hits++;
                }
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_rimMesh != null) Destroy(_rimMesh);
            if (_fillMesh != null) Destroy(_fillMesh);
            if (_mat != null) Destroy(_mat);
            if (Last == this) Last = null;
        }
    }
}
