using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Dense swaying grass on the painted ground, drawn with GPU instancing (Graphics.RenderMeshInstanced, no
    // GameObjects). The ground is found by its shader ("Morion/Ground"); grass grows only where a downward ray
    // lands on that ground (so never inside houses, under rocks or on steep slopes) and stays off the dirt
    // paths the ground material paints (_Path0/_Path1). Grown one grid cell at a time around the heroine,
    // cached per scene, deterministic per cell. Look: Art/Shaders/MorionGrass + Resources/MorionFeel/Grass.
    // Tunables: LookProfile (Grass*). Boots itself; no scene edit.
    public partial class GrassField : MonoBehaviour
    {
        public static GrassField Instance { get; private set; }

        class Cell
        {
            public Vector2Int Key;
            public Matrix4x4[] Tufts;
            public Matrix4x4[] Flowers = System.Array.Empty<Matrix4x4>();
            public Bounds Bounds;
        }

        partial void GrowFlowers(Vector2Int key, LookProfile D, Cell cell);
        partial void DrawFlowers(Cell cell, RenderParams rp);
        partial void PushFlowerMaterial(LookProfile D);
        partial void DestroyFlowers();

        readonly Dictionary<Vector2Int, Cell> _cells = new Dictionary<Vector2Int, Cell>();
        readonly List<Cell> _visible = new List<Cell>();
        readonly List<Vector2Int> _missing = new List<Vector2Int>();
        readonly RaycastHit[] _hits = new RaycastHit[8];
        Renderer _ground;
        Collider _groundCol;
        Material _groundMat, _mat;
        Mesh _tuft;
        int _meshKey, _genKey;
        Scene _scene;
        bool _sceneSeen;
        float _groundTop;
        Vector4 _path0, _path1;
        float _edgeNoise;

        public int DrawnTufts { get; private set; }
        public int DrawnCells { get; private set; }
        public int CachedCells => _cells.Count;
        public bool HasGround => _ground != null;
        public Vector3 Focus { get; private set; }
        // False where the device can't do GPU instancing (e.g. a batchmode run with no graphics device):
        // the grass is still grown and counted (DrawnTufts = what would be drawn) but nothing is submitted.
        public bool InstancingAvailable { get; private set; } = true;
        bool _warnedNoInstancing;

        static readonly int PlayerPosId = Shader.PropertyToID("_MorionPlayerPos");
        static readonly int FadeId = Shader.PropertyToID("_MorionGrassFade");

        LookProfile Data => LookDirector.Instance != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("GrassField").AddComponent<GrassField>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var asset = Resources.Load<Material>("MorionFeel/Grass");
            if (asset != null) _mat = new Material(asset) { name = "Grass (runtime)" };
            else
            {
                var sh = Shader.Find("Morion/Grass");
                if (sh != null) _mat = new Material(sh) { name = "Grass (runtime)" };
            }
            if (_mat != null) _mat.enableInstancing = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mat != null) Destroy(_mat);
            if (_tuft != null) Destroy(_tuft);
            DestroyFlowers();
        }

        // ---------- ground discovery ----------

        void FindGround()
        {
            _ground = null; _groundCol = null; _groundMat = null;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name != "Morion/Ground") continue;
                var col = r.GetComponent<Collider>();
                if (col == null) continue;
                _ground = r; _groundCol = col; _groundMat = m;
                break;
            }
            if (_ground == null) return;
            _groundTop = _ground.bounds.max.y;
            _path0 = _groundMat.HasProperty("_Path0") ? _groundMat.GetVector("_Path0") : Vector4.zero;
            _path1 = _groundMat.HasProperty("_Path1") ? _groundMat.GetVector("_Path1") : Vector4.zero;
            _edgeNoise = _groundMat.HasProperty("_EdgeNoise") ? _groundMat.GetFloat("_EdgeNoise") : 0f;
            if (_mat != null && _groundMat.HasProperty("_GrassTex"))
            {
                _mat.SetTexture("_GrassTex", _groundMat.GetTexture("_GrassTex"));
                if (_groundMat.HasProperty("_GrassMeters")) _mat.SetFloat("_GrassMeters", _groundMat.GetFloat("_GrassMeters"));
            }
        }

        static float BoxDistance(Vector2 p, Vector4 box)
        {
            if (box.z <= 0f || box.w <= 0f) return float.MaxValue;
            float dx = Mathf.Abs(p.x - box.x) - box.z, dz = Mathf.Abs(p.y - box.y) - box.w;
            float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(dx, dz), 0f);
        }

        // Distance (m) from a world x/z point to the nearest painted dirt path (negative inside).
        public float PathDistance(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            return Mathf.Min(BoxDistance(q, _path0), BoxDistance(q, _path1));
        }

        public float PathKeepOut => _edgeNoise + Data.GrassPathMargin;

        // ---------- tuft mesh (built in code) ----------

        void EnsureMesh(LookProfile D)
        {
            int key = D.GrassBladesPerTuft * 7919 + Mathf.RoundToInt(D.GrassBladeWidth * 1e4f) * 31
                      + Mathf.RoundToInt(D.GrassTuftSpread * 1e4f) * 17 + Mathf.RoundToInt(D.GrassBladeCurve * 1e4f);
            if (_tuft != null && key == _meshKey) return;
            _meshKey = key;
            if (_tuft != null) Destroy(_tuft);
            _tuft = BuildTuft(Mathf.Clamp(D.GrassBladesPerTuft, 1, 9), D.GrassBladeWidth, D.GrassTuftSpread, D.GrassBladeCurve);
        }

        // Blades of height 1 (instance scale sets the real height): 3 tapered segments + a pointed tip.
        // uv.y = height along the blade, which the shader uses for bend and colour.
        public static Mesh BuildTuft(int blades, float width, float spread, float curve)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            var rng = new System.Random(1234);
            float[] hs = { 0f, 0.34f, 0.68f };
            for (int b = 0; b < blades; b++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rad = blades == 1 ? 0f : spread * Mathf.Sqrt((float)rng.NextDouble());
                var root = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                var side = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                var fwd = new Vector3(-side.z, 0f, side.x);
                // lean outward from the tuft centre a little, plus the blade's own curve
                var lean = (rad > 1e-4f ? root.normalized * 0.5f : Vector3.zero) + fwd;
                float hMul = 0.75f + 0.25f * (float)rng.NextDouble();
                float wMul = 0.8f + 0.4f * (float)rng.NextDouble();
                int start = v.Count;
                foreach (float h in hs)
                {
                    float w = width * wMul * (1f - h * 0.85f) * 0.5f;
                    var c = root + Vector3.up * (h * hMul) + lean * (curve * h * h * hMul);
                    v.Add(c - side * w); v.Add(c + side * w);
                    uv.Add(new Vector2(0f, h)); uv.Add(new Vector2(1f, h));
                    n.Add(Vector3.up); n.Add(Vector3.up);
                }
                var tip = root + Vector3.up * hMul + lean * (curve * hMul);
                v.Add(tip); uv.Add(new Vector2(0.5f, 1f)); n.Add(Vector3.up);
                for (int s = 0; s < 2; s++)
                {
                    int a = start + s * 2;
                    t.Add(a); t.Add(a + 2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                }
                t.Add(start + 4); t.Add(start + 6); t.Add(start + 5);
            }
            var m = new Mesh { name = "GrassTuft" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // ---------- growing cells ----------

        Cell Grow(Vector2Int key, LookProfile D)
        {
            float size = Mathf.Max(2f, D.GrassCellSize);
            var rng = new System.Random(key.x * 73856093 ^ key.y * 19349663 ^ 0x5bd1e995);
            int want = Mathf.Clamp(Mathf.RoundToInt(D.GrassDensity * size * size), 0, 4000);
            var list = new List<Matrix4x4>(want);
            float keep = PathKeepOut;
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < want; i++)
            {
                float x = (key.x + (float)rng.NextDouble()) * size;
                float z = (key.y + (float)rng.NextDouble()) * size;
                float yaw = (float)rng.NextDouble() * 360f;
                float hRand = (float)rng.NextDouble();
                float wRand = (float)rng.NextDouble();
                var p = new Vector3(x, 0f, z);
                if (PathDistance(p) < keep) continue;
                if (WaterPonds.Covers(x, z, D.WaterGrassMargin)) continue;
                if (!GroundAt(x, z, D, out Vector3 hit)) continue;
                float h = Mathf.Lerp(D.GrassHeightMin, D.GrassHeightMax, hRand * hRand);
                float w = 0.85f + 0.3f * wRand;
                list.Add(Matrix4x4.TRS(hit, Quaternion.Euler(0f, yaw, 0f), new Vector3(w, h, w)));
                minY = Mathf.Min(minY, hit.y); maxY = Mathf.Max(maxY, hit.y);
            }
            var cell = new Cell { Key = key, Tufts = list.ToArray() };
            if (list.Count > 0)
            {
                float pad = D.GrassTuftSpread + D.GrassSwayAmp + D.GrassGustAmp + D.GrassPushStrength + 0.3f;
                var center = new Vector3((key.x + 0.5f) * size, (minY + maxY) * 0.5f + D.GrassHeightMax * 0.5f, (key.y + 0.5f) * size);
                cell.Bounds = new Bounds(center, new Vector3(size + pad * 2f, (maxY - minY) + D.GrassHeightMax + pad * 2f, size + pad * 2f));
            }
            GrowFlowers(key, D, cell);
            return cell;
        }

        bool GroundAt(float x, float z, LookProfile D, out Vector3 point)
        {
            point = default;
            var o = new Vector3(x, _groundTop + 30f, z);
            int n = Physics.RaycastNonAlloc(o, Vector3.down, _hits, 200f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool onGround = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.GetComponentInParent<Combatant>() != null) continue;   // characters don't block grass
                if (h.distance >= best) continue;
                best = h.distance;
                onGround = h.collider == _groundCol && h.normal.y >= D.GrassMinUp;
                point = h.point;
            }
            return onGround;
        }

        int GenKey(LookProfile D)
        {
            unchecked
            {
                int k = 17;
                k = k * 31 + D.GrassDensity.GetHashCode();
                k = k * 31 + D.GrassCellSize.GetHashCode();
                k = k * 31 + D.GrassHeightMin.GetHashCode();
                k = k * 31 + D.GrassHeightMax.GetHashCode();
                k = k * 31 + D.GrassPathMargin.GetHashCode();
                k = k * 31 + D.GrassMinUp.GetHashCode();
                return k;
            }
        }

        public void ClearCache() { _cells.Clear(); }

        // ---------- per frame ----------

        Vector3 FindFocus()
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null) return Vector3.zero;
            // camera with no heroine: the ground point it looks at
            var r = new Ray(cam.transform.position, cam.transform.forward);
            var plane = new Plane(Vector3.up, new Vector3(0f, _groundTop, 0f));
            return plane.Raycast(r, out float t) ? r.GetPoint(Mathf.Min(t, 60f)) : cam.transform.position;
        }

        Transform _player;
        float _playerScan;

        Vector3 FocusPoint()
        {
            _playerScan -= Time.unscaledDeltaTime;
            if (_player == null && _playerScan <= 0f)
            {
                _playerScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                    if (c.IsPlayer) { _player = c.transform; break; }
            }
            return _player != null ? _player.position : FindFocus();
        }

        void LateUpdate()
        {
            var D = Data;
            DrawnTufts = 0; DrawnCells = 0;
            var scene = SceneManager.GetActiveScene();   // compare the Scene itself (SceneHandle -> int is obsolete in 6.6)
            if (!_sceneSeen || scene != _scene)
            {
                _sceneSeen = true;
                _scene = scene;
                _cells.Clear();
                _player = null; _playerScan = 0f;
                FindGround();
            }
            if (!D.GrassEnabled || _mat == null) return;
            if (_ground == null || _groundCol == null)
            {
                // the ground may be spawned a little after load; look again now and then
                _groundRetry -= Time.unscaledDeltaTime;
                if (_groundRetry > 0f) return;
                _groundRetry = 2f;
                FindGround();
                if (_ground == null) return;
            }

            int gk = GenKey(D);
            if (gk != _genKey) { _genKey = gk; _cells.Clear(); }
            EnsureMesh(D);
            PushMaterial(D);
            PushFlowerMaterial(D);

            Vector3 focus = FocusPoint();
            Focus = focus;
            Shader.SetGlobalVector(PlayerPosId, _player != null ? new Vector4(focus.x, focus.y, focus.z, 1f) : Vector4.zero);
            Shader.SetGlobalVector(FadeId, new Vector4(focus.x, focus.z, D.GrassRadius, Mathf.Max(0.1f, D.GrassFadeWidth)));

            float size = Mathf.Max(2f, D.GrassCellSize);
            float reach = D.GrassRadius + size * 0.7072f;
            int r = Mathf.CeilToInt(D.GrassRadius / size) + 1;
            var fc = new Vector2Int(Mathf.FloorToInt(focus.x / size), Mathf.FloorToInt(focus.z / size));
            _visible.Clear(); _missing.Clear();
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    var k = new Vector2Int(fc.x + dx, fc.y + dz);
                    var c = new Vector2((k.x + 0.5f) * size - focus.x, (k.y + 0.5f) * size - focus.z);
                    if (c.magnitude > reach) continue;
                    if (_cells.TryGetValue(k, out var cell)) _visible.Add(cell);
                    else _missing.Add(k);
                }

            // grow the nearest missing cells first
            _missing.Sort((a, b) => CellDist(a, focus, size).CompareTo(CellDist(b, focus, size)));
            int grow = Mathf.Max(1, D.GrassCellsPerFrame);
            for (int i = 0; i < _missing.Count && i < grow; i++)
            {
                var cell = Grow(_missing[i], D);
                _cells[_missing[i]] = cell;
                _visible.Add(cell);
            }
            // forget cells far behind so a long walk doesn't grow the cache forever
            if (_cells.Count > 400) TrimCache(focus, size, reach * 2f);

            _visible.Sort((a, b) => CellDist(a.Key, focus, size).CompareTo(CellDist(b.Key, focus, size)));
            var rp = new RenderParams(_mat)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = 0,
                motionVectorMode = MotionVectorGenerationMode.Camera,
            };
            int budget = Mathf.Max(0, D.GrassMaxTufts);
            InstancingAvailable = InstancingAvailable && SystemInfo.supportsInstancing;
            if (!InstancingAvailable && !_warnedNoInstancing)
            {
                _warnedNoInstancing = true;
                Debug.LogWarning("[MORION] GrassField: GPU instancing not available on this device; grass is grown but not drawn.");
            }
            foreach (var cell in _visible)
            {
                if (cell.Tufts.Length == 0 && cell.Flowers.Length == 0) continue;
                if (budget <= 0) break;
                int n = Mathf.Min(cell.Tufts.Length, budget);
                rp.worldBounds = cell.Bounds;
                if (InstancingAvailable)
                {
                    try
                    {
                        for (int s = 0; s < n; s += 1023)
                            Graphics.RenderMeshInstanced(rp, _tuft, 0, cell.Tufts, Mathf.Min(1023, n - s), s);
                    }
                    catch (System.InvalidOperationException e)
                    {
                        // never spam the log every frame: stop submitting and say so once
                        InstancingAvailable = false;
                        _warnedNoInstancing = true;
                        Debug.LogWarning("[MORION] GrassField: instanced draw refused (" + e.Message + "); grass is grown but not drawn.");
                    }
                }
                budget -= n;
                DrawnTufts += n;
                DrawnCells++;
                DrawFlowers(cell, rp);
            }
        }

        float _groundRetry;

        static float CellDist(Vector2Int k, Vector3 focus, float size)
        {
            float x = (k.x + 0.5f) * size - focus.x, z = (k.y + 0.5f) * size - focus.z;
            return x * x + z * z;
        }

        readonly List<Vector2Int> _drop = new List<Vector2Int>();

        void TrimCache(Vector3 focus, float size, float keep)
        {
            _drop.Clear();
            foreach (var kv in _cells) if (Mathf.Sqrt(CellDist(kv.Key, focus, size)) > keep) _drop.Add(kv.Key);
            foreach (var k in _drop) _cells.Remove(k);
        }

        void PushMaterial(LookProfile D)
        {
            float autumn = LookDirector.Instance != null ? LookDirector.Instance.AutumnWeight : 0f;
            _mat.SetColor("_GroundTint", LookDirector.SeasonLerp(D.GrassGroundTint, D.AutumnGrassTint, autumn));
            _mat.SetColor("_TipColor", LookDirector.SeasonLerp(D.GrassTipColor, D.AutumnGrassTip, autumn));
            _mat.SetFloat("_TipBlend", D.GrassTipBlend);
            _mat.SetFloat("_BaseShade", D.GrassBaseShade);
            _mat.SetFloat("_TipShade", D.GrassTipShade);
            _mat.SetFloat("_HueJitter", D.GrassHueJitter);
            _mat.SetFloat("_SwayAmp", D.GrassSwayAmp);
            _mat.SetFloat("_SwaySpeed", D.GrassSwaySpeed);
            _mat.SetFloat("_GustAmp", D.GrassGustAmp);
            _mat.SetFloat("_PushRadius", D.GrassPushRadius);
            _mat.SetFloat("_PushStrength", D.GrassPushStrength);
            _mat.SetFloat("_Wrap", D.GrassWrap);
            _mat.SetFloat("_ShadowStrength", D.GrassShadowStrength);
            _mat.SetFloat("_Ambient", D.GrassAmbient);
        }

        // ---------- test access ----------

        // Every cached tuft position (tests).
        public IEnumerable<Vector3> AllTufts()
        {
            foreach (var c in _cells.Values)
                foreach (var m in c.Tufts) yield return m.GetColumn(3);
        }

        public bool IsGroundCollider(Collider c) => c != null && c == _groundCol;
        public Color MaterialTipColor => _mat != null ? _mat.GetColor("_TipColor") : Color.clear;
    }
}
