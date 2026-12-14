using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // FX_SWEATDROP: the little bead of sweat that SD characters get when something goes a bit wrong. A pale blue
    // drop with a dark outline and a white shine pops in beside the head, clings for a moment, then slides down a
    // little, stretching as it goes, and fades. It shows when the heroine tries a skill without enough mana, when
    // she reaches for a potion and there are none left, and when a creature loses its nerve and runs (it gets a
    // second, smaller drop just after). The drop faces the camera and follows its owner; the same body gets no new
    // drop until the last one has had time to read. Listens to SkillCaster.ManaShort, PlayerController.PotionRefused
    // and MonsterAI.AnyFled; changes none of them. Tunables: LookProfile.Sweat*.
    public class SweatDrop : MonoBehaviour
    {
        public static SweatDrop Instance { get; private set; }

        // read-outs for the self-test
        public static int Shown { get; private set; }
        public int Out => _live.Count;

        class Drop
        {
            public Transform Owner, T;
            public MeshRenderer R;
            public float Age, Delay, Size, Height, Side, Life;
        }
        readonly List<Drop> _live = new();
        readonly Stack<Drop> _pool = new();
        readonly Dictionary<Transform, float> _last = new();
        MaterialPropertyBlock _mpb;
        static Mesh _mesh;
        static Material _mat;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("SweatDrop").AddComponent<SweatDrop>();
            SkillCaster.ManaShort -= OnManaShort; SkillCaster.ManaShort += OnManaShort;
            PlayerController.PotionRefused -= OnPotionRefused; PlayerController.PotionRefused += OnPotionRefused;
            MonsterAI.AnyFled -= OnFled; MonsterAI.AnyFled += OnFled;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _mpb = new MaterialPropertyBlock();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnManaShort(SkillCaster sc, float have, float need)
        {
            if (sc != null && Look.SweatOnManaShort) Instance?.Show(sc.transform, false);
        }
        static void OnPotionRefused(PlayerController pc, bool red, bool empty)
        {
            if (pc != null && empty && Look.SweatOnPotionEmpty) Instance?.Show(pc.transform, false);
        }
        static void OnFled(MonsterAI ai)
        {
            if (ai != null && Look.SweatOnFlee) Instance?.Show(ai.transform, true);
        }

        // ---- pure rules ----
        // The drop `t` s into a life of `life` s: its size (pops in over `pop` s with a small overshoot), how far it
        // has slid down (m; it clings for `hold` s, then slides `slide` m with a gathering pace), how much it is
        // stretched while sliding (0..1 of the stretch), and how visible it is (fades over the last `fadeOut` s).
        public static void SweatPose(float t, float life, float pop, float hold, float fadeOut, float slide,
            out float scale, out float down, out float stretch, out float alpha)
        {
            life = Mathf.Max(0.05f, life);
            if (t < 0f || t >= life) { scale = 0f; down = 0f; stretch = 0f; alpha = 0f; return; }
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, pop));
            scale = p < 1f ? Mathf.Sin(p * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(p * Mathf.PI)) : 1f;
            float run = Mathf.Max(0.01f, life - hold);
            float u = Mathf.Clamp01((t - hold) / run);
            down = Mathf.Max(0f, slide) * u * u;
            stretch = t > hold ? Mathf.Clamp01(2f * u) * (1f - 0.5f * u) : 0f;
            alpha = Mathf.Clamp01((life - t) / Mathf.Max(0.01f, fadeOut));
        }

        // A tear-drop outline: a round bottom of radius 1 about the origin and a point at (0, tip), as `n` points
        // going round from the tip. Points on the round part meet the sides where the lines from the tip touch it.
        public static Vector2[] SweatOutline(float tip, int n)
        {
            tip = Mathf.Max(1.05f, tip); n = Mathf.Max(8, n);
            var pts = new Vector2[n + 1];
            pts[0] = new Vector2(0f, tip);
            float a0 = Mathf.Asin(1f / tip);   // where the side lines touch the circle
            float sweep = Mathf.PI + 2f * a0;
            for (int i = 0; i < n; i++)
            {
                float a = a0 - sweep * i / (n - 1);
                pts[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            return pts;
        }

        // Whether `owner` may show a new drop at `now`, its last one having shown at `last` (< 0 = never).
        public static bool SweatReady(float now, float last, float cooldown) => last < 0f || now - last >= Mathf.Max(0f, cooldown);

        // ---- show ----
        public bool Show(Transform owner, bool creature)
        {
            var L = Look;
            if (!L.SweatEnabled || owner == null) return false;
            float now = Time.time;
            if (!SweatReady(now, _last.TryGetValue(owner, out var last) ? last : -1f, L.SweatCooldown)) return false;
            if (_live.Count >= Mathf.Max(1, L.SweatMax)) return false;
            _last[owner] = now;
            Body(owner, out float top, out float halfW);
            float size = creature ? Mathf.Clamp(top * L.SweatCreatureShare, L.SweatSize, Mathf.Max(L.SweatSize, L.SweatCreatureMax)) : L.SweatSize;
            float side = halfW * L.SweatSide + L.SweatSideAdd;
            Add(owner, 0f, size, top * L.SweatHeight, side);
            if (creature && L.SweatSecondDelay > 0f && L.SweatSecondSize > 0f && _live.Count < L.SweatMax)
                Add(owner, L.SweatSecondDelay, size * L.SweatSecondSize, top * L.SweatHeight - size * 1.2f, side + size * 0.9f);
            Shown++;
            return true;
        }

        static void Body(Transform owner, out float top, out float halfW)
        {
            bool any = false; Bounds b = default;
            foreach (var r in owner.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            top = any ? Mathf.Clamp(b.max.y - owner.position.y, 0.4f, 4f) : 1.4f;
            halfW = any ? Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.8f, 0.1f, 1.5f) : 0.3f;
        }

        void Add(Transform owner, float delay, float size, float height, float side)
        {
            var d = _pool.Count > 0 ? _pool.Pop() : NewDrop();
            if (d == null) return;
            d.Owner = owner; d.Age = 0f; d.Delay = delay; d.Size = size; d.Height = height; d.Side = side;
            d.Life = Mathf.Max(0.2f, Look.SweatSeconds);
            d.T.gameObject.SetActive(false);
            _live.Add(d);
        }

        Drop NewDrop()
        {
            var mesh = DropMesh();
            var mat = DropMat();
            if (mesh == null || mat == null) return null;
            var go = new GameObject("Sweat");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return new Drop { T = go.transform, R = mr };
        }

        void LateUpdate()
        {
            if (_live.Count == 0) return;
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var d = _live[i];
                d.Age += dt;
                float t = d.Age - d.Delay;
                if (d.Owner == null || !d.Owner.gameObject.activeInHierarchy || t >= d.Life || !L.SweatEnabled) { Retire(i); continue; }
                if (t < 0f) { d.T.gameObject.SetActive(false); continue; }
                SweatPose(t, d.Life, L.SweatPopIn, L.SweatHold, L.SweatFadeOut, L.SweatSlide, out float s, out float down, out float st, out float a);
                Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                Vector3 up = cam != null ? cam.transform.up : Vector3.up;
                d.T.gameObject.SetActive(true);
                d.T.position = d.Owner.position + Vector3.up * (d.Height - down) + right * d.Side;
                d.T.rotation = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(0f, 0f, -14f);   // leans a little off the head
                float k = d.Size * s;
                d.T.localScale = new Vector3(k * (1f - 0.25f * L.SweatStretch * st), k * (1f + L.SweatStretch * st), k);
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

        // ---- the drop's look: outline, body with a top-to-bottom shade, shine spot (drawn in that order) ----
        static Mesh DropMesh()
        {
            if (_mesh != null) return _mesh;
            var L = Look;
            var outline = SweatOutline(L.SweatTip, 20);
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            float tip = Mathf.Max(1.05f, L.SweatTip);
            Fan(v, c, tr, outline, new Vector2(0f, 0.25f), 1f, Vector2.zero, _ => L.SweatRimColor);
            Fan(v, c, tr, outline, new Vector2(0f, 0.25f), 0.8f, new Vector2(0f, 0.05f),
                p => Color.Lerp(L.SweatBottom, L.SweatTop, Mathf.Clamp01((p.y + 1f) / (tip + 1f))));
            var shine = new Vector2[13];
            for (int i = 0; i < 13; i++) { float a = i / 13f * Mathf.PI * 2f; shine[i] = new Vector2(Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.27f); }
            Fan(v, c, tr, shine, Vector2.zero, 1f, new Vector2(-0.38f, 0.22f), _ => L.SweatShine);
            _mesh = new Mesh { name = "SweatDrop" };
            _mesh.SetVertices(v); _mesh.SetColors(c); _mesh.SetTriangles(MeshSides.Both(tr), 0);
            _mesh.uv = new Vector2[v.Count];
            _mesh.RecalculateBounds();
            return _mesh;
        }

        // A filled fan: the ring `ring` scaled by `k` about `pivot`, then moved by `shift`; centre at the pivot.
        static void Fan(List<Vector3> v, List<Color> c, List<int> tr, Vector2[] ring, Vector2 pivot, float k, Vector2 shift, System.Func<Vector2, Color> col)
        {
            int c0 = v.Count;
            var mid = pivot + shift;
            v.Add(mid); c.Add(col(mid));
            for (int i = 0; i < ring.Length; i++)
            {
                var p = pivot + (ring[i] - pivot) * k + shift;
                v.Add(p); c.Add(col(p));
            }
            for (int i = 0; i < ring.Length; i++) tr.AddRange(new[] { c0, c0 + 1 + i, c0 + 1 + (i + 1) % ring.Length });
        }

        internal static Material DropMat()   // also used by AngerMark (same alpha-blended unlit look)
        {
            if (_mat != null) return _mat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            _mat = new Material(sh) { name = "SweatDrop" };
            _mat.SetFloat("_Surface", 1f);
            _mat.SetFloat("_Blend", 0f);   // alpha
            _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _mat.SetInt("_ZWrite", 0);
            _mat.SetColor("_BaseColor", Color.white);
            _mat.renderQueue = 3100;
            return _mat;
        }

        internal void ClearForTest()
        {
            while (_live.Count > 0) Retire(_live.Count - 1);
            _last.Clear();
        }
        internal bool ActiveDropForTest(out Vector3 at, out float alpha)
        {
            foreach (var d in _live)
                if (d.T != null && d.T.gameObject.activeSelf)
                {
                    at = d.T.position;
                    d.R.GetPropertyBlock(_mpb);
                    alpha = _mpb.GetColor(BaseColorId).a;
                    return true;
                }
            at = Vector3.zero; alpha = 0f;
            return false;
        }
        internal Transform OwnerForTest(int i) => i >= 0 && i < _live.Count ? _live[i].Owner : null;
        internal static void ManaHookForTest(SkillCaster sc) => OnManaShort(sc, 0f, 10f);
        internal static void PotionHookForTest(PlayerController pc, bool empty) => OnPotionRefused(pc, true, empty);
        internal static void FleeHookForTest(MonsterAI ai) => OnFled(ai);
    }
}
