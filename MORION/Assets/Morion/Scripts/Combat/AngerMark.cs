using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // FX_ANGERMARK: the red cross-shaped "vein" that SD characters get when they are cross. Four short curled red
    // strokes with a dark outline pop in beside a creature's head (on the other side from a sweat drop), throb a few
    // times, then shrink and fade. A creature gets one when the heroine dodges its bite and it overreaches, and the
    // boss gets a big one the moment it flies into its rage. It faces the camera and follows the creature; the same
    // creature gets no new one for a little while. Watches each enabled creature's own counters (MonsterAI.Whiffs,
    // MonsterAI.Enrages); changes nothing on them. Tunables: LookProfile.Anger*.
    public class AngerMark : MonoBehaviour
    {
        public static AngerMark Instance { get; private set; }

        // read-outs for the self-test
        public static int Shown { get; private set; }
        public int Out => _live.Count;

        class Mark
        {
            public Transform Owner, T;
            public MeshRenderer R;
            public float Age, Size, Height, Side, Life;
        }
        readonly List<Mark> _live = new();
        readonly Stack<Mark> _pool = new();
        readonly Dictionary<Transform, float> _last = new();
        readonly Dictionary<MonsterAI, Vector2Int> _seen = new();   // x: whiffs, y: enrages last looked at
        readonly List<MonsterAI> _gone = new();
        MaterialPropertyBlock _mpb;
        static Mesh _mesh;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("AngerMark").AddComponent<AngerMark>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _mpb = new MaterialPropertyBlock();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // The mark `t` s into a life of `life` s: its size (pops in over `pop` s with an overshoot, then throbs
        // `hz` times a second, each throb swelling it by `throb`, and shrinks a little as it fades) and how visible
        // it is (fades over the last `fadeOut` s).
        public static void AngerPose(float t, float life, float pop, float fadeOut, float hz, float throb, out float scale, out float alpha)
        {
            life = Mathf.Max(0.05f, life);
            if (t < 0f || t >= life) { scale = 0f; alpha = 0f; return; }
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, pop));
            float s = p < 1f ? Mathf.Sin(p * Mathf.PI * 0.5f) * (1f + 0.3f * Mathf.Sin(p * Mathf.PI)) : 1f;
            if (t > pop)
            {
                float w = Mathf.Max(0f, Mathf.Sin((t - pop) * Mathf.Max(0f, hz) * Mathf.PI * 2f));
                s *= 1f + Mathf.Max(0f, throb) * w * w;
            }
            alpha = Mathf.Clamp01((life - t) / Mathf.Max(0.01f, fadeOut));
            scale = s * Mathf.Lerp(0.6f, 1f, alpha);
        }

        // Whether a creature that had `before` of something now has `now` of it: one or more new since last look.
        public static bool AngerNew(int before, int now) => now > before;

        public static bool AngerReady(float now, float last, float cooldown) => last < 0f || now - last >= Mathf.Max(0f, cooldown);

        // One of the four strokes: a curl of radius `r` round the corner point `corner`, facing the middle, spanning
        // `curl` degrees, as points along its middle line (n of them) with the stroke's width at each (thinner ends).
        public static void AngerStrokeLine(Vector2 corner, float r, float curl, int n, out Vector2[] mid, out float[] widthShare)
        {
            n = Mathf.Max(3, n);
            mid = new Vector2[n]; widthShare = new float[n];
            float face = Mathf.Atan2(-corner.y, -corner.x);   // toward the middle
            float half = Mathf.Clamp(curl, 10f, 170f) * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float a = face - half + 2f * half * u;
                mid[i] = corner + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                widthShare[i] = Mathf.Lerp(0.55f, 1f, Mathf.Sin(u * Mathf.PI));
            }
        }

        // ---- show ----
        public bool Show(Transform owner, float sizeMul)
        {
            var L = Look;
            if (!L.AngerEnabled || owner == null) return false;
            float now = Time.time;
            if (!AngerReady(now, _last.TryGetValue(owner, out var last) ? last : -1f, L.AngerCooldown)) return false;
            if (_live.Count >= Mathf.Max(1, L.AngerMaxOut)) return false;
            var m = _pool.Count > 0 ? _pool.Pop() : NewMark();
            if (m == null) return false;
            _last[owner] = now;
            BodySize(owner, out float top, out float halfW);
            m.Owner = owner; m.Age = 0f; m.Life = Mathf.Max(0.2f, L.AngerSeconds);
            m.Size = Mathf.Clamp(top * L.AngerShare, L.AngerSize, Mathf.Max(L.AngerSize, L.AngerMax)) * Mathf.Max(0.1f, sizeMul);
            m.Height = top * L.AngerHeight;
            m.Side = halfW * L.AngerSide + L.AngerSideAdd + m.Size * 0.3f;
            m.T.gameObject.SetActive(false);
            _live.Add(m);
            Shown++;
            return true;
        }

        static void BodySize(Transform owner, out float top, out float halfW)
        {
            bool any = false; Bounds b = default;
            foreach (var r in owner.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            top = any ? Mathf.Clamp(b.max.y - owner.position.y, 0.4f, 6f) : 1f;
            halfW = any ? Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.8f, 0.1f, 2.5f) : 0.3f;
        }

        Mark NewMark()
        {
            var mesh = MarkMesh();
            var mat = SweatDrop.DropMat();
            if (mesh == null || mat == null) return null;
            var go = new GameObject("Anger");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return new Mark { T = go.transform, R = mr };
        }

        // ---- watch the creatures ----
        void Update()
        {
            var L = Look;
            if (!L.AngerEnabled) return;
            var list = MonsterAI.LiveForFx;
            for (int i = 0; i < list.Count; i++)
            {
                var ai = list[i];
                if (ai == null) continue;
                var now = new Vector2Int(ai.Whiffs, ai.Enrages);
                if (!_seen.TryGetValue(ai, out var before)) { _seen[ai] = now; continue; }
                if (now == before) continue;
                _seen[ai] = now;
                if (L.AngerOnEnrage && AngerNew(before.y, now.y)) { _last.Remove(ai.transform); Show(ai.transform, L.AngerEnrageScale); }
                else if (L.AngerOnWhiff && AngerNew(before.x, now.x)) Show(ai.transform, 1f);
            }
            if (_seen.Count > list.Count + 16)
            {
                _gone.Clear();
                foreach (var kv in _seen) if (kv.Key == null || !kv.Key.isActiveAndEnabled) _gone.Add(kv.Key);
                foreach (var g in _gone) _seen.Remove(g);
            }
        }

        void LateUpdate()
        {
            if (_live.Count == 0) return;
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var m = _live[i];
                m.Age += dt;
                if (m.Owner == null || !m.Owner.gameObject.activeInHierarchy || m.Age >= m.Life || !L.AngerEnabled) { Retire(i); continue; }
                AngerPose(m.Age, m.Life, L.AngerPopIn, L.AngerFadeOut, L.AngerThrobHz, L.AngerThrob, out float s, out float a);
                Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                m.T.gameObject.SetActive(true);
                m.T.position = m.Owner.position + Vector3.up * m.Height - right * m.Side;
                m.T.rotation = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(0f, 0f, 12f);
                m.T.localScale = Vector3.one * m.Size * s;
                _mpb.SetColor(BaseColorId, new Color(1f, 1f, 1f, a));
                m.R.SetPropertyBlock(_mpb);
            }
        }

        void Retire(int i)
        {
            var m = _live[i];
            _live.RemoveAt(i);
            m.Owner = null;
            if (m.T != null) { m.T.gameObject.SetActive(false); _pool.Push(m); }
        }

        // ---- the mark: four curled strokes round a gap, outlines first, then the red ----
        static Mesh MarkMesh()
        {
            if (_mesh != null) return _mesh;
            var L = Look;
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float corner = 0.3f, r = 0.26f, w = L.AngerStroke, rim = L.AngerOutline;
            var corners = new[] { new Vector2(corner, corner), new Vector2(-corner, corner), new Vector2(-corner, -corner), new Vector2(corner, -corner) };
            for (int pass = 0; pass < 2; pass++)
                foreach (var k in corners)
                {
                    bool outline = pass == 0;
                    float extra = outline ? rim / Mathf.Max(0.05f, r) * Mathf.Rad2Deg * 2f : 0f;
                    AngerStrokeLine(k, r, L.AngerCurl + extra, 10, out var mid, out var ws);
                    Band(v, c, tr, mid, ws, k, w + (outline ? rim * 2f : 0f), outline ? L.AngerRim : L.AngerColor);
                }
            _mesh = new Mesh { name = "AngerMark" };
            _mesh.SetVertices(v); _mesh.SetColors(c); _mesh.SetTriangles(MeshSides.Both(tr), 0);
            _mesh.uv = new Vector2[v.Count];
            _mesh.RecalculateBounds();
            return _mesh;
        }

        // A band along `mid` (points on a curl round `corner`), `width` wide times each point's share.
        static void Band(List<Vector3> v, List<Color> c, List<int> tr, Vector2[] mid, float[] share, Vector2 corner, float width, Color col)
        {
            int b0 = v.Count;
            for (int i = 0; i < mid.Length; i++)
            {
                var outward = (mid[i] - corner).normalized;
                float h = width * share[i] * 0.5f;
                v.Add(mid[i] - outward * h); v.Add(mid[i] + outward * h);
                c.Add(col); c.Add(col);
            }
            for (int i = 0; i < mid.Length - 1; i++)
            {
                int a = b0 + i * 2;
                tr.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            }
        }

        internal void ClearForTest()
        {
            while (_live.Count > 0) Retire(_live.Count - 1);
            _last.Clear();
        }
        internal bool ActiveMarkForTest(out Vector3 at, out float scale)
        {
            foreach (var m in _live)
                if (m.T != null && m.T.gameObject.activeSelf) { at = m.T.position; scale = m.T.localScale.x; return true; }
            at = Vector3.zero; scale = 0f;
            return false;
        }
        internal float SizeForTest(int i) => i >= 0 && i < _live.Count ? _live[i].Size : 0f;
    }
}
