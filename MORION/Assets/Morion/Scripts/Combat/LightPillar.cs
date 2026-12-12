using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A healing skill's light: a column of light drops onto her from the sky. While it drops it is narrow and its
    // foot races down from above; once it lands it swells to full width and holds, then thins and fades, while
    // motes of light spiral up around her inside it. Two open cylinders (a wide soft shell and a bright core),
    // brightest at her feet and fading toward the sky, drawn two-sided with the additive telegraph material.
    // Follows her. Game time. Numbers: HitFeelData.Pillar.
    public class LightPillar : MonoBehaviour
    {
        HitFeelData _d;
        Transform _follow, _shell, _core;
        Mesh _shellMesh, _coreMesh;
        Color[] _shellBase, _coreBase, _shellCol, _coreCol;
        Color _color;
        float _age, _moteT;
        int _motes;

        public static int Spawned { get; private set; }
        public static LightPillar Last { get; private set; }
        public float Age => _age;
        public float WidthShown { get; private set; }
        public float FootShown { get; private set; }
        public int MotesThrown => _motes;

        // Width (0..1 of the radius), where its foot is (0 = at her feet, 1 = at the top) and brightness (0..1).
        public static float WidthAt(float t, HitFeelData D)
        {
            float drop = Mathf.Max(0.01f, D.PillarDrop), hold = Mathf.Max(0f, D.PillarHold), fade = Mathf.Max(0.01f, D.PillarFade);
            float share = Mathf.Clamp01(D.PillarDropShare);
            if (t < drop) return share;
            t -= drop;
            if (t < hold) { float k = Mathf.Clamp01(t / Mathf.Max(0.01f, hold * 0.5f)); return Mathf.Lerp(share, 1f, 1f - (1f - k) * (1f - k)); }
            t -= hold;
            return Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(t / fade));
        }

        public static float FootAt(float t, HitFeelData D)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.PillarDrop));
            return 1f - k * k;
        }

        public static float FadeAt(float t, HitFeelData D)
        {
            float start = D.PillarDrop + D.PillarHold;
            if (t <= start) return 1f;
            float k = Mathf.Clamp01((t - start) / Mathf.Max(0.01f, D.PillarFade));
            return 1f - k * k;
        }

        public static LightPillar Spawn(Transform follow, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.PillarEnabled || follow == null) return null;
            var go = new GameObject("LightPillar");
            go.transform.position = follow.position;
            var p = go.AddComponent<LightPillar>();
            p.Build(D, follow, color);
            Spawned++;
            Last = p;
            return p;
        }

        void Build(HitFeelData D, Transform follow, Color color)
        {
            _d = D; _follow = follow; _color = color;
            _shellMesh = Tube("PillarShell", D, out _shellBase, 0.55f);
            _coreMesh = Tube("PillarCore", D, out _coreBase, 1f);
            _shellCol = new Color[_shellBase.Length]; _coreCol = new Color[_coreBase.Length];
            _shell = Part("Shell", _shellMesh);
            _core = Part("Core", _coreMesh);
            Step();
        }

        // A unit open cylinder (radius 1, height 1), soft at both side edges of each face is not needed: brightness
        // runs from the foot (full) to the top (none), with a short soft rim at the very foot.
        static Mesh Tube(string name, HitFeelData D, out Color[] baseCol, float strength)
        {
            int sides = Mathf.Clamp(D.PillarSides, 6, 48);
            float[] hs = { 0f, 0.06f, 0.35f, 1f };
            float[] ws = { 0.5f, 1f, 0.55f, 0f };
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int r = 0; r < hs.Length; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a), hs[r], Mathf.Sin(a)));
                    c.Add(Color.white * (ws[r] * strength));
                }
            int row = sides + 1;
            for (int r = 0; r < hs.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = r * row + s, b0 = (r + 1) * row + s;
                    t.AddRange(new[] { a0, b0, b0 + 1, a0, b0 + 1, a0 + 1 });
                }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(MeshSides.Both(t), 0);
            m.uv = new Vector2[v.Count];
            m.RecalculateBounds();
            m.MarkDynamic();
            baseCol = c.ToArray();
            return m;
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
            if (_age >= _d.PillarDrop + _d.PillarHold + _d.PillarFade || _follow == null) { Destroy(gameObject); return; }
            transform.position = _follow.position;
            Step();
        }

        void Step()
        {
            var D = _d;
            float w = WidthAt(_age, D), foot = FootAt(_age, D), fade = FadeAt(_age, D);
            WidthShown = w; FootShown = foot;
            float H = Mathf.Max(0.5f, D.PillarHeight);
            float y0 = foot * H;
            float len = Mathf.Max(0.05f, H - y0);
            _shell.localPosition = new Vector3(0f, y0, 0f);
            _shell.localScale = new Vector3(D.PillarRadius * w, len, D.PillarRadius * w);
            _core.localPosition = new Vector3(0f, y0, 0f);
            _core.localScale = new Vector3(D.PillarCore * Mathf.Lerp(1f, w, 0.5f), len, D.PillarCore * Mathf.Lerp(1f, w, 0.5f));
            // a flash as it lands
            float land = _age >= D.PillarDrop ? Mathf.Clamp01(1f - (_age - D.PillarDrop) / 0.12f) : 0f;
            float bright = D.PillarBrightness * fade * (1f + land);
            var shellC = _color * bright;
            var coreC = Color.Lerp(_color, Color.white, 0.6f) * bright;
            for (int i = 0; i < _shellCol.Length; i++) _shellCol[i] = shellC * _shellBase[i].r;
            for (int i = 0; i < _coreCol.Length; i++) _coreCol[i] = coreC * _coreBase[i].r;
            _shellMesh.colors = _shellCol;
            _coreMesh.colors = _coreCol;

            // motes spiral up inside it once it has landed
            if (_age >= D.PillarDrop && _motes < D.PillarMotes)
            {
                _moteT -= Time.deltaTime;
                var hf = HitFeedback.Instance;
                while (_moteT <= 0f && _motes < D.PillarMotes)
                {
                    _moteT += Mathf.Max(0.005f, D.PillarMoteEvery);
                    float a = _motes * 2.4f;
                    var p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * D.PillarRadius * 0.6f + Vector3.up * (0.2f + 0.12f * _motes);
                    if (hf != null) hf.Burst(p, 1, Color.Lerp(_color, Color.white, 0.4f));
                    _motes++;
                }
            }
        }

        void OnDestroy()
        {
            if (_shellMesh != null) Destroy(_shellMesh);
            if (_coreMesh != null) Destroy(_coreMesh);
            if (Last == this) Last = null;
        }
    }
}
