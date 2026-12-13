using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // UI_CHARGEGAUGE: while she winds up a charged slash, a thin ring of light lies on the ground around her feet
    // and fills clockwise from the front as the charge grows (a faint track shows the rest). When it is full the
    // ring pops a little larger and then breathes brighter and dimmer, so "let go now" reads without looking at
    // the HUD. Letting go, or a short hold, fades it out. One small mesh, additive, vertex colours; it stays flat
    // on the ground whatever she does. Numbers: HeroineMotionProfile.ChargeGauge.
    public partial class PlayerController
    {
        const int GaugeSegs = 48;
        Transform _gauge;
        Mesh _gaugeMesh;
        Color[] _gaugeCol;
        float _gaugeA, _gaugePop;
        bool _gaugeWasFull;
        public bool GaugeShown => _gauge != null && _gauge.gameObject.activeSelf;
        public int GaugeLitSegments { get; private set; }
        public float GaugeAlphaNow => _gaugeA;
        public float GaugeScaleNow => _gauge != null ? _gauge.localScale.x : 0f;
        public int GaugeFulls { get; private set; }

        // Rules: how many of `segs` segments are lit at a charge level; the full ring's breathing (0..1).
        public static int GaugeLit(float level, int segs) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(level) * segs + 1e-4f), 0, Mathf.Max(0, segs));
        public static float GaugeBreath(float t, float hz) => 0.5f + 0.5f * Mathf.Sin(t * Mathf.Max(0f, hz) * Mathf.PI * 2f);

        partial void StepChargeGauge(float dt)
        {
            var P = MP;
            float level = P.ChargeGaugeEnabled ? ChargeLevel : 0f;
            float target = level > 0f ? 1f : 0f;
            float rate = level > 0f ? 18f : Mathf.Max(0.5f, P.ChargeGaugeFadeRate);
            _gaugeA = Mathf.MoveTowards(_gaugeA, target, rate * dt);
            if (_gaugeA <= 0f && level <= 0f)
            {
                if (_gauge != null && _gauge.gameObject.activeSelf) _gauge.gameObject.SetActive(false);
                _gaugeWasFull = false; GaugeLitSegments = 0;
                return;
            }
            if (_gauge == null && !BuildGauge(P)) return;
            if (!_gauge.gameObject.activeSelf) _gauge.gameObject.SetActive(true);
            bool full = level >= 1f;
            if (full && !_gaugeWasFull) { GaugeFulls++; _gaugePop = 1f; }
            _gaugeWasFull = full;
            _gaugePop = Mathf.MoveTowards(_gaugePop, 0f, dt / Mathf.Max(0.05f, P.ChargeGaugePopSeconds));

            // flat on the ground at her feet, front of the ring toward her facing
            Vector3 fwd = transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            _gauge.SetPositionAndRotation(transform.position + Vector3.up * 0.06f, Quaternion.LookRotation(fwd.normalized, Vector3.up));
            float pop = _gaugePop * _gaugePop;
            float s = 1f + Mathf.Max(0f, P.ChargeGaugePop) * pop;
            _gauge.localScale = new Vector3(s, 1f, s);

            if (level > 0f) GaugeLitSegments = GaugeLit(level, GaugeSegs);
            float glow = full ? Mathf.Lerp(P.ChargeGaugeBreathLow, 1f, GaugeBreath(Time.time, P.ChargeGaugeBreathHz)) + pop : 1f;
            Color on = P.ChargeColor * (P.ChargeGaugeBright * glow);
            Color off = P.ChargeColor * P.ChargeGaugeTrack;
            for (int i = 0; i < GaugeSegs; i++)
            {
                Color c = (i < GaugeLitSegments ? on : off) * _gaugeA;
                c.a = 1f;
                int v = i * 4;
                _gaugeCol[v] = _gaugeCol[v + 1] = _gaugeCol[v + 2] = _gaugeCol[v + 3] = c;
            }
            _gaugeMesh.colors = _gaugeCol;
        }

        bool BuildGauge(HeroineMotionProfile P)
        {
            var mat = GaugeMat();
            if (mat == null) return false;
            float r1 = Mathf.Max(0.1f, P.ChargeGaugeRadius), r0 = Mathf.Max(0.02f, r1 - Mathf.Max(0.01f, P.ChargeGaugeWidth));
            float gap = Mathf.Clamp01(P.ChargeGaugeGap);
            var v = new Vector3[GaugeSegs * 4];
            var tris = new int[GaugeSegs * 6];
            _gaugeCol = new Color[v.Length];
            float step = Mathf.PI * 2f / GaugeSegs;
            for (int i = 0; i < GaugeSegs; i++)
            {
                // clockwise from the front (+Z), each segment a quad with a small gap after it
                float a0 = i * step, a1 = (i + 1f - gap) * step;
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                int k = i * 4;
                v[k] = d0 * r0; v[k + 1] = d0 * r1; v[k + 2] = d1 * r0; v[k + 3] = d1 * r1;
                int t = i * 6;
                tris[t] = k; tris[t + 1] = k + 1; tris[t + 2] = k + 2; tris[t + 3] = k + 2; tris[t + 4] = k + 1; tris[t + 5] = k + 3;
            }
            _gaugeMesh = new Mesh { name = "ChargeGauge", vertices = v, uv = new Vector2[v.Length], triangles = tris, colors = _gaugeCol };
            _gaugeMesh.bounds = new Bounds(Vector3.zero, new Vector3(r1 * 3f, 0.2f, r1 * 3f));
            var go = new GameObject("ChargeGauge");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _gaugeMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _gauge = go.transform;
            return true;
        }

        static Material _gaugeMat;
        static Material GaugeMat()
        {
            if (_gaugeMat != null) return _gaugeMat;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null && hf.Data.SparkMaterial != null) return _gaugeMat = hf.Data.SparkMaterial;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return null;
            _gaugeMat = new Material(sh) { name = "ChargeGauge" };
            _gaugeMat.SetFloat("_Surface", 1f);
            _gaugeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _gaugeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _gaugeMat.SetInt("_ZWrite", 0);
            _gaugeMat.renderQueue = 3000;
            return _gaugeMat;
        }

    }
}
