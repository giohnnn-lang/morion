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

        // Sweep mode (LookProfile.SlashSweepEnabled): each vertex knows where it sits along the arc (0 = tail,
        // 1 = leading edge). The lit part runs from a tail cut up to a head that sweeps across in SlashReveal,
        // brightest at the head; then the tail cut runs after it until the arc is gone.
        float[] _along;
        Color[] _unit;
        float _reveal, _tailStart, _tailSoft;
        public bool Sweeping => _along != null;
        public float Head { get; private set; }
        public float TailCut { get; private set; }
        public int LitVertices { get; private set; }
        public float Life => _life;

        public static CombatFx Slash(Transform owner, int comboStep)
        {
            var L = Morion.UiSkin.Look;
            if (L.SlashSweepEnabled) return SweepSlash(owner, comboStep, L);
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
            return fx;
        }

        static CombatFx SweepSlash(Transform owner, int comboStep, Morion.Data.LookProfile L)
        {
            bool finisher = comboStep == 2;
            float dir = comboStep == 1 ? -1f : 1f;
            float sweep = finisher ? L.SlashFinisherSweep : L.SlashSweep;
            float outer = Mathf.Max(0.3f, finisher ? L.SlashFinisherOuter : L.SlashOuter);
            float wantW = L.SlashWidth, bright = Mathf.Max(0f, L.SlashBrightness);
            var baseColor = finisher ? L.SlashFinisherColor : L.SlashColor;
            float life = Mathf.Max(0.08f, L.SlashLife) * (finisher ? Mathf.Max(1f, L.SlashFinisherLife) : 1f);
            var weapon = WeaponSlash.WeaponOf(owner);   // WEAPON_SLASHSTYLE: the weapon in her hand shapes the arc
            WeaponSlash.Shape(L, weapon, finisher, ref sweep, ref outer, ref wantW, ref baseColor, ref bright, ref life, out int glints, out var glintColor);
            WeaponSlash.Moonlight(L, weapon, WeaponSlash.NightNow, ref bright, ref life);   // WEAPON_MOONLIGHT: a moon blade shines brighter at night
            WeaponSlash.TemperArc(L, WeaponSlash.HeatOf(owner), ref baseColor, ref bright, ref life);   // WEAPON_TEMPERARC: a heated iron blade sweeps ember orange
            WeaponSlash.LuckGlint(L, WeaponSlash.LuckReadyOf(owner), ref baseColor, ref bright, ref life);   // WEAPON_LUCKGLINT: the wooden sword's lucky swing sweeps gold
            outer = Mathf.Max(0.3f, outer);
            float bandW = Mathf.Clamp(wantW, 0.05f, outer - 0.05f);
            var color = baseColor * bright;
            var edge = Color.Lerp(color, Color.white * bright, Mathf.Clamp01(L.SlashEdgeWhite)) * 0.9f;
            WeaponSlash.Note(weapon, sweep, outer, bandW, bright, life, baseColor, glints);

            const int N = 32;
            var v = new Vector3[(N + 1) * 3];
            var unit = new Color[v.Length];
            var along = new float[v.Length];
            var tris = new int[N * 24];
            for (int i = 0; i <= N; i++)
            {
                float k = i / (float)N;
                float a = (-sweep * 0.5f + sweep * k) * dir * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                // fuller in the middle of the swing, thin at both ends
                float width = Mathf.Sin(k * Mathf.PI * 0.85f + 0.1f) * bandW;
                v[i * 3] = radial * (outer - width);
                v[i * 3 + 1] = radial * (outer - 0.12f);
                v[i * 3 + 2] = radial * outer;
                if (L.SlashAlphaBlend)
                {
                    unit[i * 3] = new Color(color.r, color.g, color.b, 0f);
                    unit[i * 3 + 1] = new Color(color.r, color.g, color.b, L.SlashBodyAlpha);
                    unit[i * 3 + 2] = new Color(edge.r, edge.g, edge.b, L.SlashEdgeAlpha);
                }
                else { unit[i * 3] = Color.black; unit[i * 3 + 1] = color; unit[i * 3 + 2] = edge; }
                along[i * 3] = along[i * 3 + 1] = along[i * 3 + 2] = k;
            }
            int t = 0;
            for (int i = 0; i < N; i++)
                for (int band = 0; band < 2; band++)
                {
                    int a = i * 3 + band, b = a + 1, d = a + 3, e = a + 4;
                    tris[t++] = a; tris[t++] = d; tris[t++] = b; tris[t++] = b; tris[t++] = d; tris[t++] = e;
                    tris[t++] = a; tris[t++] = b; tris[t++] = d; tris[t++] = b; tris[t++] = e; tris[t++] = d;
                }

            var go = new GameObject("SlashFx");
            go.transform.position = owner.position + Vector3.up * 0.75f;
            go.transform.rotation = owner.rotation * Quaternion.Euler(finisher ? 0f : 8f, 0f, -14f * dir);
            var fx = go.AddComponent<CombatFx>();
            fx.Build(v, new Color[v.Length], tris, life);
            fx._unit = unit; fx._along = along;
            if (L.SlashAlphaBlend)
            {
                var am = AlphaMaterial();
                if (am != null) { fx.GetComponent<MeshRenderer>().sharedMaterial = am; fx._alpha = true; }
            }
            fx._reveal = Mathf.Clamp(L.SlashReveal, 0.01f, life * 0.8f);
            fx._tailStart = Mathf.Clamp01(L.SlashTailStart); fx._tailSoft = Mathf.Clamp(L.SlashTailSoft, 0.05f, 1f);
            fx._grow0 = 0.94f; fx._grow1 = 1.06f; fx._spin = 0f;   // the sweep itself carries the motion now
            fx.Sweep(0f);
            WeaponSlash.Sparkle(go.transform, outer, sweep, dir, glints, glintColor);
            WeaponSlash.RainFlick(L, go.transform, outer, sweep, dir, finisher, WeaponSlash.HeatOf(owner));   // WEAPON_RAINFLICK: in rain the wet blade flings water off the arc
            return fx;
        }

        // The spark material with straight alpha blending (same shader and keywords, only the blend state changes,
        // so no extra shader variant is needed in the build).
        bool _alpha;
        static Material _alphaMat;
        static Material AlphaMaterial()
        {
            if (_alphaMat != null) return _alphaMat;
            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || hf.Data.SparkMaterial == null) return null;
            _alphaMat = new Material(hf.Data.SparkMaterial) { name = "SlashAlpha" };
            _alphaMat.SetFloat("_Blend", 0f);
            _alphaMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _alphaMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _alphaMat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            _alphaMat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return _alphaMat;
        }

        // Self-test: light the arc as it would be at this age (does not move its clock).
        public int SampleForTest(float age) { if (_along != null) Sweep(age); return LitVertices; }

        void Sweep(float age)
        {
            float head = Mathf.Clamp01(age / _reveal);
            // ease out: fast start, settles onto the end of the arc
            head = 1f - (1f - head) * (1f - head);
            float after = Mathf.Clamp01((age - _reveal) / Mathf.Max(0.01f, _life - _reveal));
            float tail = Mathf.Clamp01((after - _tailStart) / Mathf.Max(0.01f, 1f - _tailStart));
            tail = tail * tail * (3f - 2f * tail);
            float cut = Mathf.Lerp(-_tailSoft, 1f, tail);   // starts below 0 so the whole revealed arc is lit at first
            Head = head; TailCut = Mathf.Clamp01(cut);
            int lit = 0;
            for (int i = 0; i < _colors.Length; i++)
            {
                float k = _along[i];
                float w = 0f;
                if (k <= head + 1e-4f && k > cut)
                {
                    float fromTail = Mathf.Clamp01((k - cut) / _tailSoft);
                    float toHead = head - k;
                    w = fromTail * fromTail * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(toHead * 2.2f));
                }
                var u = _unit[i];
                _colors[i] = _alpha ? new Color(u.r, u.g, u.b, u.a * w) : u * w;
                if (w > 0.02f && (_alpha ? u.a : u.maxColorComponent) > 0f) lit++;
            }
            LitVertices = lit;
            _mesh.colors = _colors;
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
            if (_mesh != null && _along != null)
            {
                Sweep(_age);
                transform.localScale = Vector3.one * Mathf.Lerp(_grow0, _grow1, 1f - (1f - k) * (1f - k));
            }
            else if (_mesh != null)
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
