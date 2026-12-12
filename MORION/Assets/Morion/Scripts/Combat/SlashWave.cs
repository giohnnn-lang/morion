using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A sword skill's impact: a glowing crescent flies forward from her blade at waist height, its bright edge
    // in front, widening as it goes, then fades; the ground under its path keeps a thin glowing scar for a
    // moment. Two meshes, additive telegraph material, skill colour, game time. Numbers: HitFeelData.Wave.
    public class SlashWave : MonoBehaviour
    {
        const int N = 30;
        HitFeelData _d;
        Transform _wave, _scar;
        Mesh _waveMesh, _scarMesh;
        Color[] _waveBase, _waveCol, _scarBase, _scarCol;
        Vector3 _from, _dir;
        Color _color;
        float _age;

        public static int Spawned { get; private set; }
        public static SlashWave Last { get; private set; }
        public float Age => _age;
        public float TravelShown { get; private set; }
        public Vector3 WavePosition => _wave != null ? _wave.position : transform.position;
        public bool ScarShown { get; private set; }

        // 0..1 along its flight t seconds in (eases out), and its brightness (0..1).
        public static float TravelAt(float t, HitFeelData D)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, D.WaveFly));
            return 1f - (1f - k) * (1f - k) * (1f - k);
        }

        public static float FadeAt(float t, HitFeelData D)
        {
            float fly = Mathf.Max(0.01f, D.WaveFly);
            if (t <= fly) return 1f;
            return Mathf.Clamp01(1f - (t - fly) / Mathf.Max(0.01f, D.WaveFade));
        }

        public static SlashWave Spawn(Vector3 feet, Vector3 forward, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.WaveEnabled) return null;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            var go = new GameObject("SlashWave");
            go.transform.position = feet;
            var w = go.AddComponent<SlashWave>();
            w.Build(D, feet, forward.normalized, color);
            Spawned++;
            Last = w;
            return w;
        }

        void Build(HitFeelData D, Vector3 feet, Vector3 dir, Color color)
        {
            _d = D; _from = feet; _dir = dir; _color = color;
            transform.rotation = Quaternion.LookRotation(dir);
            // crescent in the XZ plane, bowing forward (+Z): bright thin front edge, fading toward the back
            var v = new Vector3[(N + 1) * 3];
            var c = new Color[v.Length];
            var t = new int[N * 12];
            float arc = D.WaveArc * Mathf.Deg2Rad;
            for (int i = 0; i <= N; i++)
            {
                float k = i / (float)N;
                float a = -arc * 0.5f + arc * k;
                var radial = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a) - 1f);   // the middle of the front edge sits at the origin
                float taper = Mathf.Sin(k * Mathf.PI);
                float th = Mathf.Max(0.02f, D.WaveThickness) * taper;
                var inward = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a));
                v[i * 3] = radial;                            // front edge
                v[i * 3 + 1] = radial + inward * th * 0.25f;
                v[i * 3 + 2] = radial + inward * th;          // trailing edge
                c[i * 3] = Color.white * taper;
                c[i * 3 + 1] = new Color(0.8f, 0.8f, 0.8f, 1f) * taper;
                c[i * 3 + 2] = Color.black;
            }
            int ti = 0;
            for (int i = 0; i < N; i++)
                for (int band = 0; band < 2; band++)
                {
                    int a0 = i * 3 + band, b0 = (i + 1) * 3 + band;
                    t[ti++] = a0; t[ti++] = b0; t[ti++] = b0 + 1;
                    t[ti++] = a0; t[ti++] = b0 + 1; t[ti++] = a0 + 1;
                }
            _waveMesh = MakeMesh("SlashWave", v, c, t);
            _waveBase = c; _waveCol = new Color[c.Length];
            _wave = Part("Wave", _waveMesh);

            // scar: a thin strip from 0..1 along +Z, soft at the sides and both ends
            var sv = new Vector3[12]; var sc = new Color[12];
            float[] xs = { -0.5f, 0f, 0.5f }; float[] zs = { 0f, 0.15f, 0.85f, 1f };
            for (int r = 0; r < 4; r++)
                for (int q = 0; q < 3; q++)
                {
                    sv[r * 3 + q] = new Vector3(xs[q], 0f, zs[r]);
                    float end = r == 0 || r == 3 ? 0f : 1f;
                    sc[r * 3 + q] = Color.white * (q == 1 ? end : 0f);
                }
            var st = new int[3 * 2 * 6]; int si = 0;
            for (int r = 0; r < 3; r++)
                for (int q = 0; q < 2; q++)
                {
                    int a0 = r * 3 + q, b0 = (r + 1) * 3 + q;
                    st[si++] = a0; st[si++] = b0; st[si++] = b0 + 1;
                    st[si++] = a0; st[si++] = b0 + 1; st[si++] = a0 + 1;
                }
            _scarMesh = MakeMesh("SlashScar", sv, sc, st);
            _scarBase = sc; _scarCol = new Color[sc.Length];
            _scar = Part("Scar", _scarMesh);
            _scar.localPosition = new Vector3(0f, 0.04f, D.WaveStart);
            Step();
        }

        static Mesh MakeMesh(string name, Vector3[] v, Color[] c, int[] t)
        {
            var m = new Mesh { name = name };
            m.vertices = v; m.colors = c; m.uv = new Vector2[v.Length]; m.triangles = MeshSides.Both(t);
            m.RecalculateBounds();
            m.MarkDynamic();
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
            float life = Mathf.Max(_d.WaveFly + _d.WaveFade, _d.WaveScarSeconds);
            if (_age >= life) { Destroy(gameObject); return; }
            Step();
        }

        void Step()
        {
            var D = _d;
            float k = TravelAt(_age, D);
            TravelShown = k;
            float z = D.WaveStart + D.WaveDistance * k;
            float fade = FadeAt(_age, D);
            bool waveOn = fade > 0f;
            if (_wave.gameObject.activeSelf != waveOn) _wave.gameObject.SetActive(waveOn);
            if (waveOn)
            {
                float s = Mathf.Max(0.1f, D.WaveRadius) * (1f + D.WaveGrow * k);
                _wave.localPosition = new Vector3(0f, D.WaveHeight, z);
                _wave.localScale = new Vector3(s, 1f, s);
                float bright = D.WaveBrightness * fade;
                var edge = Color.Lerp(_color, Color.white, 0.55f);
                for (int i = 0; i < _waveCol.Length; i++)
                    _waveCol[i] = (i % 3 == 0 ? edge : _color) * _waveBase[i].r * bright;
                _waveMesh.colors = _waveCol;
            }
            // the scar runs behind the wave and lingers
            float len = Mathf.Max(0.05f, z - D.WaveStart);
            float scarFade = Mathf.Clamp01(1f - _age / Mathf.Max(0.05f, D.WaveScarSeconds));
            scarFade *= scarFade;
            _scar.localScale = new Vector3(Mathf.Max(0.02f, D.WaveScarWidth), 1f, len);
            ScarShown = scarFade > 0.01f;
            var sc = _color * (D.WaveScarBrightness * scarFade);
            for (int i = 0; i < _scarCol.Length; i++) _scarCol[i] = sc * _scarBase[i].r;
            _scarMesh.colors = _scarCol;
        }

        void OnDestroy()
        {
            if (_waveMesh != null) Destroy(_waveMesh);
            if (_scarMesh != null) Destroy(_scarMesh);
            if (Last == this) Last = null;
        }
    }
}
