using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Dappled sunlight under trees. Finds the trees (TreeHD_*), works out where each crown's shade falls on the
    // ground for the current sun direction, and hands the nearest ones to the ground and grass shaders
    // (Art/Shaders/MorionDapple.hlsl), which let shimmering spots of sun through inside the real shadow.
    // Tunables: LookProfile (Dapple*). Boots itself; no scene edit.
    public class CanopyDapple : MonoBehaviour
    {
        public static CanopyDapple Instance { get; private set; }
        public const int MaxCanopies = 24;

        struct Tree { public Transform T; public Vector3 Crown; public float GroundY, HalfWidth; }

        readonly List<Tree> _trees = new List<Tree>();
        readonly List<(float d, Vector4 v)> _near = new List<(float, Vector4)>();
        readonly Vector4[] _packed = new Vector4[MaxCanopies];
        Scene _scene;
        bool _sceneSeen;
        Light _sun;
        Transform _player;
        float _rescan;

        public int TreeCount => _trees.Count;
        public Light Sun => _sun;

        // Crowns of the trees within maxDist (XZ) of focus, nearest first (light shafts use these).
        public void CrownsNear(Vector3 focus, float maxDist, List<(Vector3 crown, float halfWidth, float groundY, int id)> into)
        {
            into.Clear();
            for (int i = 0; i < _trees.Count; i++)
            {
                var tr = _trees[i];
                if (tr.T == null || !tr.T.gameObject.activeInHierarchy) continue;
                float d = new Vector2(tr.Crown.x - focus.x, tr.Crown.z - focus.z).magnitude;
                if (d <= maxDist) into.Add((tr.Crown, tr.HalfWidth, tr.GroundY, i));
            }
            into.Sort((a, b) => (new Vector2(a.crown.x - focus.x, a.crown.z - focus.z).sqrMagnitude)
                .CompareTo(new Vector2(b.crown.x - focus.x, b.crown.z - focus.z).sqrMagnitude));
        }
        public int ActiveCount { get; private set; }

        static readonly int CanopyId = Shader.PropertyToID("_MorionCanopy");
        static readonly int CountId = Shader.PropertyToID("_MorionCanopyCount");
        static readonly int DappleId = Shader.PropertyToID("_MorionDapple");
        static readonly int WindId = Shader.PropertyToID("_MorionDappleWind");

        LookProfile Data => LookDirector.Instance != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("CanopyDapple").AddComponent<CanopyDapple>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Shader.SetGlobalVectorArray(CanopyId, _packed);   // fixes the array size once
            Shader.SetGlobalFloat(CountId, 0f);
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            Shader.SetGlobalFloat(CountId, 0f);
        }

        public void ScanNow()
        {
            _trees.Clear();
            var D = Data;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("TreeHD_")) continue;
                AddTree(t, D);
            }
        }

        // Also used by the self-test with a throw-away tree.
        public void AddTree(Transform t, LookProfile D)
        {
            bool any = false; Bounds b = default;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return;
            float crownY = Mathf.Lerp(b.min.y, b.max.y, D.DappleCrownHeight);
            _trees.Add(new Tree { T = t, Crown = new Vector3(b.center.x, crownY, b.center.z), GroundY = b.min.y, HalfWidth = Mathf.Max(b.extents.x, b.extents.z) });
        }

        public void RemoveTree(Transform t) { _trees.RemoveAll(x => x.T == t); }

        Light FindSun()
        {
            if (RenderSettings.sun != null && RenderSettings.sun.isActiveAndEnabled) return RenderSettings.sun;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.isActiveAndEnabled) return l;
            return null;
        }

        // Where a crown's shade lands on the ground plane at groundY for light travelling along lightDir.
        public static bool ShadeCenter(Vector3 crown, float groundY, Vector3 lightDir, out Vector3 center)
        {
            center = crown;
            if (lightDir.y > -0.05f) return false;   // sun at or below the horizon
            float t = (crown.y - groundY) / -lightDir.y;
            center = crown + lightDir * t;
            return true;
        }

        void LateUpdate()
        {
            var D = Data;
            var scene = SceneManager.GetActiveScene();   // compare the Scene itself (SceneHandle -> int is obsolete in 6.6)
            if (!_sceneSeen || scene != _scene)
            {
                _sceneSeen = true;
                _scene = scene;
                _player = null; _sun = null;
                ScanNow();
            }
            _rescan -= Time.unscaledDeltaTime;
            if (_rescan <= 0f)
            {
                _rescan = 2f;
                if (_sun == null || !_sun.isActiveAndEnabled) _sun = FindSun();
                if (_player == null)
                    foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }

            ActiveCount = 0;
            if (!D.DappleEnabled || _sun == null || _trees.Count == 0) { Shader.SetGlobalFloat(CountId, 0f); return; }

            Vector3 L = _sun.transform.forward;
            Vector3 focus = _player != null ? _player.position : (UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform.position : Vector3.zero);
            float stretch = 1f / Mathf.Sqrt(Mathf.Max(0.35f, -L.y));
            _near.Clear();
            foreach (var tr in _trees)
            {
                if (tr.T == null || !tr.T.gameObject.activeInHierarchy) continue;
                if (!ShadeCenter(tr.Crown, tr.GroundY, L, out var c)) continue;
                float d = new Vector2(c.x - focus.x, c.z - focus.z).magnitude;
                if (d > D.DappleMaxDistance) continue;
                _near.Add((d, new Vector4(c.x, c.z, tr.HalfWidth * D.DappleRadiusMul * stretch, 1f)));
            }
            _near.Sort((a, b) => a.d.CompareTo(b.d));
            int n = Mathf.Min(MaxCanopies, _near.Count);
            for (int i = 0; i < MaxCanopies; i++) _packed[i] = i < n ? _near[i].v : Vector4.zero;
            ActiveCount = n;
            Shader.SetGlobalVectorArray(CanopyId, _packed);
            Shader.SetGlobalFloat(CountId, n);
            Shader.SetGlobalVector(DappleId, new Vector4(1f / Mathf.Max(0.05f, D.DappleSpotSize), D.DappleThreshold, D.DappleSoftness, D.DappleStrength));
            Shader.SetGlobalVector(WindId, new Vector4(D.DappleShimmerSpeed, D.DappleWobble, 0f, 0f));
        }

        public Vector4 PackedAt(int i) => i >= 0 && i < MaxCanopies ? _packed[i] : Vector4.zero;
    }
}
