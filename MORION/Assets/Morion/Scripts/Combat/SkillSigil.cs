using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Anticipation for skills: while a skill winds up (its cast delay) a glowing circle in the skill's colour draws
    // itself under her feet: an outer ring, an inner ring and rune marks between them. It spins, tightens and
    // brightens as the cast builds, then flares out and fades the moment the skill goes off, throwing a few sparks.
    // Follows her (a dash carries it). Real time. Built from code (no assets). Tunables: HitFeelData.Sigil*.
    public class SkillSigil : MonoBehaviour
    {
        public static int Spawned { get; private set; }
        public static int Active { get; private set; }
        public static float LastRadius { get; private set; }

        public bool Flaring => _age >= _charge;
        public float ScaleShown => transform.localScale.x;
        public float GlowShown { get; private set; }

        Transform _follow;
        Mesh _mesh;
        Color[] _base, _cols;
        float _charge, _radius, _age, _spin;
        Color _color;
        bool _sparked;

        static HitFeelData _fallback;
        static HitFeelData F
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_fallback == null) _fallback = Resources.Load<HitFeelData>("MorionFeel/HitFeel");
                if (_fallback == null) _fallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _fallback;
            }
        }

        // ---- pure rules -----------------------------------------------------------------------------------------
        // Size of the sigil for a skill of this radius.
        public static float RadiusFor(float skillRadius, HitFeelData D)
            => Mathf.Clamp(Mathf.Max(0f, skillRadius) * D.SigilRadiusMul, D.SigilRadiusMin, Mathf.Max(D.SigilRadiusMin, D.SigilRadiusMax));

        // Scale (times the sigil radius) at `age` for a charge of `charge` seconds: tightens while charging, flares after.
        public static float ScaleAt(float age, float charge, HitFeelData D)
        {
            if (age < charge)
            {
                float k = Mathf.Clamp01(age / Mathf.Max(1e-3f, charge));
                return Mathf.Lerp(D.SigilStartScale, D.SigilEndScale, 1f - (1f - k) * (1f - k));
            }
            float f = Mathf.Clamp01((age - charge) / Mathf.Max(1e-3f, D.SigilFlareSeconds));
            return Mathf.Lerp(D.SigilEndScale, D.SigilFlareScale, 1f - (1f - f) * (1f - f));
        }

        // Glow 0..1: rises while charging (a quick fade-in at the very start), full at release, then fades out.
        public static float GlowAt(float age, float charge, HitFeelData D)
        {
            if (age < charge)
            {
                float k = Mathf.Clamp01(age / Mathf.Max(1e-3f, charge));
                float fadeIn = Mathf.Clamp01(age / 0.05f);
                return Mathf.Lerp(Mathf.Clamp01(D.SigilGlowFrom), 1f, k) * fadeIn;
            }
            float f = Mathf.Clamp01((age - charge) / Mathf.Max(1e-3f, D.SigilFlareSeconds));
            return (1f - f) * (1f - f);
        }

        // ---- spawn ----------------------------------------------------------------------------------------------
        public static SkillSigil Begin(Transform follow, Color color, float chargeSeconds, float skillRadius)
        {
            var D = F;
            if (!D.SigilEnabled || follow == null) return null;
            var go = new GameObject("SkillSigil");
            var s = go.AddComponent<SkillSigil>();
            s._follow = follow;
            s._charge = Mathf.Max(0.02f, chargeSeconds);
            s._radius = RadiusFor(skillRadius, D);
            s._color = color;
            LastRadius = s._radius;
            s.Build(D);
            s.Place(D);
            Spawned++;
            return s;
        }

        void Build(HitFeelData D)
        {
            // unit-radius sigil in local XZ; vertex colours carry the glow (additive particle material)
            var v = new System.Collections.Generic.List<Vector3>();
            var c = new System.Collections.Generic.List<Color>();
            var t = new System.Collections.Generic.List<int>();
            Band(v, c, t, 0.9f, 1f, 1f, 48);
            Band(v, c, t, 0.52f, 0.58f, 0.8f, 36);
            int ticks = Mathf.Clamp(D.SigilTicks, 0, 16);
            for (int i = 0; i < ticks; i++)
            {
                float a = i / (float)ticks * Mathf.PI * 2f;
                Vector3 r = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), s = new Vector3(r.z, 0f, -r.x);
                int b = v.Count;
                v.Add(r * 0.62f); v.Add(r * 0.75f + s * 0.06f); v.Add(r * 0.86f); v.Add(r * 0.75f - s * 0.06f);
                for (int k = 0; k < 4; k++) c.Add(Color.white * 0.9f);
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            _base = c.ToArray();
            _cols = new Color[_base.Length];
            _mesh = new Mesh { name = "SkillSigil" };
            _mesh.SetVertices(v);
            _mesh.colors = _base;
            _mesh.uv = new Vector2[v.Count];
            _mesh.SetTriangles(MeshSides.Both(t), 0);
            _mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (D.SparkMaterial != null) mr.sharedMaterial = D.SparkMaterial;
        }

        static void Band(System.Collections.Generic.List<Vector3> v, System.Collections.Generic.List<Color> c,
            System.Collections.Generic.List<int> t, float r0, float r1, float w, int n)
        {
            int b = v.Count;
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v.Add(d * r0); v.Add(d * r1);
                c.Add(Color.white * w * 0.6f); c.Add(Color.white * w);
            }
            for (int i = 0; i < n; i++)
            {
                int a = b + i * 2;
                t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }
        }

        void OnEnable() { Active++; }
        void OnDisable() { Active = Mathf.Max(0, Active - 1); }
        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        void Place(HitFeelData D)
        {
            if (_follow != null) transform.position = _follow.position + Vector3.up * D.SigilHeight;
            float sc = ScaleAt(_age, _charge, D) * _radius;
            transform.localScale = new Vector3(sc, 1f, sc);
            transform.rotation = Quaternion.Euler(0f, _spin, 0f);
            GlowShown = GlowAt(_age, _charge, D);
            Color tint = _color * Mathf.Max(0f, D.SigilBrightness) * GlowShown;
            tint.a = GlowShown;
            for (int i = 0; i < _base.Length; i++) _cols[i] = _base[i] * tint;
            _mesh.colors = _cols;
        }

        void Update()
        {
            var D = F;
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            float k = _age < _charge ? _age / _charge : 1f;
            _spin += D.SigilSpin * (0.5f + k) * dt;   // spins up as it builds
            if (!_sparked && _age >= _charge)
            {
                _sparked = true;
                var hf = HitFeedback.Instance;
                if (hf != null && D.SigilSparks > 0) hf.Burst(transform.position + Vector3.up * 0.3f, D.SigilSparks, _color);
            }
            Place(D);
            if (_age >= _charge + Mathf.Max(0.02f, D.SigilFlareSeconds)) Destroy(gameObject);
        }
    }
}
