using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The whirlwind's impact: a few ribbons of wind spiral up around her, start close and sweep out to the edge
    // of the skill while they spin fast and fade, with a puff of dust at her feet. Each ribbon is a band wound
    // round her that is brightest in its middle and soft at both ends, drawn with the additive telegraph material
    // as one mesh that follows her. Game time. Numbers: HitFeelData.Whirl.
    public class WindVortex : MonoBehaviour
    {
        HitFeelData _d;
        Transform _follow;
        Mesh _mesh;
        Vector3[] _v;
        Color[] _col;
        Color _color;
        float _age, _radius, _phase;
        int _rib, _seg;

        public static int Spawned { get; private set; }
        public static WindVortex Last { get; private set; }
        public float Age => _age;
        public float SpinShown { get; private set; }
        public float RadiusShown { get; private set; }

        // How far out it reaches t seconds in (m), and how bright it is (0..1).
        public static float RadiusAt(float t, float radius, HitFeelData D)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.WhirlSeconds));
            float e = 1f - (1f - k) * (1f - k);
            return Mathf.Max(0.1f, radius) * Mathf.Lerp(Mathf.Clamp01(D.WhirlStartShare), 1f, e);
        }

        public static float FadeAt(float t, HitFeelData D)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.WhirlSeconds));
            float rise = Mathf.Clamp01(k / 0.12f);
            return rise * (1f - k * k);
        }

        public static WindVortex Spawn(Transform follow, float radius, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.WhirlEnabled || D.WhirlRibbons <= 0 || follow == null) return null;
            var go = new GameObject("WindVortex");
            go.transform.position = follow.position;
            var wv = go.AddComponent<WindVortex>();
            wv.Build(D, follow, radius, color);
            Spawned++;
            Last = wv;
            if (D.WhirlDust > 0) hf.Burst(follow.position + Vector3.up * 0.1f, D.WhirlDust, new Color(0.78f, 0.72f, 0.6f));
            return wv;
        }

        void Build(HitFeelData D, Transform follow, float radius, Color color)
        {
            _d = D; _follow = follow; _radius = radius; _color = color;
            _rib = Mathf.Clamp(D.WhirlRibbons, 1, 8);
            _seg = Mathf.Clamp(D.WhirlSegments, 4, 64);
            _phase = Random.value * 360f;
            int per = (_seg + 1) * 2;
            _v = new Vector3[_rib * per];
            _col = new Color[_v.Length];
            var tri = new List<int>(_rib * _seg * 6);
            for (int r = 0; r < _rib; r++)
                for (int i = 0; i < _seg; i++)
                {
                    int b = r * per + i * 2;
                    tri.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
                }
            _mesh = new Mesh { name = "WindVortex" };
            _mesh.vertices = _v; _mesh.colors = _col; _mesh.uv = new Vector2[_v.Length];
            _mesh.SetTriangles(MeshSides.Both(tri), 0);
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
            if (_age >= Mathf.Max(0.05f, _d.WhirlSeconds) || _follow == null) { Destroy(gameObject); return; }
            transform.position = _follow.position;
            Rebuild();
        }

        void Rebuild()
        {
            var D = _d;
            float R = RadiusAt(_age, _radius, D);
            float fade = FadeAt(_age, D) * D.WhirlBrightness;
            float spin = _phase + D.WhirlSpin * _age;
            SpinShown = spin; RadiusShown = R;
            float H = Mathf.Max(0.2f, D.WhirlHeight), W = Mathf.Max(0.02f, D.WhirlWidth);
            int per = (_seg + 1) * 2;
            for (int r = 0; r < _rib; r++)
            {
                float start = (spin + r * 360f / _rib) * Mathf.Deg2Rad;
                for (int i = 0; i <= _seg; i++)
                {
                    float u = i / (float)_seg;
                    float a = start - u * D.WhirlTurns * Mathf.PI * 2f;   // trails behind the spin
                    float rr = R * (1f - D.WhirlFlare * 0.5f + D.WhirlFlare * u);
                    float y = Mathf.Lerp(0.15f, H, u);
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float band = W * (0.5f + 0.5f * u);
                    int b = r * per + i * 2;
                    _v[b] = d * rr + Vector3.up * (y - band * 0.5f);
                    _v[b + 1] = d * (rr * 1.04f) + Vector3.up * (y + band * 0.5f);
                    float body = Mathf.Sin(u * Mathf.PI);
                    var c = (_color * 0.6f + Color.white * 0.4f) * (body * fade);
                    _col[b] = c * 0.55f;
                    _col[b + 1] = c;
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
