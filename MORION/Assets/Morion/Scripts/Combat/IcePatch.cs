using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The ice nova cast on rain-wet ground (or while she stands in a pond) freezes a patch around her: a frosted
    // disc with a ragged edge and cracks running out from the middle, bright at the rim and along the cracks, in the
    // additive telegraph material. Creatures on it are slowed (the nova's own slow, so they shiver and frost over
    // through MonsterAI.Chill) for a moment after stepping off. It fades in, lasts a while, then melts away.
    // Game time. Numbers: HitFeelData.IcePatch.
    public partial class IcePatch : MonoBehaviour
    {
        const int Seg = 40;
        static readonly List<IcePatch> _live = new List<IcePatch>();
        internal static bool IcePatchLiveForTest;
        internal static bool IcePatchLive => MonsterAI.AutoRuns || IcePatchLiveForTest;

        HitFeelData _d;
        Mesh _mesh;
        Color[] _base, _col;
        Color _color;
        float _age, _life, _tick;

        public static int Spawned { get; private set; }
        public static int LiveCount => _live.Count;
        public static IcePatch Last { get; private set; }
        public float Radius { get; private set; }
        public float Age => _age;
        public float Life => _life;
        public float Shown { get; private set; }
        public int Chilled { get; private set; }

        static HitFeelData Data
        {
            get { var hf = HitFeedback.Instance; return hf != null && hf.Data != null ? hf.Data : MonsterAI.Feel; }
        }

        // Pure: does a nova cast now freeze a patch (wet enough ground, or pond water if that counts)?
        public static bool Due(HitFeelData D, float wet, bool inWater)
            => D != null && D.IcePatchEnabled && ((D.IcePatchMinWet <= 1f && wet >= D.IcePatchMinWet && wet > 0f) || (D.IcePatchInWater && inWater));

        // Pure: how visible the patch is at `age` of `life`: up over the fade in, full, down over the fade out.
        public static float Fade(HitFeelData D, float age, float life)
        {
            if (age <= 0f || age >= life) return 0f;
            float a = D.IcePatchFadeIn > 0f ? Mathf.Clamp01(age / D.IcePatchFadeIn) : 1f;
            float b = D.IcePatchFadeOut > 0f ? Mathf.Clamp01((life - age) / D.IcePatchFadeOut) : 1f;
            return Mathf.Min(a, b);
        }

        public static IcePatch Spawn(Vector3 at, float radius, Color color)
        {
            var D = Data;
            if (D == null || !D.IcePatchEnabled || radius <= 0.05f) return null;
            var go = new GameObject("IcePatch");
            go.transform.position = at + Vector3.up * 0.04f;
            var p = go.AddComponent<IcePatch>();
            p._d = D;
            p.Radius = radius;
            p._life = Mathf.Max(0.2f, D.IcePatchSeconds);
            p._color = Color.Lerp(D.IcePatchColor, color, 0.25f);
            p._color.a = 1f;
            p.Build(Spawned);
            go.transform.localScale = new Vector3(radius, 1f, radius);
            Spawned++;
            Last = p;
            return p;
        }

        partial void StepIceMist(float dt);

        void OnEnable() { _live.Add(this); }
        void OnDisable() { _live.Remove(this); }
        void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (Last == this) Last = null; }

        void Build(int seed)
        {
            var D = _d;
            var rng = new System.Random(9031 + seed * 7);
            var v = new List<Vector3> { Vector3.zero }; var c = new List<Color> { Color.white * 0.18f }; var t = new List<int>();
            var edge = new float[Seg];
            float rag = Mathf.Clamp(D.IcePatchRagged, 0f, 0.4f);
            for (int i = 0; i < Seg; i++) edge[i] = 1f - rag * (float)rng.NextDouble();
            for (int i = 0; i < Seg; i++) edge[i] = (edge[i] * 2f + edge[(i + 1) % Seg] + edge[(i + Seg - 1) % Seg]) * 0.25f;   // soften the jags a little
            // rings: middle (dim), rim (bright), fringe (black = fades into the ground)
            float[] rs = { 0.55f, 1f, 1.1f };
            float[] ws = { 0.3f, 1f, 0f };
            for (int r = 0; r < rs.Length; r++)
                for (int i = 0; i <= Seg; i++)
                {
                    float a = i * Mathf.PI * 2f / Seg;
                    v.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rs[r] * edge[i % Seg]);
                    c.Add(Color.white * ws[r]);
                }
            int n = Seg + 1;
            for (int i = 0; i < Seg; i++) t.AddRange(new[] { 0, 1 + i + 1, 1 + i });
            for (int r = 0; r < rs.Length - 1; r++)
                for (int i = 0; i < Seg; i++)
                {
                    int a0 = 1 + r * n + i, b0 = 1 + (r + 1) * n + i;
                    t.AddRange(new[] { a0, a0 + 1, b0 + 1, a0, b0 + 1, b0 });
                }
            // cracks: thin bright wedges from near the middle out to the rim, a little above the disc
            int cracks = Mathf.Clamp(D.IcePatchCracks, 0, 16);
            for (int k = 0; k < cracks; k++)
            {
                float a = (k + (float)rng.NextDouble() * 0.6f) * Mathf.PI * 2f / Mathf.Max(1, cracks);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var s = new Vector3(-d.z, 0f, d.x) * 0.025f;
                float len = 0.75f + 0.2f * (float)rng.NextDouble();
                Vector3 bend = new Vector3(-d.z, 0f, d.x) * (((float)rng.NextDouble() - 0.5f) * 0.18f);
                int b = v.Count;
                v.Add(d * 0.12f + s + Vector3.up * 0.004f); v.Add(d * 0.12f - s + Vector3.up * 0.004f);
                v.Add(d * len * 0.55f + bend + Vector3.up * 0.004f); v.Add(d * len + Vector3.up * 0.004f);
                c.Add(Color.white * 0.5f); c.Add(Color.white * 0.5f); c.Add(Color.white * 0.9f); c.Add(Color.black);
                t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3, b, b + 3, b + 2 });
            }
            _mesh = new Mesh { name = "IcePatch" };
            _mesh.SetVertices(v); _mesh.SetColors(c); _mesh.SetTriangles(MeshSides.Both(t), 0);
            _mesh.uv = new Vector2[v.Count];
            _mesh.RecalculateBounds();
            _mesh.MarkDynamic();
            _base = c.ToArray(); _col = new Color[_base.Length];
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) mr.sharedMaterial = hf.Data.SparkMaterial;
            Paint(0f);
        }

        void Paint(float shown)
        {
            Shown = shown;
            float k = shown * Mathf.Max(0f, _d.IcePatchGlow);
            for (int i = 0; i < _base.Length; i++) _col[i] = _base[i] * _color * k;
            _mesh.SetColors(_col);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _life) { Destroy(gameObject); return; }
            float glint = 1f + 0.08f * Mathf.Sin(_age * 3.1f) * Mathf.Sin(_age * 1.3f + 0.8f);
            Paint(Fade(_d, _age, _life) * glint);
            StepIceMist(dt);   // IcePatch.IceMist: cold mist creeping low over the ice
            _tick -= dt;
            if (_tick > 0f) return;
            _tick = Mathf.Max(0.05f, _d.IcePatchTick);
            ChillOn();
        }

        // Slow every living creature standing on the ice (gameplay: off in automated runs unless a test turns it on).
        internal int ChillOn()
        {
            if (!IcePatchLive || _age >= _life - Mathf.Max(0f, _d.IcePatchFadeOut) * 0.5f) return 0;
            int n = 0;
            Vector3 c = transform.position;
            foreach (var hit in Physics.OverlapSphere(c, Radius))
            {
                var body = hit.GetComponent<Combatant>();
                if (body == null || body.IsPlayer || body.IsDead) continue;
                var ai = body.GetComponent<MonsterAI>();
                if (ai == null) continue;
                Vector3 d = body.transform.position - c; d.y = 0f;
                if (d.magnitude > Radius) continue;
                float now = Time.time;
                float current = ai.SlowFactor < 1f && now < ai.SlowUntil ? ai.SlowFactor : 1f;
                ai.SlowFactor = Mathf.Min(current, Mathf.Clamp(_d.IcePatchSlow, 0.1f, 1f));
                ai.SlowUntil = Mathf.Max(ai.SlowUntil, now + Mathf.Max(0.05f, _d.IcePatchSlowHold));
                n++;
            }
            Chilled += n;
            return n;
        }

        // Is (x, z) on a live patch that is still clearly there (not melted below a third)?
        public static bool Covers(Vector3 p)
        {
            foreach (var ip in _live)
            {
                if (ip == null || ip.Shown < 0.33f) continue;
                Vector3 d = p - ip.transform.position; d.y = 0f;
                if (d.magnitude <= ip.Radius) return true;
            }
            return false;
        }

        internal void AgeForTest(float age) { _age = Mathf.Clamp(age, 0f, _life); Paint(Fade(_d, _age, _life)); }
    }
}
