using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Stylized ponds listed in LookProfile.Ponds (no scene edit). Each is a flat, slightly lobed disc at the
    // ground height of its centre, drawn with Art/Shaders/MorionWater (Resources/MorionFeel/Water). GrassField
    // asks Covers() so no grass or flowers grow through the water. Visual only: no swimming, no collider.
    public class WaterPonds : MonoBehaviour
    {
        public static WaterPonds Instance { get; private set; }
        readonly List<GameObject> _built = new List<GameObject>();
        Material _mat;
        Scene _scene; bool _sceneSeen;
        int _builtFor = -1;
        public int PondCount => _built.Count;
        public Material Material => _mat;

        static LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("WaterPonds").AddComponent<WaterPonds>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var src = Resources.Load<Material>("MorionFeel/Water");
            if (src != null) _mat = new Material(src);
            else { var sh = Shader.Find("Morion/Water"); if (sh != null) _mat = new Material(sh); }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Clear();
            if (_mat != null) Destroy(_mat);
        }

        void Clear()
        {
            foreach (var g in _built) if (g != null) Destroy(g);
            _built.Clear();
        }

        // Rebuild when the scene changes or the pond list changes length (tuning at runtime).
        void LateUpdate()
        {
            var D = Data;
            var scene = SceneManager.GetActiveScene();
            int want = D.WaterEnabled ? D.Ponds.Count : 0;
            if (!_sceneSeen || scene != _scene || want != _builtFor)
            {
                _sceneSeen = true; _scene = scene; _builtFor = want;
                Clear();
                if (want > 0) foreach (var spec in D.Ponds) { var g = Build(spec, D); if (g != null) _built.Add(g); }
            }
            PushMaterial(D);
        }

        void PushMaterial(LookProfile D)
        {
            if (_mat == null) return;
            _mat.SetColor("_Shallow", D.WaterShallow);
            _mat.SetColor("_Mid", D.WaterMid);
            _mat.SetColor("_Deep", D.WaterDeep);
            _mat.SetColor("_Sky", D.WaterSky);
            _mat.SetFloat("_MidAt", D.WaterMidAt);
            _mat.SetFloat("_ShoreFade", D.WaterShoreFade);
            _mat.SetFloat("_Opacity", D.WaterOpacity);
            _mat.SetFloat("_RippleScale", D.WaterRippleScale);
            _mat.SetFloat("_RippleSpeed", D.WaterRippleSpeed);
            _mat.SetFloat("_RippleStrength", D.WaterRippleStrength);
            _mat.SetFloat("_Fresnel", D.WaterFresnel);
            _mat.SetFloat("_Glint", D.WaterGlint);
            _mat.SetFloat("_Sparkle", D.WaterSparkle);
            _mat.SetFloat("_FoamWidth", D.WaterFoamWidth);
            _mat.SetFloat("_WindRipple", D.WaterWindRipple);
            _mat.SetFloat("_CloudWater", D.WaterCloudShare);
        }

        // Shoreline radius of a pond in the direction of angle a (radians).
        public static float ShoreRadius(PondSpec s, float a)
        {
            float w = Mathf.Clamp01(s.Wobble);
            float n = Mathf.PerlinNoise(s.Seed * 3.17f + Mathf.Cos(a) * 1.3f + 10f, s.Seed * 1.91f + Mathf.Sin(a) * 1.3f + 10f);
            return Mathf.Max(0.5f, s.Radius * (1f + w * (n * 2f - 1f)));
        }

        // True when (x, z) is on the water of any listed pond, or within margin of its shore.
        public static bool Covers(float x, float z, float margin)
        {
            var D = Data;
            if (D == null || !D.WaterEnabled || D.Ponds == null) return false;
            foreach (var s in D.Ponds)
            {
                float dx = x - s.Center.x, dz = z - s.Center.y;
                float d2 = dx * dx + dz * dz, outer = s.Radius * (1f + Mathf.Clamp01(s.Wobble)) + margin;
                if (d2 > outer * outer) continue;
                if (Mathf.Sqrt(d2) <= ShoreRadius(s, Mathf.Atan2(dz, dx)) + margin) return true;
            }
            return false;
        }

        static readonly RaycastHit[] _hits = new RaycastHit[16];
        public static bool GroundHeight(float x, float z, out float y)
        {
            y = 0f;
            int n = Physics.RaycastNonAlloc(new Vector3(x, 500f, z), Vector3.down, _hits, 1000f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; found = true; }
            }
            return found;
        }

        public GameObject Build(PondSpec s, LookProfile D)
        {
            if (s == null || s.Radius <= 0.1f || _mat == null) return null;
            float y = GroundHeight(s.Center.x, s.Center.y, out float gy) ? gy : 0f;
            var go = new GameObject("Pond");
            go.transform.position = new Vector3(s.Center.x, y + D.WaterLift, s.Center.y);
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh(s, 72, 7);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        // Disc with rings so the gradient and the shore fade follow the lobed outline; uv.x = 0 centre .. 1 shore.
        public static Mesh BuildMesh(PondSpec s, int segments, int rings)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { Vector2.zero };
            var tris = new List<int>();
            for (int r = 1; r <= rings; r++)
            {
                float f = (float)r / rings;
                for (int k = 0; k < segments; k++)
                {
                    float a = k * Mathf.PI * 2f / segments;
                    float R = ShoreRadius(s, a) * f;
                    verts.Add(new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R));
                    uvs.Add(new Vector2(f, 0f));
                }
            }
            for (int k = 0; k < segments; k++) { int a = 1 + k, b = 1 + (k + 1) % segments; tris.Add(0); tris.Add(b); tris.Add(a); }
            for (int r = 1; r < rings; r++)
            {
                int o0 = 1 + (r - 1) * segments, o1 = 1 + r * segments;
                for (int k = 0; k < segments; k++)
                {
                    int k1 = (k + 1) % segments;
                    int a = o0 + k, b = o0 + k1, c = o1 + k, d = o1 + k1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh { name = "PondDisc" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
