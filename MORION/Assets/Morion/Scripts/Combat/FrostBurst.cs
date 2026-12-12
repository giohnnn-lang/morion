using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The frost nova's impact: a ring of ice crystals bursts out of the ground in a wave running from her feet to
    // the edge of the skill. Each one shoots up with a small overshoot and a flash, leans outward, holds a moment,
    // then shatters (shrinks into the ground, throwing a few ice shards). Pointed six-sided crystals, bright at
    // the tip, dim at the base, in the skill's colour, drawn with the additive telegraph material as one mesh.
    // Game time. Numbers: HitFeelData.Frost.
    public class FrostBurst : MonoBehaviour
    {
        const int Sides = 6, PerCrystal = Sides * 2 + 1;
        struct Crystal { public Vector3 Pos; public Quaternion Rot; public float Height, Width, Delay; public bool Shattered; }

        HitFeelData _d;
        Crystal[] _c;
        Mesh _mesh;
        Vector3[] _v;
        Color[] _col;
        Color _color;
        float _age, _life;

        public static int Spawned { get; private set; }
        public static FrostBurst Last { get; private set; }
        public int Count => _c != null ? _c.Length : 0;
        public int ShardsThrown { get; private set; }
        public float Age => _age;
        public float GrowShown(int i) => _c == null || i < 0 || i >= _c.Length ? 0f : GrowAt(_age - _c[i].Delay, _d);
        public float DelayOf(int i) => _c[i].Delay;
        public float DistanceOf(int i) { var p = _c[i].Pos - transform.position; p.y = 0f; return p.magnitude; }

        // How tall (0..overshoot) a crystal is t seconds after its own start.
        public static float GrowAt(float t, HitFeelData D)
        {
            if (t <= 0f) return 0f;
            float rise = Mathf.Max(0.01f, D.FrostRise), hold = Mathf.Max(0f, D.FrostHold), shat = Mathf.Max(0.01f, D.FrostShatter);
            if (t < rise)
            {
                float k = t / rise;
                // shoots up past full height and settles back by the end of the rise
                float over = Mathf.Max(1f, D.FrostOvershoot);
                return k < 0.7f ? Mathf.Lerp(0f, over, 1f - (1f - k / 0.7f) * (1f - k / 0.7f))
                                : Mathf.Lerp(over, 1f, Mathf.SmoothStep(0f, 1f, (k - 0.7f) / 0.3f));
            }
            t -= rise;
            if (t < hold) return 1f;
            t -= hold;
            if (t < shat) { float k = t / shat; return 1f - k * k; }
            return 0f;
        }

        // When a crystal at distance dist (of radius) starts: the wave runs outward.
        public static float DelayFor(float dist, float radius, HitFeelData D) => Mathf.Max(0f, D.FrostWave) * Mathf.Clamp01(dist / Mathf.Max(0.01f, radius));

        public static FrostBurst Spawn(Vector3 center, float radius, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.FrostEnabled || D.FrostCount <= 0) return null;
            var go = new GameObject("FrostBurst");
            go.transform.position = center;
            var fb = go.AddComponent<FrostBurst>();
            fb.Build(D, radius, color);
            Spawned++;
            Last = fb;
            return fb;
        }

        void Build(HitFeelData D, float radius, Color color)
        {
            _d = D; _color = color;
            radius = Mathf.Max(0.5f, radius);
            int n = Mathf.Clamp(D.FrostCount, 1, 64);
            _c = new Crystal[n];
            float size = Mathf.Clamp(radius / 4f, 0.5f, 1.6f);
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            Vector3 c0 = transform.position;
            for (int i = 0; i < n; i++)
            {
                // even spread over the ring (sunflower spiral) with a little jitter
                float f = (i + 0.5f) / n;
                float r = radius * Mathf.Lerp(D.FrostInner, D.FrostOuter, Mathf.Sqrt(f)) * Random.Range(0.92f, 1.06f);
                float a = i * golden + Random.Range(-0.15f, 0.15f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p = c0 + dir * r;
                p.y = GroundY(p, c0.y) - 0.05f;
                var outward = Quaternion.AngleAxis(D.FrostLeanDeg * Random.Range(0.6f, 1.2f), Vector3.Cross(Vector3.up, dir));
                _c[i] = new Crystal
                {
                    Pos = p,
                    Rot = outward * Quaternion.Euler(0f, Random.Range(0f, 60f), 0f),
                    Height = D.FrostHeight * size * (1f + Random.Range(-D.FrostHeightJitter, D.FrostHeightJitter) * (1f - 0.4f * f)),
                    Width = D.FrostWidth * size * Random.Range(0.8f, 1.2f),
                    Delay = DelayFor(r, radius, D),
                };
            }
            _life = D.FrostWave + D.FrostRise + D.FrostHold + D.FrostShatter + 0.05f;

            _v = new Vector3[n * PerCrystal];
            _col = new Color[_v.Length];
            var tri = new List<int>(n * Sides * 9);
            for (int i = 0; i < n; i++)
            {
                int b = i * PerCrystal;   // 0..5 base ring, 6..11 shoulder ring, 12 tip
                for (int s = 0; s < Sides; s++)
                {
                    int s1 = (s + 1) % Sides;
                    tri.AddRange(new[] { b + s, b + Sides + s, b + Sides + s1, b + s, b + Sides + s1, b + s1 });
                    tri.AddRange(new[] { b + Sides + s, b + 2 * Sides, b + Sides + s1 });
                }
            }
            _mesh = new Mesh { name = "FrostBurst" };
            _mesh.vertices = _v; _mesh.colors = _col; _mesh.uv = new Vector2[_v.Length];
            _mesh.SetTriangles(tri, 0);
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) mr.sharedMaterial = hf.Data.SparkMaterial;
            Rebuild();
        }

        static float GroundY(Vector3 p, float fallback)
        {
            var hits = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.collider is CharacterController || h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return float.IsNegativeInfinity(best) ? fallback : best;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _life) { Destroy(gameObject); return; }
            Rebuild();
        }

        void Rebuild()
        {
            var D = _d;
            Vector3 origin = transform.position;
            for (int i = 0; i < _c.Length; i++)
            {
                ref var c = ref _c[i];
                float t = _age - c.Delay;
                float g = GrowAt(t, D);
                float shatterStart = D.FrostRise + D.FrostHold;
                bool shattering = t >= shatterStart;
                if (shattering && !c.Shattered)
                {
                    c.Shattered = true;
                    var hf = HitFeedback.Instance;
                    int n = Mathf.Max(0, D.FrostShards);
                    if (hf != null && n > 0) hf.Burst(c.Pos + Vector3.up * c.Height * 0.6f, n, _color);
                    ShardsThrown += n;
                }
                float w = c.Width * (shattering ? Mathf.Max(0.2f, g) : Mathf.Clamp01(g * 1.6f));
                float h = c.Height * g;
                float flash = t > 0f && t < D.FrostRise ? D.FrostRiseFlash * (1f - t / D.FrostRise) : 0f;
                float fade = shattering ? Mathf.Clamp01(g) : (g > 0f ? 1f : 0f);
                float bright = D.FrostBrightness * (1f + flash) * fade;
                int b = i * PerCrystal;
                Vector3 local = c.Pos - origin;
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    var ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w;
                    _v[b + s] = local + c.Rot * ring;
                    _v[b + Sides + s] = local + c.Rot * (ring * 0.85f + Vector3.up * h * 0.72f);
                    _col[b + s] = _color * (0.22f * bright);
                    _col[b + Sides + s] = (_color * 0.7f + Color.white * 0.3f) * (0.75f * bright * (s % 2 == 0 ? 1f : 0.7f));
                }
                _v[b + 2 * Sides] = local + c.Rot * (Vector3.up * h);
                _col[b + 2 * Sides] = (_color * 0.4f + Color.white * 0.6f) * bright;
            }
            _mesh.vertices = _v;
            _mesh.colors = _col;
            _mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (Last == this) Last = null;
        }
    }
}
