using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A fireball's hit: tongues of flame lick out from where it struck in every direction (leaning upward, as fire
    // does), then curl back in and fade, with a shower of embers, a scorch ring on the ground, a small camera shake
    // and a warm light. Each tongue is a pointed blade crossed with a second one so it reads from any side: white-hot
    // at the root, the skill colour along it, dark at the tip. One mesh, additive telegraph material, game time.
    // Numbers: HitFeelData.FireBlast.
    public class FireBlast : MonoBehaviour
    {
        const int Per = 8;   // two crossed blades: root L, root R, mid, tip each
        HitFeelData _d;
        Mesh _mesh;
        Vector3[] _v, _dirs, _side1, _side2;
        Color[] _col;
        float[] _reach, _wiggle;
        Color _color;
        float _age;

        public static int Spawned { get; private set; }
        public static FireBlast Last { get; private set; }
        public int Tongues => _dirs != null ? _dirs.Length : 0;
        public float Age => _age;
        public float ReachShown { get; private set; }

        // 0..1 of a tongue's reach t seconds in: out fast, back slower.
        public static float ReachAt(float t, HitFeelData D)
        {
            float o = Mathf.Max(0.01f, D.BlastOut), b = Mathf.Max(0.01f, D.BlastBack);
            if (t <= 0f) return 0f;
            if (t < o) { float k = t / o; return 1f - (1f - k) * (1f - k); }
            float r = (t - o) / b;
            return r >= 1f ? 0f : 1f - r * r * 0.6f;
        }

        public static float FadeAt(float t, HitFeelData D)
        {
            float o = Mathf.Max(0.01f, D.BlastOut), b = Mathf.Max(0.01f, D.BlastBack);
            if (t < o) return 1f;
            return Mathf.Clamp01(1f - (t - o) / b);
        }

        public static FireBlast Spawn(Vector3 at, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.BlastEnabled || D.BlastTongues <= 0) return null;
            var go = new GameObject("FireBlast");
            go.transform.position = at;
            var fb = go.AddComponent<FireBlast>();
            fb.Build(D, color);
            Spawned++;
            Last = fb;
            if (D.BlastEmbers > 0) hf.Burst(at, D.BlastEmbers, color);
            if (D.BlastShake > 0f) hf.ShakeCamera(D.BlastShake);
            if (D.BlastLight > 0f) CombatFx.ImpactLight(at, color, D.BlastLight);
            if (D.BlastRing > 0f)
            {
                Vector3 ground = at;
                if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<Combatant>() == null) ground = hit.point;
                else ground.y -= 0.8f;
                CombatFx.Ring(ground, color, D.BlastRing);
            }
            Morion.Systems.Footprints.LeaveScorch(at, false);   // a sooty patch stays on the ground (Footprints.Scorch)
            return fb;
        }

        void Build(HitFeelData D, Color color)
        {
            _d = D; _color = color;
            int n = Mathf.Clamp(D.BlastTongues, 1, 32);
            _dirs = new Vector3[n]; _side1 = new Vector3[n]; _side2 = new Vector3[n];
            _reach = new float[n]; _wiggle = new float[n];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++)
            {
                // spread over a sphere, then bent upward
                float y = 1f - 2f * (i + 0.5f) / n;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float a = i * golden + Random.Range(-0.2f, 0.2f);
                var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                d = (d + Vector3.up * Mathf.Max(0f, D.BlastRise)).normalized;
                _dirs[i] = d;
                var s1 = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                _side1[i] = s1;
                _side2[i] = Vector3.Cross(d, s1).normalized;
                _reach[i] = Mathf.Max(0.1f, D.BlastReach * (1f + Random.Range(-D.BlastReachJitter, D.BlastReachJitter)));
                _wiggle[i] = Random.value * 10f;
            }
            _v = new Vector3[n * Per];
            _col = new Color[_v.Length];
            // per blade: root L - mid - tip, root R - tip - mid, root L - root R - mid; each drawn from both sides,
            // since a tongue is seen from all round
            var t = new int[n * 2 * 18];
            int ti = 0;
            for (int i = 0; i < n; i++)
                for (int blade = 0; blade < 2; blade++)
                {
                    int b = i * Per + blade * 4;   // 0 root L, 1 root R, 2 mid, 3 tip
                    foreach (var tri in new[] { new[] { b, b + 2, b + 3 }, new[] { b + 1, b + 3, b + 2 }, new[] { b, b + 1, b + 2 } })
                    {
                        t[ti++] = tri[0]; t[ti++] = tri[1]; t[ti++] = tri[2];
                        t[ti++] = tri[0]; t[ti++] = tri[2]; t[ti++] = tri[1];
                    }
                }
            _mesh = new Mesh { name = "FireBlast" };
            _mesh.vertices = _v; _mesh.colors = _col; _mesh.uv = new Vector2[_v.Length]; _mesh.triangles = t;
            _mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) mr.sharedMaterial = hf.Data.SparkMaterial;
            Rebuild();
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _d.BlastOut + _d.BlastBack) { Destroy(gameObject); return; }
            Rebuild();
        }

        void Rebuild()
        {
            var D = _d;
            float k = ReachAt(_age, D), fade = FadeAt(_age, D);
            ReachShown = k;
            float bright = D.BlastBrightness * fade;
            var hot = Color.Lerp(_color, Color.white, 0.65f) * bright;
            var body = _color * bright;
            for (int i = 0; i < _dirs.Length; i++)
            {
                float len = _reach[i] * k;
                float w = Mathf.Max(0.02f, D.BlastWidth) * Mathf.Lerp(0.4f, 1f, k);
                // the tongue curls up a little as it goes back in
                Vector3 dir = (_dirs[i] + Vector3.up * (1f - fade) * 0.5f).normalized;
                Vector3 bend = _side1[i] * Mathf.Sin(_age * 30f + _wiggle[i]) * 0.08f * len;
                for (int blade = 0; blade < 2; blade++)
                {
                    var side = blade == 0 ? _side1[i] : _side2[i];
                    int b = i * Per + blade * 4;
                    _v[b] = -side * w * 0.5f;
                    _v[b + 1] = side * w * 0.5f;
                    _v[b + 2] = dir * len * 0.45f + bend * 0.5f;
                    _v[b + 3] = dir * len + bend;
                    _col[b] = hot; _col[b + 1] = hot;
                    _col[b + 2] = body;
                    _col[b + 3] = Color.black;
                }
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
