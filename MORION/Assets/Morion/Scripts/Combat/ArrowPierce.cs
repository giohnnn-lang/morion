using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A multi-shot arrow striking a creature punches through it: a thin streak of light shoots on out along the
    // arrow's flight (its head runs out, its tail chases it, then it fades), and a ring punches out around the entry
    // point, facing the arrow, widening as it fades. A few sparks at the hit. Two-sided, additive telegraph
    // material, game time. Numbers: HitFeelData.Pierce.
    public class ArrowPierce : MonoBehaviour
    {
        HitFeelData _d;
        Transform _streak, _ring;
        Mesh _streakMesh, _ringMesh;
        Color[] _streakBase, _ringBase, _streakCol, _ringCol;
        Color _color;
        float _age;

        public static int Spawned { get; private set; }
        public static ArrowPierce Last { get; private set; }
        public float Age => _age;
        public float HeadShown { get; private set; }
        public float TailShown { get; private set; }
        public float RingShown { get; private set; }

        // Head and tail of the streak (0..1 of PierceLength past the hit).
        public static void StreakAt(float t, HitFeelData D, out float head, out float tail)
        {
            float s = Mathf.Max(0.01f, D.PierceSeconds);
            float kh = Mathf.Clamp01(t / s), kt = Mathf.Clamp01((t - s * 0.35f) / (s * 0.65f));
            head = 1f - (1f - kh) * (1f - kh);
            tail = kt * kt * 0.85f;
        }
        public static float StreakFadeAt(float t, HitFeelData D)
        {
            float s = Mathf.Max(0.01f, D.PierceSeconds);
            if (t <= s) return 1f;
            float k = Mathf.Clamp01((t - s) / Mathf.Max(0.01f, D.PierceFade));
            return 1f - k;
        }
        // Ring: radius share (0..1, eased out) and brightness.
        public static float RingAt(float t, HitFeelData D) { float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.PierceRingSeconds)); return 1f - (1f - k) * (1f - k); }
        public static float RingFadeAt(float t, HitFeelData D) { float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.PierceRingSeconds)); return 1f - k; }
        public static float Life(HitFeelData D) => Mathf.Max(D.PierceSeconds + D.PierceFade, D.PierceRingSeconds);

        public static ArrowPierce Spawn(Vector3 at, Vector3 dir, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.PierceEnabled) return null;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            var go = new GameObject("ArrowPierce");
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir.normalized));
            var p = go.AddComponent<ArrowPierce>();
            p._d = D; p._color = color;
            p.Build();
            Spawned++; Last = p;
            if (D.PierceSparks > 0) hf.Burst(at, D.PierceSparks, Color.Lerp(color, Color.white, 0.4f));
            return p;
        }

        void Build()
        {
            // streak: two crossed strips along local +Z (0..1), bright down the middle
            var v = new Vector3[12]; var c = new Color[12];
            for (int b = 0; b < 2; b++)
            {
                Vector3 side = b == 0 ? Vector3.right * 0.5f : Vector3.up * 0.5f;
                for (int e = 0; e < 2; e++)
                {
                    int o = b * 6 + e * 3;
                    v[o] = -side + Vector3.forward * e; v[o + 1] = Vector3.forward * e; v[o + 2] = side + Vector3.forward * e;
                    c[o] = Color.clear; c[o + 1] = Color.white * (e == 0 ? 0.5f : 1f); c[o + 2] = Color.clear;
                }
            }
            var t = new System.Collections.Generic.List<int>();
            for (int b = 0; b < 2; b++)
                for (int k = 0; k < 2; k++)
                {
                    int a0 = b * 6 + k, a1 = a0 + 1, c0 = a0 + 3, c1 = a1 + 3;
                    t.AddRange(new[] { a0, c0, c1, a0, c1, a1 });
                }
            _streakMesh = new Mesh { name = "ArrowPierceStreak", vertices = v, uv = new Vector2[12] };
            _streakMesh.SetTriangles(MeshSides.Both(t), 0);
            _streakBase = c; _streakCol = new Color[12]; _streakMesh.colors = _streakCol;
            _streakMesh.RecalculateBounds(); _streakMesh.MarkDynamic();
            _streak = Part("Streak", _streakMesh);

            // ring: a flat band in local XY (facing the arrow), unit outer radius
            const int N = 32;
            var rv = new Vector3[N * 2]; var rc = new Color[N * 2]; var rt = new System.Collections.Generic.List<int>();
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rv[i * 2] = dir * 0.72f; rv[i * 2 + 1] = dir;
                rc[i * 2] = Color.clear; rc[i * 2 + 1] = Color.white;
                int j = (i + 1) % N;
                rt.AddRange(new[] { i * 2, j * 2, j * 2 + 1, i * 2, j * 2 + 1, i * 2 + 1 });
            }
            _ringMesh = new Mesh { name = "ArrowPierceRing", vertices = rv, uv = new Vector2[rv.Length] };
            _ringMesh.SetTriangles(MeshSides.Both(rt), 0);
            _ringBase = rc; _ringCol = new Color[rc.Length]; _ringMesh.colors = _ringCol;
            _ringMesh.RecalculateBounds(); _ringMesh.MarkDynamic();
            _ring = Part("Ring", _ringMesh);
            Step();
        }

        Transform Part(string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            return go.transform;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Life(_d)) { Destroy(gameObject); return; }
            Step();
        }

        void Step()
        {
            var D = _d;
            StreakAt(_age, D, out float head, out float tail);
            HeadShown = head; TailShown = tail;
            float L = Mathf.Max(0.05f, D.PierceLength);
            _streak.localPosition = Vector3.forward * tail * L;
            _streak.localScale = new Vector3(D.PierceWidth, D.PierceWidth, Mathf.Max(0.01f, (head - tail) * L));
            var sc = Color.Lerp(_color, Color.white, 0.5f) * (D.PierceBrightness * StreakFadeAt(_age, D));
            for (int i = 0; i < _streakCol.Length; i++) _streakCol[i] = sc * _streakBase[i].r;
            _streakMesh.colors = _streakCol;

            float r = RingAt(_age, D);
            RingShown = r;
            float rad = Mathf.Max(0.02f, D.PierceRing * Mathf.Lerp(0.15f, 1f, r));
            _ring.localScale = new Vector3(rad, rad, 1f);
            var rc = _color * (D.PierceBrightness * RingFadeAt(_age, D));
            for (int i = 0; i < _ringCol.Length; i++) _ringCol[i] = rc * _ringBase[i].r;
            _ringMesh.colors = _ringCol;
        }

        void OnDestroy()
        {
            if (_streakMesh != null) Destroy(_streakMesh);
            if (_ringMesh != null) Destroy(_ringMesh);
            if (Last == this) Last = null;
        }
    }
}
