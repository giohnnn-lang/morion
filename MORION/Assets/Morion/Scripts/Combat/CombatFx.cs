using UnityEngine;

namespace Morion.Combat
{
    // Short-lived procedural combat visuals: sword slash arc, impact light, ground shock ring.
    // All use the additive spark material, so fading means darkening the vertex colour.
    public class CombatFx : MonoBehaviour
    {
        float _age, _life;
        Mesh _mesh;
        Color[] _colors, _base;
        Light _light;
        float _lightPeak;
        float _grow0 = 1f, _grow1 = 1f, _spin;
        bool _unscaled;

        public static void Slash(Transform owner, int comboStep)
        {
            bool finisher = comboStep == 2;
            float dir = comboStep == 1 ? -1f : 1f;
            float sweep = finisher ? 250f : 150f;
            float outer = finisher ? 2.1f : 1.7f;
            var color = finisher ? new Color(1f, 0.72f, 0.28f) : new Color(0.65f, 0.85f, 1f);

            const int N = 28;
            var v = new Vector3[(N + 1) * 3];
            var c = new Color[v.Length];
            var tris = new int[N * 24];
            for (int i = 0; i <= N; i++)
            {
                float k = i / (float)N; // 0 = tail, 1 = leading edge
                float a = (-sweep * 0.5f + sweep * k) * dir * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float width = Mathf.Sin(k * Mathf.PI * 0.85f + 0.1f) * 0.75f;
                v[i * 3] = radial * (outer - width);
                v[i * 3 + 1] = radial * (outer - 0.12f);
                v[i * 3 + 2] = radial * outer;
                float strength = k * k;
                c[i * 3] = Color.black;
                c[i * 3 + 1] = color * strength;
                c[i * 3 + 2] = Color.Lerp(color, Color.white, 0.7f) * strength * 0.9f;
            }
            int t = 0;
            for (int i = 0; i < N; i++)
                for (int band = 0; band < 2; band++)
                {
                    int a = i * 3 + band, b = a + 1, d = a + 3, e = a + 4;
                    // both windings so the arc is visible from above and below
                    foreach (int idx in new[] { a, d, b, b, d, e, a, b, d, b, e, d }) tris[t++] = idx;
                }

            var go = new GameObject("SlashFx");
            go.transform.position = owner.position + Vector3.up * 0.75f;
            go.transform.rotation = owner.rotation * Quaternion.Euler(finisher ? 0f : 8f, 0f, -14f * dir);
            var fx = go.AddComponent<CombatFx>();
            fx.Build(v, c, tris, 0.2f);
            fx._grow0 = 0.85f; fx._grow1 = 1.12f; fx._spin = 55f * dir;
        }

        public static void Ring(Vector3 groundPos, Color color, float radius)
        {
            const int N = 40;
            var v = new Vector3[(N + 1) * 2];
            var c = new Color[v.Length];
            var tris = new int[N * 6];
            for (int i = 0; i <= N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2f;
                var radial = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v[i * 2] = radial * radius * 0.7f;
                v[i * 2 + 1] = radial * radius;
                c[i * 2] = Color.black;
                c[i * 2 + 1] = color * 0.45f;
            }
            int t = 0;
            for (int i = 0; i < N; i++)
            {
                int a = i * 2;
                foreach (int idx in new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }) tris[t++] = idx;
            }
            var go = new GameObject("RingFx");
            go.transform.position = groundPos + Vector3.up * 0.07f;
            var fx = go.AddComponent<CombatFx>();
            fx.Build(v, c, tris, 0.32f);
            fx._grow0 = 0.25f; fx._grow1 = 1.25f; fx._unscaled = true;
        }

        public static void ImpactLight(Vector3 pos, Color color, float intensity)
        {
            var go = new GameObject("ImpactLight");
            go.transform.position = pos + Vector3.up * 0.4f;
            var fx = go.AddComponent<CombatFx>();
            fx._light = go.AddComponent<Light>();
            fx._light.type = LightType.Point;
            fx._light.color = color;
            fx._light.range = 4f;
            fx._light.intensity = fx._lightPeak = intensity;
            fx._life = 0.18f;
            fx._unscaled = true;
        }

        void Build(Vector3[] v, Color[] c, int[] tris, float life)
        {
            _life = life;
            _mesh = new Mesh { vertices = v, colors = c, triangles = tris };
            _mesh.uv = new Vector2[v.Length];
            _mesh.RecalculateBounds();
            _base = c;
            _colors = (Color[])c.Clone();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var feel = HitFeedback.Instance;
            if (feel != null && feel.Data != null) r.sharedMaterial = feel.Data.SparkMaterial;
        }

        void Update()
        {
            _age += _unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float k = Mathf.Clamp01(_age / _life);
            float fade = 1f - k * k;
            if (_light != null) _light.intensity = _lightPeak * fade;
            if (_mesh != null)
            {
                for (int i = 0; i < _colors.Length; i++) _colors[i] = _base[i] * fade;
                _mesh.colors = _colors;
                transform.localScale = Vector3.one * Mathf.Lerp(_grow0, _grow1, 1f - (1f - k) * (1f - k));
                if (_spin != 0f) transform.Rotate(0f, _spin * Time.deltaTime * (1f - k) * 6f, 0f, Space.Self);
            }
            if (k >= 1f) Destroy(gameObject);
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
