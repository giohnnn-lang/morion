using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // What a blow does to her barrier. A blow it takes sends a ripple across the shell from the point it struck:
    // a bright band that spreads out over a cap of the sphere and fades. The blow that uses the barrier up shatters
    // it: the bubble goes at once and a spray of glassy shards flies off the shell, tumbling and falling, fading
    // out. Two-sided, additive telegraph material, game time. Numbers: HitFeelData.Barrier.
    public class BarrierFx : MonoBehaviour
    {
        const int Rings = 10, Around = 28;
        HitFeelData _d;
        Mesh _mesh;
        Color[] _base, _col, _shardBase;
        float _age;
        bool _shatter;
        readonly List<Transform> _shards = new();
        readonly List<Vector3> _vel = new(), _spin = new();

        public static int Ripples { get; private set; }
        public static int Shatters { get; private set; }
        public static BarrierFx Last { get; private set; }
        public bool IsShatter => _shatter;
        public int ShardCount => _shards.Count;
        public float Age => _age;
        public float BandShown { get; private set; }
        public float LowestShard { get; private set; }

        // Where the bright band is (0 = at the struck point, 1 = at the edge of its cap) and its fade.
        public static float BandAt(float t, HitFeelData D) => Mathf.Clamp01(t / Mathf.Max(0.01f, D.BarrierRippleSeconds));
        public static float RippleFadeAt(float t, HitFeelData D) { float k = BandAt(t, D); return 1f - k * k; }
        // Brightness of a ring at share s (0..1 of the cap) when the band is at b.
        public static float RingLight(float s, float b, HitFeelData D)
        {
            float w = Mathf.Max(0.02f, D.BarrierRippleWidth);
            float d = Mathf.Abs(s - b) / w;
            return d >= 1f ? 0f : 1f - d * d;
        }
        // A shard's place after t seconds (thrown from p with velocity v, falling).
        public static Vector3 ShardAt(Vector3 p, Vector3 v, float g, float t) => p + v * t + Vector3.down * (0.5f * g * t * t);

        // A blow struck her barrier from `from` (a flat direction from the attacker towards her).
        public static BarrierFx Ripple(Transform her, Vector3 from)
        {
            var D = Data();
            if (D == null || her == null) return null;
            Vector3 dir = -from; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = her.forward;
            var go = new GameObject("BarrierRipple");
            go.transform.SetParent(her, false);
            go.transform.localPosition = Vector3.up * D.BarrierCenter;
            go.transform.rotation = Quaternion.LookRotation(dir.normalized);
            var fx = go.AddComponent<BarrierFx>();
            fx._d = D;
            fx.BuildCap();
            Ripples++; Last = fx;
            return fx;
        }

        // The blow that used it up: the bubble goes and the shell shatters.
        public static BarrierFx Shatter(Transform her)
        {
            var D = Data();
            if (D == null || her == null) return null;
            var bubble = her.Find("BarrierBubble");
            if (bubble != null) Destroy(bubble.gameObject);
            var go = new GameObject("BarrierShatter");
            go.transform.position = her.position + Vector3.up * D.BarrierCenter;
            var fx = go.AddComponent<BarrierFx>();
            fx._d = D; fx._shatter = true;
            fx.BuildShards();
            Shatters++; Last = fx;
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(go.transform.position, Mathf.Max(0, D.BarrierShards), D.BarrierColor);
            CombatFx.Ring(her.position, D.BarrierColor, D.BarrierRadius * 1.6f);
            return fx;
        }

        static HitFeelData Data()
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            return D != null && D.BarrierFxEnabled ? D : null;
        }

        MeshRenderer Renderer(GameObject go)
        {
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            return r;
        }

        // A cap of the sphere around local +Z: ring r at angle r/Rings * BarrierCap from the struck point.
        void BuildCap()
        {
            var D = _d;
            var v = new List<Vector3>(); var t = new List<int>();
            float R = Mathf.Max(0.1f, D.BarrierRadius) * 1.01f;
            v.Add(Vector3.forward * R);
            for (int r = 1; r <= Rings; r++)
            {
                float a = r / (float)Rings * Mathf.Clamp(D.BarrierCap, 5f, 170f) * Mathf.Deg2Rad;
                for (int s = 0; s < Around; s++)
                {
                    float b = s * Mathf.PI * 2f / Around;
                    v.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a)) * R);
                }
            }
            for (int s = 0; s < Around; s++) t.AddRange(new[] { 0, 1 + s, 1 + (s + 1) % Around });
            for (int r = 1; r < Rings; r++)
                for (int s = 0; s < Around; s++)
                {
                    int a0 = 1 + (r - 1) * Around + s, a1 = 1 + (r - 1) * Around + (s + 1) % Around;
                    int b0 = a0 + Around, b1 = a1 + Around;
                    t.AddRange(new[] { a0, b0, b1, a0, b1, a1 });
                }
            _mesh = new Mesh { name = "BarrierRipple" };
            _mesh.SetVertices(v); _mesh.uv = new Vector2[v.Count];
            _base = new Color[v.Count]; _col = new Color[v.Count];
            for (int i = 0; i < v.Count; i++) _base[i] = new Color(i == 0 ? 0f : ((i - 1) / Around + 1) / (float)Rings, 0f, 0f, 1f);
            _mesh.colors = _col;
            _mesh.SetTriangles(MeshSides.Both(t), 0);
            _mesh.RecalculateBounds(); _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            Renderer(gameObject);
            Step();
        }

        // Shards: small flat triangles spread over the shell, thrown outward.
        void BuildShards()
        {
            var D = _d;
            int n = Mathf.Clamp(D.BarrierShards, 0, 48);
            _mesh = new Mesh { name = "BarrierShard" };
            float z = Mathf.Max(0.02f, D.BarrierShardSize);
            _mesh.vertices = new[] { new Vector3(0f, z * 0.6f, 0f), new Vector3(z * 0.5f, -z * 0.4f, 0f), new Vector3(-z * 0.45f, -z * 0.35f, 0f) };
            _mesh.uv = new Vector2[3];
            _shardBase = new[] { Color.white, Color.white * 0.5f, Color.white * 0.5f };
            _col = new Color[3];
            _mesh.colors = _col;
            _mesh.MarkDynamic();
            _mesh.SetTriangles(MeshSides.Both(new[] { 0, 1, 2 }), 0);
            _mesh.RecalculateBounds();
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++)
            {
                // spread evenly over the upper two-thirds of the sphere
                float y = 1f - (i + 0.5f) / n * 1.4f, rr = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = i * golden;
                var dir = new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr);
                var go = new GameObject("Shard");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = dir * D.BarrierRadius;
                go.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, i * 47f);
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                Renderer(go);
                _shards.Add(go.transform);
                _vel.Add(dir * D.BarrierShardSpeed * (0.75f + 0.5f * ((i * 0.618f) % 1f)) + Vector3.up * 1.2f);
                _spin.Add(new Vector3((i * 37) % 100 - 50, (i * 61) % 100 - 50, (i * 83) % 100 - 50).normalized * D.BarrierShardSpin);
            }
            Step();
        }

        void Update()
        {
            _age += Time.deltaTime;
            float life = _shatter ? _d.BarrierShardSeconds : _d.BarrierRippleSeconds;
            if (_age >= Mathf.Max(0.05f, life)) { Destroy(gameObject); return; }
            Step();
        }

        void Step()
        {
            var D = _d;
            if (!_shatter)
            {
                float b = BandAt(_age, D), fade = RippleFadeAt(_age, D);
                BandShown = b;
                var c = Color.Lerp(D.BarrierColor, Color.white, 0.3f) * (D.BarrierBrightness * fade);
                for (int i = 0; i < _col.Length; i++) _col[i] = c * RingLight(_base[i].r, b, D);
                _mesh.colors = _col;
                return;
            }
            float k = Mathf.Clamp01(_age / Mathf.Max(0.05f, D.BarrierShardSeconds));
            float low = float.MaxValue;
            for (int i = 0; i < _shards.Count; i++)
            {
                var s = _shards[i];
                if (s == null) continue;
                s.localPosition = ShardAt(s.localPosition, _vel[i], 0f, Time.deltaTime);
                _vel[i] += Vector3.down * D.BarrierShardGravity * Time.deltaTime;
                s.localRotation *= Quaternion.Euler(_spin[i] * Time.deltaTime);
                s.localScale = Vector3.one * (1f - k * 0.6f);
                low = Mathf.Min(low, s.position.y);
            }
            LowestShard = low;
            var sc = Color.Lerp(D.BarrierColor, Color.white, 0.4f) * (D.BarrierBrightness * (1f - k * k));
            for (int i = 0; i < 3; i++) _col[i] = sc * _shardBase[i].r;
            _mesh.colors = _col;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (Last == this) Last = null;
        }
    }
}
