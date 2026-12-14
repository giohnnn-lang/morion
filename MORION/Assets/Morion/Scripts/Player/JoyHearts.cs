using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // FX_JOYHEARTS: when the heroine is handed something good (an item at or above JoyMinRarity, from a drop, a
    // chest or a quest), a few little hearts pop out over her head one after another and float up, swaying, then
    // fade: two for a rare find and one more for each step of rarity above it. The last heart takes on some of the
    // item's rarity colour, so a legendary find reads differently from a rare one. Potions never count. Each heart
    // is a camera-facing shape with a dark outline and a white shine, in the same look as the sweat drop. Listens
    // to GameLoop.ItemGiven; changes nothing. Tunables: LookProfile.Joy*.
    public class JoyHearts : MonoBehaviour
    {
        public static JoyHearts Instance { get; private set; }

        // read-outs for the self-test
        public static int Bursts { get; private set; }
        public int Out => _live.Count;

        class Heart
        {
            public Transform T; public MeshRenderer R; public Mesh M;
            public float Age, Delay, Life, Size, Phase; public Vector3 Start;
        }
        readonly List<Heart> _live = new();
        readonly Stack<Heart> _pool = new();
        MaterialPropertyBlock _mpb;
        PlayerController _player;
        Color[] _cols;
        static Vector3[] _verts; static int[] _tris; static int _rimEnd, _bodyEnd;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("JoyHearts").AddComponent<JoyHearts>();
            GameLoop.ItemGiven -= OnItemGiven;
            GameLoop.ItemGiven += OnItemGiven;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _mpb = new MaterialPropertyBlock();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnItemGiven(ItemInstance item, string source, int result)
        {
            var self = Instance;
            if (self == null || item == null || item.Data == null || result < 0) return;   // -1: a potion
            int n = JoyCount((int)item.Data.Rarity, Look.JoyMinRarity, Look.JoyFirstHearts, Look.JoyHeartsPerStep, Look.JoyMaxHearts);
            if (n <= 0) return;
            if (self._player == null) self._player = FindAnyObjectByType<PlayerController>();
            if (self._player != null) self.Burst(self._player.transform, n, Morion.IconLibrary.RarityColor(item.Data.Rarity));
        }

        // ---- pure rules ----
        // How many hearts for an item of `rarity`: none below `min`, `first` at it, `perStep` more for each step
        // above, at most `max`.
        public static int JoyCount(int rarity, int min, int first, int perStep, int max)
        {
            if (rarity < min || first <= 0) return 0;
            return Mathf.Clamp(first + (rarity - min) * Mathf.Max(0, perStep), 0, Mathf.Max(0, max));
        }

        // A heart `t` s into a life of `life` s: size (pops in over `pop` s with an overshoot), how far it has risen
        // (eases out over the life to `rise` m), its sideways sway (m), and how visible it is (fades over the last
        // `fadeOut` s).
        public static void JoyPose(float t, float life, float pop, float fadeOut, float rise, float sway, float swayHz, float phase,
            out float scale, out float up, out float side, out float alpha)
        {
            life = Mathf.Max(0.05f, life);
            if (t < 0f || t >= life) { scale = 0f; up = 0f; side = 0f; alpha = 0f; return; }
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, pop));
            scale = p < 1f ? Mathf.Sin(p * Mathf.PI * 0.5f) * (1f + 0.3f * Mathf.Sin(p * Mathf.PI)) : 1f;
            float u = t / life;
            up = Mathf.Max(0f, rise) * (1f - (1f - u) * (1f - u));
            side = sway * Mathf.Sin(t * swayHz * Mathf.PI * 2f + phase) * Mathf.Clamp01(u * 3f);
            alpha = Mathf.Clamp01((life - t) / Mathf.Max(0.01f, fadeOut));
        }

        // Where heart `i` of `n` starts across her head (m): the slots are spread evenly over `spread`, and the
        // hearts take them from the middle outward, alternating sides, so the first one is the one nearest the middle.
        public static float JoyStartX(int i, int n, float spread)
        {
            if (n <= 1) return 0f;
            int mid = n / 2;
            int slot = Mathf.Clamp(i % 2 == 0 ? mid + i / 2 : mid - (i + 1) / 2, 0, n - 1);
            float step = Mathf.Max(0f, spread) / (n - 1);
            return -Mathf.Max(0f, spread) * 0.5f + slot * step;
        }

        // The heart outline (n points round from the top notch), about 1 unit across.
        public static Vector2[] JoyOutline(int n)
        {
            n = Mathf.Max(12, n);
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float s = Mathf.Sin(a);
                float x = 16f * s * s * s;
                float y = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a);
                pts[i] = new Vector2(x, y + 2.5f) / 34f;
            }
            return pts;
        }

        // ---- show ----
        public int Burst(Transform owner, int count, Color rarity)
        {
            var L = Look;
            if (!L.JoyEnabled || owner == null || count <= 0) return 0;
            float top = 1.4f;
            bool any = false; Bounds b = default;
            foreach (var r in owner.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) top = Mathf.Clamp(b.max.y - owner.position.y, 0.4f, 4f);
            int n = Mathf.Clamp(count, 1, 12);
            int made = 0;
            for (int i = 0; i < n; i++)
            {
                var h = _pool.Count > 0 ? _pool.Pop() : NewHeart();
                if (h == null) break;
                var col = i == n - 1 ? Color.Lerp(L.JoyColor, rarity, L.JoyRarityTint) : L.JoyColor;
                Paint(h.M, col, L);
                h.Age = 0f; h.Delay = i * Mathf.Max(0f, L.JoyStagger); h.Life = Mathf.Max(0.2f, L.JoySeconds);
                h.Size = L.JoySize * Mathf.Max(0.3f, 1f - L.JoyShrink * i);
                h.Phase = i * 1.9f;
                h.Start = new Vector3(JoyStartX(i, n, L.JoySpread), top + L.JoyStartAbove, 0f);
                h.T.gameObject.SetActive(false);
                h.T.SetParent(transform, false);
                _live.Add(h);
                _owner = owner;
                made++;
            }
            if (made > 0) Bursts++;
            return made;
        }

        Transform _owner;

        Heart NewHeart()
        {
            var mat = SweatDrop.DropMat();
            if (mat == null) return null;
            BuildShape();
            var go = new GameObject("JoyHeart");
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "JoyHeart" };
            mesh.vertices = _verts;
            mesh.colors = new Color[_verts.Length];
            mesh.uv = new Vector2[_verts.Length];
            mesh.triangles = _tris;
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return new Heart { T = go.transform, R = mr, M = mesh };
        }

        void Paint(Mesh m, Color col, LookProfile L)
        {
            int n = _verts.Length;
            if (_cols == null || _cols.Length != n) _cols = new Color[n];
            var rim = col * (1f - L.JoyRimDark); rim.a = 1f;
            for (int i = 0; i < n; i++)
            {
                if (i < _rimEnd) _cols[i] = rim;
                else if (i < _bodyEnd)
                {
                    float lum = Mathf.Lerp(0.82f, 1f, Mathf.Clamp01((_verts[i].y + 0.55f) / 1.1f));
                    var c = col * lum; c.a = 1f; _cols[i] = c;
                }
                else _cols[i] = L.JoyShine;
            }
            m.colors = _cols;
        }

        // outline, body (a little inside), shine spot: drawn in that order
        static void BuildShape()
        {
            if (_verts != null) return;
            var ring = JoyOutline(28);
            var v = new List<Vector3>(); var tr = new List<int>();
            Fan(v, tr, ring, Vector2.zero, 1f, Vector2.zero);
            _rimEnd = v.Count;
            Fan(v, tr, ring, new Vector2(0f, 0.02f), 0.8f, Vector2.zero);
            _bodyEnd = v.Count;
            var shine = new Vector2[12];
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; shine[i] = new Vector2(Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.13f); }
            Fan(v, tr, shine, Vector2.zero, 1f, new Vector2(-0.22f, 0.16f));
            _verts = v.ToArray();
            _tris = MeshSides.Both(tr);
        }

        static void Fan(List<Vector3> v, List<int> tr, Vector2[] ring, Vector2 pivot, float k, Vector2 shift)
        {
            int c0 = v.Count;
            v.Add(pivot + shift);
            for (int i = 0; i < ring.Length; i++) v.Add(pivot + (ring[i] - pivot) * k + shift);
            for (int i = 0; i < ring.Length; i++) tr.AddRange(new[] { c0, c0 + 1 + i, c0 + 1 + (i + 1) % ring.Length });
        }

        void LateUpdate()
        {
            if (_live.Count == 0) return;
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float dt = Time.deltaTime;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;
            bool lost = _owner == null || !_owner.gameObject.activeInHierarchy;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var h = _live[i];
                h.Age += dt;
                float t = h.Age - h.Delay;
                if (lost || t >= h.Life || !L.JoyEnabled) { Retire(i); continue; }
                if (t < 0f) { h.T.gameObject.SetActive(false); continue; }
                JoyPose(t, h.Life, L.JoyPopIn, L.JoyFadeOut, L.JoyRise, L.JoySway, L.JoySwayHz, h.Phase, out float s, out float rise, out float side, out float a);
                h.T.gameObject.SetActive(true);
                h.T.position = _owner.position + Vector3.up * (h.Start.y + rise) + right * (h.Start.x + side);
                h.T.rotation = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(0f, 0f, side * 120f);
                h.T.localScale = Vector3.one * h.Size * s;
                _mpb.SetColor(BaseColorId, new Color(1f, 1f, 1f, a));
                h.R.SetPropertyBlock(_mpb);
            }
        }

        void Retire(int i)
        {
            var h = _live[i];
            _live.RemoveAt(i);
            if (h.T != null) { h.T.gameObject.SetActive(false); _pool.Push(h); }
        }

        internal void ClearForTest() { while (_live.Count > 0) Retire(_live.Count - 1); }
        internal static void HookForTest(ItemInstance item, string source, int result) => OnItemGiven(item, source, result);
        internal bool HighestForTest(out Vector3 at)
        {
            at = Vector3.zero; bool any = false;
            foreach (var h in _live) if (h.T != null && h.T.gameObject.activeSelf && (!any || h.T.position.y > at.y)) { at = h.T.position; any = true; }
            return any;
        }
        internal Color FirstColourForTest() => _live.Count > 0 && _live[0].M.colors.Length > _rimEnd ? _live[0].M.colors[_rimEnd] : Color.clear;
        internal Color LastColourForTest()
        {
            if (_live.Count == 0) return Color.clear;
            var m = _live[_live.Count - 1].M;
            var cs = m.colors;
            return cs.Length > _rimEnd ? cs[_rimEnd] : Color.clear;
        }
    }
}
