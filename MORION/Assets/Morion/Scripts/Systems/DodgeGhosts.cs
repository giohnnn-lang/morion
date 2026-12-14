using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // Afterimages. While the heroine dodges (Space) or dashes (dash strike), every GhostEvery seconds her current
    // pose is copied: each skinned part is baked into a pooled mesh, each rigid part (weapon, charms) keeps its
    // shared mesh, and the copy is drawn with the additive rim shader (Morion/Ghost) where she stood. Copies fade
    // out over GhostLife while drifting up a little, so the move leaves a short glowing trail that never hides
    // anything behind it. No GameObjects are created per copy; everything is drawn with RenderMesh.
    public class DodgeGhosts : MonoBehaviour
    {
        public static DodgeGhosts Instance { get; private set; }

        class Part { public Mesh Mesh; public bool Baked; public int Subs; public Matrix4x4 M; }
        class Ghost { public readonly List<Part> Parts = new(); public float Born; public Vector3 Pivot; }

        readonly List<Ghost> _ghosts = new();
        readonly Stack<Mesh> _meshPool = new();
        readonly Stack<Part> _partPool = new();
        readonly Stack<Ghost> _ghostPool = new();
        readonly List<SkinnedMeshRenderer> _skins = new();
        readonly List<MeshRenderer> _rigid = new();
        MaterialPropertyBlock _mpb;
        Material _mat;
        PlayerController _player;
        SkillCaster _caster;
        float _rescanAt, _nextSnap, _now;
        bool _wasMoving;

        public int Made { get; private set; }
        public int Alive => _ghosts.Count;
        public int LastParts { get; private set; }
        public int MeshesPooled => _meshPool.Count;
        public bool HasMaterial => _mat != null;
        public float AlphaOf(int i) => i >= 0 && i < _ghosts.Count ? AlphaAt(_now - _ghosts[i].Born) : 0f;
        public Vector3 PivotOf(int i) => i >= 0 && i < _ghosts.Count ? _ghosts[i].Pivot : Vector3.zero;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("DodgeGhosts").AddComponent<DodgeGhosts>();
            else Instance.OnSceneStart();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mpb = new MaterialPropertyBlock();
            var asset = Resources.Load<Material>("MorionFeel/Ghost");
            if (asset != null) _mat = new Material(asset);
            else { var sh = Shader.Find("Morion/Ghost"); if (sh != null) _mat = new Material(sh); }
            OnSceneStart();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ClearForTest();
            while (_meshPool.Count > 0) Destroy(_meshPool.Pop());
            if (_mat != null) Destroy(_mat);
        }

        void OnSceneStart()
        {
            ClearForTest();
            _player = null; _caster = null; _rescanAt = 0f; _wasMoving = false;
        }

        float AlphaAt(float age)
        {
            var L = Look;
            float k = Mathf.Clamp01(age / Mathf.Max(0.02f, L.GhostLife));
            return L.GhostStartAlpha * Mathf.Pow(1f - k, Mathf.Max(0.1f, L.GhostFadePower));
        }

        bool Moving()
        {
            if (_player == null) return false;
            if (_player.IsDodging) return true;
            if (_player.IsAirDashing) return true;   // R1 air dash leaves the same glowing trail
            return Look.GhostOnDash && _caster != null && _caster.Dashing;
        }

        void Update()
        {
            _now = Time.time;
            var L = Look;
            if (_player == null && Time.unscaledTime >= _rescanAt)
            {
                _rescanAt = Time.unscaledTime + 1f;
                _player = FindAnyObjectByType<PlayerController>();
                _caster = _player != null ? _player.GetComponent<SkillCaster>() : null;
                if (_player != null) Rescan();
            }

            // retire faded copies (oldest first)
            float life = Mathf.Max(0.02f, L.GhostLife);
            for (int i = _ghosts.Count - 1; i >= 0; i--)
                if (_now - _ghosts[i].Born >= life) Retire(i);

            bool moving = L.GhostEnabled && Moving();
            if (moving)
            {
                if (!_wasMoving) { _nextSnap = _now; Rescan(); }   // first copy on the move's first frame; pick up newly worn gear
                if (_now >= _nextSnap)
                {
                    Snap();
                    _nextSnap = _now + Mathf.Max(0.01f, L.GhostEvery);
                }
            }
            _wasMoving = moving;

            Draw();
        }

        void Rescan()
        {
            _skins.Clear(); _rigid.Clear();
            if (_player == null) return;
            _player.GetComponentsInChildren(true, _skins);
            _player.GetComponentsInChildren(true, _rigid);
        }

        static bool Transparent(Renderer r)
        {
            var m = r.sharedMaterial;
            return m != null && m.renderQueue >= 2900;
        }

        // Copy her current pose into a new afterimage. Public so tests (and other moves) can ask for one.
        public void Snap()
        {
            if (_player == null || _mat == null) return;
            var L = Look;
            if (_skins.Count == 0 && _rigid.Count == 0) Rescan();
            while (_ghosts.Count >= Mathf.Max(1, L.GhostMax)) Retire(0);

            var g = _ghostPool.Count > 0 ? _ghostPool.Pop() : new Ghost();
            g.Born = _now; g.Pivot = _player.transform.position;
            for (int i = 0; i < _skins.Count; i++)
            {
                var s = _skins[i];
                if (s == null || !s.enabled || !s.gameObject.activeInHierarchy || s.sharedMesh == null) continue;
                if (L.GhostSkipTransparent && Transparent(s)) continue;
                var mesh = _meshPool.Count > 0 ? _meshPool.Pop() : new Mesh { name = "Ghost" };
                s.BakeMesh(mesh, true);   // baked with the bone pose and the renderer's scale
                var t = s.transform;
                var p = NewPart();
                p.Mesh = mesh; p.Baked = true; p.Subs = mesh.subMeshCount;
                p.M = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                g.Parts.Add(p);
            }
            for (int i = 0; i < _rigid.Count; i++)
            {
                var r = _rigid[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (L.GhostSkipTransparent && Transparent(r)) continue;
                var f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                var p = NewPart();
                p.Mesh = f.sharedMesh; p.Baked = false; p.Subs = f.sharedMesh.subMeshCount;
                p.M = r.transform.localToWorldMatrix;
                g.Parts.Add(p);
            }
            LastParts = g.Parts.Count;
            if (g.Parts.Count == 0) { _ghostPool.Push(g); return; }
            _ghosts.Add(g);
            Made++;
        }

        Part NewPart() => _partPool.Count > 0 ? _partPool.Pop() : new Part();

        void Retire(int i)
        {
            var g = _ghosts[i];
            _ghosts.RemoveAt(i);
            foreach (var p in g.Parts)
            {
                if (p.Baked && p.Mesh != null) { p.Mesh.Clear(); _meshPool.Push(p.Mesh); }
                p.Mesh = null;
                _partPool.Push(p);
            }
            g.Parts.Clear();
            _ghostPool.Push(g);
        }

        void Draw()
        {
            if (_mat == null || _ghosts.Count == 0) return;
            var L = Look;
            _mat.SetFloat("_Intensity", L.GhostIntensity);
            _mat.SetFloat("_RimPower", L.GhostRimPower);
            _mat.SetFloat("_Fill", L.GhostFill);
            float life = Mathf.Max(0.02f, L.GhostLife);
            for (int gi = 0; gi < _ghosts.Count; gi++)
            {
                var g = _ghosts[gi];
                float age = _now - g.Born;
                float a = AlphaAt(age);
                if (a <= 0.002f) continue;
                float k = Mathf.Clamp01(age / life);
                // drift up and swell a little about her feet
                var shift = Matrix4x4.Translate(g.Pivot + Vector3.up * (L.GhostRise * age))
                          * Matrix4x4.Scale(Vector3.one * (1f + L.GhostGrow * k))
                          * Matrix4x4.Translate(-g.Pivot);
                var c = L.GhostColor; c.a = a;
                _mpb.SetColor("_BaseColor", c);
                var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = _mpb };
                foreach (var p in g.Parts)
                {
                    if (p.Mesh == null) continue;
                    var m = shift * p.M;
                    for (int s = 0; s < p.Subs; s++) Graphics.RenderMesh(rp, p.Mesh, s, m);
                }
            }
        }

        // ---- test helpers ----
        internal void ClearForTest()
        {
            for (int i = _ghosts.Count - 1; i >= 0; i--) Retire(i);
        }

        internal void RescanForTest()
        {
            _player = FindAnyObjectByType<PlayerController>();
            _caster = _player != null ? _player.GetComponent<SkillCaster>() : null;
            Rescan();
        }

        internal void ResetCountsForTest() { Made = 0; LastParts = 0; }
    }
}
