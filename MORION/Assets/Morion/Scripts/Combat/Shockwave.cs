using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // BOSS_SHOCKWAVE: a glowing ring that races out along the ground from a boss slam. Where its band passes over
    // her, she is hurt and thrown back if she is standing on the ground; a jump carries her over it and a dodge
    // slips through it. Each ring touches her at most once and fades as it reaches its end. Built from a
    // procedural band and a low wall in the spark material. Numbers: CreatureMotionProfile.Shock*.
    public class Shockwave : MonoBehaviour
    {
        const int Seg = 64;
        Mesh _mesh;
        Vector3[] _v;
        Color[] _c;
        Combatant _victim;
        float _t, _delay, _start, _speed, _max, _band, _height, _damage, _knock, _bright;
        Color _color;
        bool _touched;
        float _prevR = -1f;

        public bool Hit { get; private set; }
        public bool Jumped { get; private set; }
        public bool Dodged { get; private set; }
        public bool Done { get; private set; }
        public float Radius { get; private set; }
        internal System.Func<bool> GroundedForTest;

        public static int Spawned { get; private set; }
        public static int Hits { get; private set; }
        public static int Jumps { get; private set; }
        public static int Dodges { get; private set; }

        // ---- pure rules -------------------------------------------------------------------------------------------
        public static float RadiusAt(float start, float speed, float t) => start + Mathf.Max(0f, speed) * Mathf.Max(0f, t);
        public static bool InBand(float dist, float radius, float band) => Mathf.Abs(dist - radius) <= Mathf.Max(0.05f, band) * 0.5f;
        // Did the band, moving from radius r0 to r1 this frame, pass over distance d?
        public static bool Crossed(float d, float r0, float r1, float band)
        {
            float h = Mathf.Max(0.05f, band) * 0.5f;
            return d >= Mathf.Min(r0, r1) - h && d <= Mathf.Max(r0, r1) + h;
        }
        public static float WaveDelay(int i, float gap) => Mathf.Max(0, i) * Mathf.Max(0f, gap);

        public static Shockwave Spawn(Vector3 center, CreatureMotionProfile M, float startRadius, float damage, Combatant victim, float delay)
        {
            if (M == null) return null;
            var go = new GameObject("Shockwave");
            go.transform.position = center + Vector3.up * 0.05f;
            var w = go.AddComponent<Shockwave>();
            w._victim = victim; w._delay = Mathf.Max(0f, delay);
            w._start = Mathf.Max(0f, startRadius); w._speed = Mathf.Max(0.1f, M.ShockSpeed);
            w._max = Mathf.Max(w._start + 0.5f, M.ShockMaxRadius); w._band = Mathf.Max(0.1f, M.ShockBand);
            w._height = Mathf.Max(0f, M.ShockHeight); w._damage = Mathf.Max(0f, damage); w._knock = M.ShockKnockback;
            w._color = M.ShockColor; w._bright = Mathf.Max(0f, M.ShockBright);
            w.Radius = w._start; w._prevR = w._start;
            w.Build();
            Spawned++;
            return w;
        }

        void Build()
        {
            // per segment edge: inner, outer (flat band), wall bottom, wall top
            _v = new Vector3[(Seg + 1) * 4];
            _c = new Color[_v.Length];
            var tris = new int[Seg * 12];
            int t = 0;
            for (int i = 0; i < Seg; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                foreach (int idx in new[] { a, a + 1, b, b, a + 1, b + 1 }) tris[t++] = idx;               // band
                foreach (int idx in new[] { a + 2, a + 3, b + 2, b + 2, a + 3, b + 3 }) tris[t++] = idx;   // wall
            }
            _mesh = new Mesh { name = "Shockwave" };
            _mesh.MarkDynamic();
            _mesh.vertices = _v; _mesh.colors = _c; _mesh.uv = new Vector2[_v.Length]; _mesh.triangles = tris;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            Shape(0f);
        }

        void Shape(float alpha)
        {
            float r = Radius, h = _band * 0.5f;
            Color edge = _color * (_bright * alpha), inner = Color.black, top = Color.black;
            for (int i = 0; i <= Seg; i++)
            {
                float a = i / (float)Seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                int k = i * 4;
                _v[k] = d * Mathf.Max(0f, r - h); _c[k] = inner;
                _v[k + 1] = d * (r + h * 0.3f); _c[k + 1] = edge;
                _v[k + 2] = d * r; _c[k + 2] = edge;
                _v[k + 3] = d * r + Vector3.up * _height; _c[k + 3] = top;
            }
            _mesh.vertices = _v; _mesh.colors = _c;
            _mesh.bounds = new Bounds(Vector3.up * _height * 0.5f, new Vector3(r * 2f + _band, _height + 0.2f, r * 2f + _band));
        }

        void Update()
        {
            if (Done) return;
            _t += Time.deltaTime;
            float t = _t - _delay;
            if (t < 0f) return;
            Radius = RadiusAt(_start, _speed, t);
            float k = Mathf.InverseLerp(_start, _max, Radius);
            float alpha = Mathf.Clamp01(t / 0.08f) * (1f - Mathf.Clamp01((k - 0.82f) / 0.18f));
            Shape(alpha);
            Check();
            if (Radius >= _max) { Done = true; Destroy(gameObject); }
        }

        void Check()
        {
            if (_touched || _victim == null || _victim.IsDead) return;
            Vector3 gap = _victim.transform.position - transform.position; gap.y = 0f;
            float d = gap.magnitude, from = _prevR < 0f ? Radius : _prevR;
            _prevR = Radius;
            if (!Crossed(d, from, Radius, _band)) return;   // swept since last frame, so a long frame cannot skip her
            _touched = true;
            bool grounded = GroundedForTest != null ? GroundedForTest() : _victim.OnGround();
            if (!grounded) { Jumped = true; Jumps++; return; }
            if (_victim.TryEvade()) { Dodged = true; Dodges++; return; }
            Vector3 dir = gap.sqrMagnitude > 1e-4f ? gap.normalized : Vector3.forward;
            _victim.TakeDamage(_damage, dir, _knock);
            Hit = true; Hits++;
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(_victim.transform.position + Vector3.up * 0.2f, 8, _color);
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
