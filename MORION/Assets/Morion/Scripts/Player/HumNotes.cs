using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // FX_HUMNOTES: left standing about long enough that she taps her toe (HeroineMotion foot tap), she hums along:
    // every couple of taps a little music note pops in beside her head, floats up and outward, swaying and rocking
    // gently, and fades. Notes take turns left and right and cycle through soft pastel fills with a dark outline and
    // a shine on the note head; every few notes it is a beamed pair instead of a single note. When she walks off the
    // tapping fades and no new notes come; the ones in the air finish their float. Notes face the camera and follow
    // her. Watches HeroineMotion.FootTaps / FootTapWeight; changes nothing there. Tunables: LookProfile.Hum*.
    public class HumNotes : MonoBehaviour
    {
        public static HumNotes Instance { get; private set; }

        // read-outs for the self-test
        public int Spawned { get; private set; }
        public int Out => _live.Count;

        class Note
        {
            public Transform Owner, T;
            public MeshFilter F;
            public MeshRenderer R;
            public float Age, Life, Height, Side, Dir, Phase, Size;
        }
        readonly List<Note> _live = new();
        readonly Stack<Note> _pool = new();
        readonly Dictionary<int, Mesh> _meshes = new();
        MaterialPropertyBlock _mpb;
        PlayerController _player;
        HeroineMotion _motion;
        int _lastAt = int.MinValue, _count;
        float _look;
        [System.NonSerialized] internal bool WatchOffForTest;   // self-tests: don't hum on her own meanwhile
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("HumNotes").AddComponent<HumNotes>();
            else Instance.ClearForTest();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mpb = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in _meshes.Values) if (m != null) Destroy(m);
        }

        // ---- pure rules ----
        // A new note is due once `every` taps have gone by since the last one (taps counted by the motion).
        public static bool HumDue(int taps, int lastAt, int every) => every > 0 && taps - lastAt >= every;

        // Whether note number `n` (from 0) is a beamed pair: every `beamEvery`-th one, 0 = never.
        public static bool HumBeamed(int n, int beamEvery) => beamEvery > 0 && n >= 0 && n % beamEvery == beamEvery - 1;

        // Which side note `n` comes out on: +1 right, -1 left (always right when not alternating).
        public static float HumSideOf(int n, bool alternate) => alternate && (n & 1) == 1 ? -1f : 1f;

        // A note `t` s into a life of `life` s: size (pops in over `pop` s with a small overshoot), how far it has
        // risen (eases out to `rise` m), how far out it has gone (m, drifting outward to `drift` with a sway of
        // `sway` m at `swayHz`), how it rocks (-1..1, with the sway) and how visible it is (fades over the last
        // `fadeOut` s).
        public static void HumPose(float t, float life, float pop, float fadeOut, float rise, float drift, float sway, float swayHz, float phase,
            out float scale, out float up, out float side, out float rock, out float alpha)
        {
            life = Mathf.Max(0.05f, life);
            if (t < 0f || t >= life) { scale = 0f; up = 0f; side = 0f; rock = 0f; alpha = 0f; return; }
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, pop));
            scale = p < 1f ? Mathf.Sin(p * Mathf.PI * 0.5f) * (1f + 0.28f * Mathf.Sin(p * Mathf.PI)) : 1f;
            float u = t / life;
            up = Mathf.Max(0f, rise) * (1f - (1f - u) * (1f - u));
            rock = Mathf.Sin(t * Mathf.Max(0f, swayHz) * Mathf.PI * 2f + phase);
            side = Mathf.Max(0f, drift) * Mathf.SmoothStep(0f, 1f, u) + Mathf.Max(0f, sway) * rock * Mathf.Clamp01(u * 3f);
            alpha = Mathf.Clamp01((life - t) / Mathf.Max(0.01f, fadeOut));
        }

        // ---- watch her ----
        void Update()
        {
            var L = Look;
            if (!L.HumEnabled) { if (_live.Count > 0) ClearForTest(); return; }
            _look -= Time.unscaledDeltaTime;
            if (_motion == null && _look <= 0f)
            {
                _look = 1f;
                _player = FindAnyObjectByType<PlayerController>();
                _motion = _player != null ? _player.GetComponent<HeroineMotion>() : null;
                if (_motion != null) _lastAt = _motion.FootTaps;
            }
            if (_motion == null || !_motion.isActiveAndEnabled || WatchOffForTest) return;
            int taps = _motion.FootTaps;
            if (taps < _lastAt) _lastAt = taps;
            if (_motion.FootTapWeight < L.HumMinWeight) { _lastAt = taps; return; }   // not tapping (yet): start counting afresh
            if (HumDue(taps, _lastAt, L.HumEveryTaps)) { _lastAt = taps; Show(_motion.transform); }
        }

        // ---- show ----
        public bool Show(Transform owner)
        {
            var L = Look;
            if (!L.HumEnabled || owner == null || _live.Count >= Mathf.Max(1, L.HumMax)) return false;
            int n = _count++;
            int palette = L.HumColours != null && L.HumColours.Length > 0 ? n % L.HumColours.Length : 0;
            bool beamed = HumBeamed(n, L.HumBeamEvery);
            var mesh = NoteMesh(beamed, palette);
            var mat = SweatDrop.DropMat();
            if (mesh == null || mat == null) return false;
            var note = _pool.Count > 0 ? _pool.Pop() : NewNote(mat);
            note.F.sharedMesh = mesh;
            note.Owner = owner; note.Age = 0f; note.Life = Mathf.Max(0.2f, L.HumSeconds);
            note.Height = SpeechBubble.HeadHeight(owner) * L.HumHeight + L.HumHeightAdd;
            note.Dir = HumSideOf(n, L.HumAlternate);
            note.Side = Mathf.Max(0f, L.HumSideStart);
            note.Phase = Random.Range(0f, Mathf.PI * 2f);
            note.Size = Mathf.Max(0.02f, L.HumSize) * (beamed ? 1.1f : 1f);
            note.T.gameObject.SetActive(false);
            _live.Add(note);
            Spawned++;
            return true;
        }

        Note NewNote(Material mat)
        {
            var go = new GameObject("HumNote");
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.SetActive(false);
            return new Note { T = go.transform, F = f, R = mr };
        }

        void LateUpdate()
        {
            if (_live.Count == 0) return;
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float dt = Time.deltaTime;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var d = _live[i];
                d.Age += dt;
                if (d.Owner == null || !d.Owner.gameObject.activeInHierarchy || d.Age >= d.Life) { Retire(i); continue; }
                HumPose(d.Age, d.Life, L.HumPopIn, L.HumFadeOut, L.HumRise, L.HumDrift, L.HumSway, L.HumSwayHz, d.Phase,
                    out float s, out float up, out float side, out float rock, out float a);
                d.T.gameObject.SetActive(true);
                d.T.position = d.Owner.position + Vector3.up * (d.Height + up) + right * (d.Dir * (d.Side + side));
                d.T.rotation = Quaternion.LookRotation(fwd, camUp) * Quaternion.Euler(0f, 0f, -d.Dir * L.HumTiltDeg * rock);
                float k = d.Size * s;
                d.T.localScale = new Vector3(k, k, k);
                _mpb.SetColor(BaseColorId, new Color(1f, 1f, 1f, a));
                d.R.SetPropertyBlock(_mpb);
            }
        }

        void Retire(int i)
        {
            var d = _live[i];
            _live.RemoveAt(i);
            d.Owner = null;
            if (d.T != null) { d.T.gameObject.SetActive(false); _pool.Push(d); }
        }

        // ---- the note's look ----
        // Built about 1 unit tall, centred, as outline parts first and fills after (each part draws both windings
        // straight away, so the order holds whatever the culling). One mesh per kind and fill colour.
        Mesh NoteMesh(bool beamed, int palette)
        {
            int key = palette * 2 + (beamed ? 1 : 0);
            if (_meshes.TryGetValue(key, out var m) && m != null) return m;
            var L = Look;
            Color fill = L.HumColours != null && L.HumColours.Length > 0 ? L.HumColours[Mathf.Clamp(palette, 0, L.HumColours.Length - 1)] : Color.white;
            m = BuildNote(beamed, fill, L.HumRim, L.HumShine, Mathf.Max(0f, L.HumOutline));
            _meshes[key] = m;
            return m;
        }

        internal static Mesh BuildNote(bool beamed, Color fill, Color rim, Color shine, float o)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            Vector2 shift = beamed ? new Vector2(-0.45f, -0.5f) : new Vector2(-0.24f, -0.45f);
            Vector2 h1 = new Vector2(0f, 0f), h2 = new Vector2(0.62f, 0.1f);
            const float rx = 0.26f, ry = 0.19f, tilt = 22f;
            const float stemW = 0.075f;
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? o : 0f;
                Color col = pass == 0 ? rim : fill;
                Ellipse(v, c, tr, h1 + shift, rx + e, ry + e, tilt, col);
                Rect(v, c, tr, new Vector2(rx - stemW + 0.005f, 0.04f) + shift - new Vector2(e, e), new Vector2(rx + 0.005f, 0.94f) + shift + new Vector2(e, e), col);
                if (!beamed)
                {
                    var flag = new[] { new Vector2(rx, 0.94f), new Vector2(0.36f, 0.83f), new Vector2(0.45f, 0.7f), new Vector2(0.46f, 0.56f), new Vector2(0.4f, 0.45f) };
                    var hw = new[] { 0.055f, 0.05f, 0.042f, 0.032f, 0.02f };
                    for (int i = 0; i < flag.Length; i++) flag[i] += shift;
                    for (int i = 0; i < hw.Length; i++) hw[i] += e;
                    Strip(v, c, tr, flag, hw, col);
                }
                else
                {
                    Ellipse(v, c, tr, h2 + shift, rx + e, ry + e, tilt, col);
                    float x2 = h2.x + rx + 0.005f;
                    Rect(v, c, tr, new Vector2(x2 - stemW, 0.14f) + shift - new Vector2(e, e), new Vector2(x2, 1.04f) + shift + new Vector2(e, e), col);
                    // the beam: a slanted bar across the stem tops
                    Vector2 a = new Vector2(rx - stemW + 0.005f - e, 0.94f + e), b = new Vector2(x2 + e, 1.04f + e);
                    float th = 0.13f + 2f * e;
                    Quad(v, c, tr, a + shift, b + shift, b + shift - new Vector2(0f, th), a + shift - new Vector2(0f, th), col);
                }
            }
            Ellipse(v, c, tr, h1 + shift + new Vector2(-0.09f, 0.06f), 0.07f, 0.04f, tilt, shine);
            if (beamed) Ellipse(v, c, tr, h2 + shift + new Vector2(-0.09f, 0.06f), 0.07f, 0.04f, tilt, shine);
            var mesh = new Mesh { name = beamed ? "HumNotePair" : "HumNote" };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(tr, 0);
            mesh.uv = new Vector2[v.Count];
            mesh.RecalculateBounds();
            return mesh;
        }

        // Adds triangle (a,b,c) in both windings at once.
        static void Tri2(List<int> tr, int a, int b, int c) { tr.Add(a); tr.Add(b); tr.Add(c); tr.Add(a); tr.Add(c); tr.Add(b); }

        static void Ellipse(List<Vector3> v, List<Color> c, List<int> tr, Vector2 at, float rx, float ry, float tiltDeg, Color col)
        {
            const int n = 18;
            int c0 = v.Count;
            v.Add(at); c.Add(col);
            float tr0 = tiltDeg * Mathf.Deg2Rad, cs = Mathf.Cos(tr0), sn = Mathf.Sin(tr0);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * rx, y = Mathf.Sin(a) * ry;
                v.Add(at + new Vector2(x * cs - y * sn, x * sn + y * cs)); c.Add(col);
            }
            for (int i = 0; i < n; i++) Tri2(tr, c0, c0 + 1 + i, c0 + 1 + (i + 1) % n);
        }

        static void Rect(List<Vector3> v, List<Color> c, List<int> tr, Vector2 min, Vector2 max, Color col)
            => Quad(v, c, tr, new Vector2(min.x, max.y), max, new Vector2(max.x, min.y), min, col);

        static void Quad(List<Vector3> v, List<Color> c, List<int> tr, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color col)
        {
            int c0 = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            c.Add(col); c.Add(col); c.Add(col); c.Add(col);
            Tri2(tr, c0, c0 + 1, c0 + 2); Tri2(tr, c0, c0 + 2, c0 + 3);
        }

        // A ribbon along `pts` with half widths `hw` (the note's flag).
        static void Strip(List<Vector3> v, List<Color> c, List<int> tr, Vector2[] pts, float[] hw, Color col)
        {
            int c0 = v.Count, n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = i == 0 ? pts[1] - pts[0] : i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1];
                dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.down;
                var nrm = new Vector2(-dir.y, dir.x);
                v.Add(pts[i] + nrm * hw[i]); v.Add(pts[i] - nrm * hw[i]);
                c.Add(col); c.Add(col);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = c0 + i * 2;
                Tri2(tr, a, a + 1, a + 3); Tri2(tr, a, a + 3, a + 2);
            }
        }

        internal void ClearForTest()
        {
            while (_live.Count > 0) Retire(_live.Count - 1);
            if (_motion != null) _lastAt = _motion.FootTaps;
        }
        internal bool ActiveNoteForTest(out Vector3 at, out float alpha, out string mesh)
        {
            foreach (var d in _live)
                if (d.T != null && d.T.gameObject.activeSelf)
                {
                    at = d.T.position; mesh = d.F.sharedMesh != null ? d.F.sharedMesh.name : "";
                    d.R.GetPropertyBlock(_mpb);
                    alpha = _mpb.GetColor(BaseColorId).a;
                    return true;
                }
            at = Vector3.zero; alpha = 0f; mesh = "";
            return false;
        }
        internal float DirForTest(int i) => i >= 0 && i < _live.Count ? _live[i].Dir : 0f;
        internal void ResetCountForTest() { _count = 0; }
    }
}
