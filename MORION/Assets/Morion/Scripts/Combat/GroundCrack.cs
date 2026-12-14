using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // GROUND_CRACK: the heaviest blows split the ground. Where the boss's slam lands (MonsterAI.Slam) and where her
    // ultimate strikes (UltimateStrike), jagged cracks run out from the centre, each bending a few times and
    // sometimes forking, then stay a moment and fade. Each set is two small meshes laid on the ground found below
    // the blow: dark tapering lines (alpha blended) and a thinner glowing seam inside them (additive, HDR, so the
    // bloom catches it), the seam cooling first. The shape is seeded by where it lies, so each set differs.
    // No cracks on water or with no ground below. Numbers: LookProfile.Crack*.
    public class GroundCrack : MonoBehaviour
    {
        public static int Made { get; private set; }
        public static int Refused { get; private set; }
        public static GroundCrack Last { get; private set; }
        static readonly List<GroundCrack> _live = new();
        public static int LiveCount { get { _live.RemoveAll(x => x == null); return _live.Count; } }

        static Material _darkMat, _seamMat;
        static readonly RaycastHit[] _hits = new RaycastHit[8];

        Mesh _dark, _seam;
        Color[] _darkBase, _seamBase, _darkCol, _seamCol;
        float[] _reach;   // per vertex: how far along its crack (0..1) it sits, for the run-out
        float _born;
        public int Cracks { get; private set; }
        public int Forks { get; private set; }
        public float Radius { get; private set; }
        public float DarkAlphaNow { get; private set; }
        public float SeamNow { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        // ---- pure rules ----
        // Share of each crack drawn at `age` (run-out), the dark lines' strength and the seam's glow (0..1).
        public static float OpenAt(LookProfile L, float age) => L == null ? 0f : Mathf.Clamp01(age / Mathf.Max(0.01f, L.CrackOpen));
        public static float DarkAt(LookProfile L, float age)
        {
            if (L == null || age < 0f) return 0f;
            float t = age - Mathf.Max(0f, L.CrackStay);
            if (t <= 0f) return 1f;
            float k = Mathf.Clamp01(t / Mathf.Max(0.05f, L.CrackFade));
            return (1f - k) * (1f - k);
        }
        public static float SeamAt(LookProfile L, float age)
        {
            if (L == null || age < 0f) return 0f;
            float k = Mathf.Clamp01(age / Mathf.Max(0.05f, L.CrackSeamFade));
            return 1f - k * k;
        }
        public static float LifeOf(LookProfile L) => L == null ? 0f : Mathf.Max(0f, L.CrackStay) + Mathf.Max(0.05f, L.CrackFade);

        // Split the ground at `at` with cracks reaching `radius`, the seam glowing `seam`. Returns the set, or null.
        public static GroundCrack Spawn(Vector3 at, float radius, Color seam)
        {
            var L = Look;
            if (L == null || !L.CrackEnabled || radius <= 0.05f) return null;
            if (!FindGround(at, L, out var point, out var normal) || Morion.Systems.Wading.InWater(point)) { Refused++; return null; }
            _live.RemoveAll(x => x == null);
            while (_live.Count >= Mathf.Max(1, L.CrackMax)) { if (_live[0] != null) Destroy(_live[0].gameObject); _live.RemoveAt(0); }
            var go = new GameObject("GroundCrack");
            go.transform.SetPositionAndRotation(point + normal * 0.025f, Quaternion.FromToRotation(Vector3.up, normal));
            var g = go.AddComponent<GroundCrack>();
            g.Build(L, radius, seam, Seed(point));
            _live.Add(g); Last = g; Made++;
            try { GroundDebris.Throw(point, normal, radius); }   // GroundDebris: chips of earth burst up out of it
            catch (System.Exception e) { Debug.LogException(e); }
            return g;
        }

        static int Seed(Vector3 p) => Mathf.RoundToInt(p.x * 73.1f) * 7919 ^ Mathf.RoundToInt(p.z * 37.7f) * 104729;

        static bool FindGround(Vector3 at, LookProfile L, out Vector3 point, out Vector3 normal)
        {
            point = at; normal = Vector3.up;
            float reach = Mathf.Max(0.5f, L.CrackReach);
            int n = Physics.RaycastNonAlloc(at + Vector3.up * 0.6f, Vector3.down, _hits, reach + 0.6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider == null || h.collider.GetComponentInParent<Combatant>() != null || h.collider.attachedRigidbody != null) continue;
                if (h.distance < best) { best = h.distance; point = h.point; normal = h.normal; found = true; }
            }
            if (found && Vector3.Angle(normal, Vector3.up) > 40f) normal = Vector3.up;   // steep: lay it flat rather than up a wall
            return found;
        }

        void Build(LookProfile L, float radius, Color seam, int seed)
        {
            Radius = radius;
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            var lines = new List<List<Vector3>>();
            int branches = Mathf.Clamp(L.CrackBranches, 1, 24), segs = Mathf.Clamp(L.CrackSegments, 1, 10);
            float jitter = Mathf.Max(0f, L.CrackJitterDeg);
            float turn0 = R() * 360f;
            for (int b = 0; b < branches; b++)
            {
                float ang = turn0 + b * 360f / branches + (R() - 0.5f) * (300f / branches);
                float len = radius * Mathf.Lerp(0.6f, 1f, R());
                var pts = new List<Vector3> { Vector3.zero };
                Vector3 p = Vector3.zero; float a = ang;
                for (int s = 1; s <= segs; s++)
                {
                    a += (R() - 0.5f) * 2f * jitter;
                    p += Quaternion.Euler(0f, a, 0f) * Vector3.forward * (len / segs);
                    pts.Add(p);
                    if (s == segs / 2 + 1 && R() < Mathf.Clamp01(L.CrackForkChance))
                    {
                        // a short fork from here, bending away
                        var fork = new List<Vector3> { p };
                        float fa = a + (R() < 0.5f ? -1f : 1f) * Mathf.Lerp(25f, 50f, R());
                        Vector3 q = p;
                        int fsegs = Mathf.Max(1, segs - s);
                        for (int f = 0; f < fsegs; f++) { fa += (R() - 0.5f) * jitter; q += Quaternion.Euler(0f, fa, 0f) * Vector3.forward * (len * 0.6f / segs); fork.Add(q); }
                        lines.Add(fork); Forks++;
                    }
                }
                lines.Add(pts); Cracks++;
            }
            float w = Mathf.Max(0.01f, L.CrackWidth);
            _dark = Strips(lines, w, radius, L.CrackColor, out _darkBase, out _reach);
            _seam = Strips(lines, w * Mathf.Clamp01(L.CrackSeamShare), radius, seam, out _seamBase, out _);
            _darkCol = new Color[_darkBase.Length]; _seamCol = new Color[_seamBase.Length];
            Part("Dark", _dark, DarkMat());
            if (seam.maxColorComponent > 0.01f && L.CrackSeamShare > 0f) Part("Seam", _seam, SeamMat());
            _born = Time.time;
            Tick(0f);
        }

        void Part(string name, Mesh m, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            if (name == "Seam") go.transform.localPosition = Vector3.up * 0.004f;   // above the dark lines
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // Each polyline as a flat strip tapering from `width` at the centre end to a point at its tip.
        static Mesh Strips(List<List<Vector3>> lines, float width, float radius, Color col, out Color[] baseCols, out float[] reach)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var r = new List<float>();
            foreach (var pts in lines)
            {
                if (pts.Count < 2) continue;
                float startTaper = Mathf.Clamp01(1f - pts[0].magnitude / Mathf.Max(0.01f, radius));
                int baseIdx = v.Count;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 dir = i < pts.Count - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1];
                    dir.y = 0f;
                    Vector3 side = Vector3.Cross(Vector3.up, dir.normalized);
                    float k = i / (float)(pts.Count - 1);
                    float hw = width * 0.5f * (1f - k) * Mathf.Lerp(1f, startTaper, 0.5f);
                    v.Add(pts[i] + side * hw); v.Add(pts[i] - side * hw);
                    var cc = col; cc.a *= Mathf.Lerp(1f, 0.55f, k);
                    c.Add(cc); c.Add(cc);
                    float along = pts[i].magnitude / Mathf.Max(0.01f, radius);
                    r.Add(along); r.Add(along);
                }
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    int a = baseIdx + i * 2;
                    t.Add(a); t.Add(a + 2); t.Add(a + 1);
                    t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
                }
            }
            var m = new Mesh { name = "GroundCrack" };
            m.MarkDynamic();
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
            m.uv = new Vector2[v.Count];
            m.RecalculateBounds();
            baseCols = c.ToArray(); reach = r.ToArray();
            return m;
        }

        void Update()
        {
            float age = Time.time - _born;
            if (age >= LifeOf(Look)) { Destroy(gameObject); return; }
            Tick(age);
        }

        void Tick(float age)
        {
            var L = Look;
            float open = OpenAt(L, age), dark = DarkAt(L, age), seam = SeamAt(L, age);
            DarkAlphaNow = dark; SeamNow = seam;
            for (int i = 0; i < _darkBase.Length; i++)
            {
                float shown = _reach[i] <= open + 1e-4f ? 1f : 0f;
                var d = _darkBase[i]; d.a *= dark * shown; _darkCol[i] = d;
                if (i < _seamBase.Length) { var s = _seamBase[i]; s.a *= seam * shown; _seamCol[i] = s; }
            }
            _dark.colors = _darkCol;
            _seam.colors = _seamCol;
        }

        void OnDestroy()
        {
            _live.Remove(this);
            if (_dark != null) Destroy(_dark);
            if (_seam != null) Destroy(_seam);
        }

        static Material DarkMat()
        {
            if (_darkMat != null) return _darkMat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            _darkMat = new Material(sh) { name = "GroundCrackDark" };
            _darkMat.SetFloat("_Surface", 1f);
            _darkMat.SetFloat("_Blend", 0f);   // alpha
            _darkMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _darkMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _darkMat.SetInt("_ZWrite", 0);
            _darkMat.SetColor("_BaseColor", Color.white);
            _darkMat.renderQueue = 2990;
            return _darkMat;
        }

        static Material SeamMat()
        {
            if (_seamMat != null) return _seamMat;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null && hf.Data.SparkMaterial != null) return _seamMat = hf.Data.SparkMaterial;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            _seamMat = new Material(sh) { name = "GroundCrackSeam" };
            _seamMat.SetFloat("_Surface", 1f);
            _seamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _seamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _seamMat.SetInt("_ZWrite", 0);
            _seamMat.renderQueue = 3000;
            return _seamMat;
        }

        // read-outs for the self-test
        public int DarkVerts => _darkBase != null ? _darkBase.Length : 0;
        public int SeamParts => transform.Find("Seam") != null ? 1 : 0;
        public float AgeForTest { set => _born = Time.time - value; }
        internal void TickForTest(float age) => Tick(age);
    }
}
