using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // HIT_CRITCUT: a critical hit or a killing blow on a creature draws a thin, bright cut line across it, the way a
    // clean sword cut reads: it faces the camera, slants against the blow, zips from one end to the other, holds a
    // moment and thins away to nothing. A killing critical crosses it with a second line. It runs in real time so
    // it reads during the hit stop, and its colours are HDR so the bloom catches it. Pooled thin diamond meshes
    // (pointed at both ends, HDR vertex colours) on the shared spark material; self-boots and listens to Combatant.AnyDamaged. Numbers: LookProfile.CritCut*.
    public class CritCut : MonoBehaviour
    {
        public static CritCut Instance { get; private set; }

        class Cut
        {
            public GameObject Go;
            public Mesh Mesh;
            public Vector3[] V = new Vector3[4];
            public Color[] C = new Color[4];
            public Vector3 Center, Dir, Normal;
            public float Age, Length, Width;
            public Color Col;
            public bool Live;
        }

        readonly List<Cut> _cuts = new();
        Material _mat;

        // read-outs for the self-test
        public int Shown { get; private set; }
        public int LastLines { get; private set; }
        public float LastLength { get; private set; }
        public Vector3 LastDir { get; private set; }
        public int ActiveCuts { get { int n = 0; foreach (var c in _cuts) if (c.Live) n++; return n; } }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("CritCut").AddComponent<CritCut>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var c in _cuts) if (c.Mesh != null) Destroy(c.Mesh);
        }

        // ---- pure rules ----
        // How many lines a hit draws: none for an ordinary hit, one for a critical or a kill, two for a killing critical.
        public static int LinesFor(LookProfile L, bool crit, bool killed)
            => L == null || !L.CritCutEnabled ? 0 : crit && killed ? 2 : crit || killed ? 1 : 0;
        public static float LengthFor(LookProfile L, bool killed, float bodyHeight)
        {
            if (L == null) return 0f;
            float len = Mathf.Max(Mathf.Max(0.1f, L.CritCutLength), Mathf.Max(0f, bodyHeight) * Mathf.Max(0f, L.CritCutBodyShare));
            return killed ? len * Mathf.Max(1f, L.CritCutKillMul) : len;
        }
        // Visible share of the line's length (0..1) and width factor (0..1) at `age` seconds.
        public static float DrawnAt(LookProfile L, float age) => L == null ? 0f : Mathf.Clamp01(age / Mathf.Max(0.005f, L.CritCutDraw));
        public static float WidthAt(LookProfile L, float age)
        {
            if (L == null || age < 0f) return 0f;
            float t = age - Mathf.Max(0f, L.CritCutDraw) - Mathf.Max(0f, L.CritCutHold);
            if (t <= 0f) return 1f;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, L.CritCutFade));
            return (1f - k) * (1f - k);
        }
        public static float LifeOf(LookProfile L) => L == null ? 0f : Mathf.Max(0f, L.CritCutDraw) + Mathf.Max(0f, L.CritCutHold) + Mathf.Max(0.01f, L.CritCutFade);
        // Line direction on the camera plane: slanted `angleDeg` from the camera's right, leaning against the blow.
        public static Vector3 CutDir(Vector3 camRight, Vector3 camUp, Vector3 blow, float angleDeg)
        {
            float side = Vector3.Dot(blow, camRight) >= 0f ? 1f : -1f;   // a blow to the right cuts down-right to up-left
            float a = angleDeg * Mathf.Deg2Rad;
            return (camRight * Mathf.Cos(a) * -side + camUp * Mathf.Sin(a)).normalized;
        }

        internal void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || c.IsPlayer || dmg <= 0f) return;
            var L = Look;
            int lines = LinesFor(L, crit, killed);
            if (lines <= 0) return;
            var cam = UnityEngine.Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;
            float h = 0f;
            var col = c.GetComponent<Collider>();
            if (col != null) h = col.bounds.size.y;
            Show(HitFeedback.HitPoint(c), c.LastHitDirection, right, up, lines, LengthFor(L, killed, h), killed);
        }

        void Show(Vector3 at, Vector3 blow, Vector3 right, Vector3 up, int lines, float length, bool killed)
        {
            var L = Look;
            float ang = Random.Range(Mathf.Min(L.CritCutAngleMin, L.CritCutAngleMax), Mathf.Max(L.CritCutAngleMin, L.CritCutAngleMax));
            Vector3 dir = CutDir(right, up, blow, ang);
            Vector3 normal = Vector3.Cross(right, up);
            Color color = killed ? L.CritCutKillColor : L.CritCutColor;
            for (int i = 0; i < lines; i++)
            {
                Vector3 d = i == 0 ? dir : Quaternion.AngleAxis(L.CritCutCrossDeg, normal) * dir;
                var cut = Take();
                if (cut == null) break;
                cut.Center = at; cut.Dir = d; cut.Normal = normal; cut.Length = length * (i == 0 ? 1f : 0.85f);
                cut.Width = Mathf.Max(0.005f, L.CritCutWidth); cut.Col = color; cut.Age = i == 0 ? 0f : -0.03f; cut.Live = true;
                Draw(cut);
            }
            Shown++; LastLines = lines; LastLength = length; LastDir = dir;
        }

        Cut Take()
        {
            foreach (var c in _cuts) if (!c.Live) return c;
            int cap = Mathf.Clamp(Look.CritCutPool, 1, 24);
            if (_cuts.Count < cap) { var n = NewCut(); _cuts.Add(n); return n; }
            Cut old = _cuts[0];
            foreach (var c in _cuts) if (c.Age > old.Age) old = c;
            return old;
        }

        Cut NewCut()
        {
            var go = new GameObject("CritCutLine");
            go.transform.SetParent(transform, false);
            var cut = new Cut { Go = go, Mesh = new Mesh { name = "CritCut" } };
            cut.Mesh.MarkDynamic();
            cut.Mesh.vertices = cut.V;
            cut.Mesh.colors = cut.C;
            cut.Mesh.uv = new Vector2[4];   // the spark material's centre, as the impact star does
            cut.Mesh.triangles = new[] { 0, 2, 1, 0, 1, 3, 0, 1, 2, 0, 3, 1 };   // both faces, so it shows from either side
            go.AddComponent<MeshFilter>().sharedMesh = cut.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = LineMat();
            go.SetActive(false);
            return cut;
        }

        Material LineMat()
        {
            if (_mat != null) return _mat;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null && hf.Data.SparkMaterial != null) return _mat = hf.Data.SparkMaterial;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            _mat = new Material(sh) { name = "CritCut" };
            _mat.SetFloat("_Surface", 1f);
            _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _mat.SetInt("_ZWrite", 0);
            _mat.renderQueue = 3100;
            return _mat;
        }

        void Update()
        {
            var L = Look;
            float dt = Time.unscaledDeltaTime, life = LifeOf(L);
            foreach (var c in _cuts)
            {
                if (!c.Live) continue;
                c.Age += dt;
                if (c.Age >= life) { c.Live = false; c.Go.SetActive(false); continue; }
                Draw(c);
            }
        }

        // A thin diamond from the start of the line to where it has zipped so far, widest at its middle.
        void Draw(Cut c)
        {
            var L = Look;
            float age = Mathf.Max(0f, c.Age);
            float drawn = c.Age < 0f ? 0f : DrawnAt(L, age), w = WidthAt(L, age);
            Vector3 a = c.Center - c.Dir * (c.Length * 0.5f);
            Vector3 b = a + c.Dir * (c.Length * Mathf.Max(0.02f, drawn));
            Vector3 side = Vector3.Cross(c.Dir, c.Normal);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.up;
            side = side.normalized * (c.Width * w * 0.5f);
            Vector3 m = (a + b) * 0.5f;
            c.V[0] = a; c.V[1] = b; c.V[2] = m + side; c.V[3] = m - side;
            var col = c.Col; col.a = Mathf.Clamp01(w * 1.2f);
            var tip = col * 0.55f; tip.a = col.a * 0.5f;
            c.C[0] = tip; c.C[1] = c.Age < 0f ? tip : col; c.C[2] = col; c.C[3] = col;   // the leading point stays bright as it zips
            c.Mesh.vertices = c.V;
            c.Mesh.colors = c.C;
            c.Mesh.RecalculateBounds();
            bool vis = c.Age >= 0f;   // the crossing line waits a beat before it shows
            if (c.Go.activeSelf != vis) c.Go.SetActive(vis);
        }

        internal static CritCut EnsureForTest() { if (Instance == null) Boot(); return Instance; }
        internal void ShowForTest(Vector3 at, Vector3 blow, int lines, float length, bool killed) => Show(at, blow, Vector3.right, Vector3.up, lines, length, killed);
    }
}
