using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The look of a skill link: two thin rings around her at chest height, one in the last skill's colour and one in
    // this skill's, spinning opposite ways as they open out from her to SkillLinkRadius and fade. Bigger and brighter
    // for longer links. Follows her. Additive spark material, two-sided, vertex colours. Game time.
    // Numbers: HitFeelData.SkillLink.
    public class SkillLinkFx : MonoBehaviour
    {
        HitFeelData _d;
        Transform _follow, _a, _b;
        Mesh _ma, _mb;
        Color[] _ca, _cb;
        Color _colA, _colB;
        int _links;
        float _t;

        public static int Spawned { get; private set; }
        public static SkillLinkFx Last { get; private set; }
        public float RadiusShown { get; private set; }
        public float AlphaShown { get; private set; }
        public float SpinShown { get; private set; }

        // Ring radius share 0..1 at t (eases out fast), and brightness (full, then fades over the last 60%).
        public static float OpenAt(float t, float seconds)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.05f, seconds));
            return 1f - (1f - k) * (1f - k) * (1f - k);
        }
        public static float FadeAt(float t, float seconds)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.05f, seconds));
            return k < 0.4f ? 1f : Mathf.Clamp01(1f - (k - 0.4f) / 0.6f);
        }
        public static float SizeFor(HitFeelData D, int links)
            => D == null ? 1f : 1f + Mathf.Max(0f, D.SkillLinkGrow) * Mathf.Max(0, links - 1);

        public static SkillLinkFx Spawn(Transform follow, Color previous, Color current, int links)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.SkillLinkEnabled || links <= 0) return null;
            var go = new GameObject("SkillLinkFx");
            var fx = go.AddComponent<SkillLinkFx>();
            fx._d = D; fx._follow = follow; fx._colA = previous; fx._colB = current; fx._links = links;
            fx._ma = Ring(out fx._ca); fx._mb = Ring(out fx._cb);
            fx._a = fx.Part("LinkRingA", fx._ma, D);
            fx._b = fx.Part("LinkRingB", fx._mb, D);
            if (follow != null) go.transform.position = follow.position;
            fx.Step();
            Spawned++; Last = fx;
            if (hf != null && D.SkillLinkSparks > 0 && follow != null)
            {
                Vector3 at = follow.position + Vector3.up * D.SkillLinkHeight;
                hf.Burst(at, D.SkillLinkSparks / 2 + 1, previous);
                hf.Burst(at, D.SkillLinkSparks / 2 + 1, current);
            }
            return fx;
        }

        // A unit ring (inner radius 1 - width share set per frame through the mesh), 48 segments, with a gap-free
        // bright band whose two edges fade.
        static Mesh Ring(out Color[] cols)
        {
            const int N = 48;
            var v = new Vector3[N * 3];
            var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                for (int r = 0; r < 2; r++)
                {
                    int a = i * 3 + r, b = i * 3 + r + 1, c = j * 3 + r + 1, d = j * 3 + r;
                    t.AddRange(new[] { a, b, c, a, c, d });
                }
            }
            var m = new Mesh { name = "SkillLinkRing", vertices = v, uv = new Vector2[v.Length] };
            m.SetTriangles(MeshSides.Both(t), 0);
            cols = new Color[v.Length];
            m.colors = cols;
            m.MarkDynamic();
            return m;
        }

        Transform Part(string name, Mesh mesh, HitFeelData D)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (D.SparkMaterial != null) r.sharedMaterial = D.SparkMaterial;
            return go.transform;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t >= Mathf.Max(0.05f, _d.SkillLinkSeconds)) { Destroy(gameObject); return; }
            Step();
        }

        void Step()
        {
            var D = _d;
            if (_follow != null) transform.position = _follow.position;
            float size = SizeFor(D, _links);
            float open = OpenAt(_t, D.SkillLinkSeconds), fade = FadeAt(_t, D.SkillLinkSeconds);
            float R = Mathf.Lerp(0.35f, Mathf.Max(0.4f, D.SkillLinkRadius) * size, open);
            float w = Mathf.Max(0.01f, D.SkillLinkWidth) * size;
            RadiusShown = R; AlphaShown = fade;
            float spin = D.SkillLinkSpin * _t;
            SpinShown = spin;
            Fill(_ma, _ca, R, w, D.SkillLinkHeight + 0.06f, _colA * (1.2f * fade * Mathf.Min(1.6f, size)));
            Fill(_mb, _cb, R * 0.88f, w, D.SkillLinkHeight - 0.06f, _colB * (1.2f * fade * Mathf.Min(1.6f, size)));
            _a.localRotation = Quaternion.Euler(8f, spin, 0f);    // a little tilted, so the two read as crossing
            _b.localRotation = Quaternion.Euler(-8f, -spin, 0f);
        }

        static void Fill(Mesh m, Color[] cols, float R, float w, float y, Color c)
        {
            const int N = 48;
            var v = m.vertices;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                // a little brighter on one side so the spin shows
                float sweep = 0.55f + 0.45f * Mathf.Cos(a);
                v[i * 3] = d * (R - w) + Vector3.up * y;
                v[i * 3 + 1] = d * R + Vector3.up * y;
                v[i * 3 + 2] = d * (R + w * 0.6f) + Vector3.up * y;
                cols[i * 3] = c * (0.15f * sweep);
                cols[i * 3 + 1] = c * sweep;
                cols[i * 3 + 2] = c * 0f;
            }
            m.vertices = v; m.colors = cols;
            m.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_ma != null) Destroy(_ma);
            if (_mb != null) Destroy(_mb);
            if (Last == this) Last = null;
        }
    }
}
