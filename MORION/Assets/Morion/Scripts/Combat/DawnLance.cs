using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The ultimate's blow on each foe: as the bloom's petals reach it, a lance of light falls from the sky onto it
    // (three crossed upright blades, so it reads from any side), flashes wide where it lands and thins away, while a
    // flower of light petals opens flat on the ground beneath it, turning a little, then fades. Two-sided, additive
    // telegraph material, game time. Numbers: HitFeelData.Lance.
    public class DawnLance : MonoBehaviour
    {
        HitFeelData _d;
        Transform _lance, _flower;
        Mesh _lanceMesh, _flowerMesh;
        Color[] _lanceBase, _flowerBase, _lanceCol, _flowerCol;
        Color _color, _core;
        float _age;
        bool _landed;

        public static int Spawned { get; private set; }
        public static DawnLance Last { get; private set; }
        public float Age => _age;
        public bool Landed => _landed;
        public float OpenShown { get; private set; }
        public float WidthShown { get; private set; }
        public int Petals { get; private set; }

        // How far down the lance has come (0 = still above, 1 = at the ground).
        public static float FallAt(float t, HitFeelData D) => Mathf.Clamp01(t / Mathf.Max(0.005f, D.LanceStrike));

        // Lance width (x LanceWidth): full while falling, flashes wide as it lands, then thins to nothing.
        public static float WidthAt(float t, HitFeelData D)
        {
            float s = Mathf.Max(0.005f, D.LanceStrike);
            if (t < s) return 1f;
            float k = Mathf.Clamp01((t - s) / Mathf.Max(0.01f, D.LanceLinger));
            float flash = Mathf.Max(1f, D.LanceFlash);
            return k < 0.2f ? Mathf.Lerp(flash, 1f, k / 0.2f) : Mathf.Lerp(1f, 0f, (k - 0.2f) / 0.8f);
        }

        // Flower: how open (0..1, eased) and how bright (0..1).
        public static float OpenAt(float t, HitFeelData D)
        {
            float k = Mathf.Clamp01((t - D.LanceStrike) / Mathf.Max(0.01f, D.LanceBloom));
            return 1f - (1f - k) * (1f - k) * (1f - k);
        }

        public static float FlowerFadeAt(float t, HitFeelData D)
        {
            float start = D.LanceStrike + D.LanceBloom;
            if (t <= start) return 1f;
            float k = Mathf.Clamp01((t - start) / Mathf.Max(0.01f, D.LanceBloomFade));
            return 1f - k * k;
        }

        public static float Life(HitFeelData D) => D.LanceStrike + Mathf.Max(D.LanceLinger, D.LanceBloom + D.LanceBloomFade);

        public static DawnLance Spawn(Vector3 at, Color color, Color core)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.LanceEnabled) return null;
            var go = new GameObject("DawnLance");
            go.transform.position = at;
            var l = go.AddComponent<DawnLance>();
            l.Build(D, color, core);
            Spawned++;
            Last = l;
            return l;
        }

        void Build(HitFeelData D, Color color, Color core)
        {
            _d = D; _color = color; _core = core;
            _lanceMesh = Blades(out _lanceBase);
            _flowerMesh = Flower(D, out _flowerBase);
            Petals = Mathf.Clamp(D.LancePetals, 0, 16);
            _lanceCol = new Color[_lanceBase.Length]; _flowerCol = new Color[_flowerBase.Length];
            _lance = Part("Lance", _lanceMesh);
            _flower = Part("Flower", _flowerMesh);
            _flower.localPosition = Vector3.up * 0.04f;
            Step();
        }

        // Three upright blades crossed at 60 degrees, unit width and height (0..1 up), bright down the middle,
        // brightest near the foot and gone at the top.
        static Mesh Blades(out Color[] baseCol)
        {
            float[] hs = { 0f, 0.15f, 1f };
            float[] ws = { 1f, 0.9f, 0f };
            var v = new System.Collections.Generic.List<Vector3>();
            var c = new System.Collections.Generic.List<Color>();
            var t = new System.Collections.Generic.List<int>();
            for (int b = 0; b < 3; b++)
            {
                var side = Quaternion.Euler(0f, b * 60f, 0f) * Vector3.right * 0.5f;
                int o = v.Count;
                for (int r = 0; r < hs.Length; r++)
                {
                    v.Add(-side + Vector3.up * hs[r]); c.Add(Color.white * 0f);
                    v.Add(Vector3.up * hs[r]); c.Add(Color.white * ws[r]);
                    v.Add(side + Vector3.up * hs[r]); c.Add(Color.white * 0f);
                }
                for (int r = 0; r < hs.Length - 1; r++)
                    for (int k = 0; k < 2; k++)
                    {
                        int a0 = o + r * 3 + k, a1 = a0 + 1, c0 = a0 + 3, c1 = a1 + 3;
                        t.AddRange(new[] { a0, c0, c1, a0, c1, a1 });
                    }
            }
            var m = new Mesh { name = "DawnLanceBlades" };
            m.SetVertices(v); m.SetColors(c); m.uv = new Vector2[v.Count];
            m.SetTriangles(MeshSides.Both(t), 0);
            m.RecalculateBounds(); m.MarkDynamic();
            baseCol = c.ToArray();
            return m;
        }

        // Flat petals lying out from the middle (unit length along the petal, width per data), bright at their base.
        static Mesh Flower(HitFeelData D, out Color[] baseCol)
        {
            int n = Mathf.Clamp(D.LancePetals, 0, 16), segs = 8;
            float w = D.LancePetalLength > 0.01f ? D.LancePetalWidth / D.LancePetalLength : 0.3f;
            var v = new System.Collections.Generic.List<Vector3>();
            var c = new System.Collections.Generic.List<Color>();
            var t = new System.Collections.Generic.List<int>();
            for (int p = 0; p < n; p++)
            {
                var rot = Quaternion.Euler(0f, p * 360f / Mathf.Max(1, n), 0f);
                int o = v.Count;
                for (int s = 0; s <= segs; s++)
                {
                    float k = s / (float)segs, half = Mathf.Sin(k * Mathf.PI) * 0.5f * w;
                    float bright = Mathf.Lerp(1f, 0.25f, k);
                    v.Add(rot * new Vector3(-half, 0f, k)); c.Add(Color.white * bright * 0.2f);
                    v.Add(rot * new Vector3(0f, 0f, k)); c.Add(Color.white * bright);
                    v.Add(rot * new Vector3(half, 0f, k)); c.Add(Color.white * bright * 0.2f);
                }
                for (int s = 0; s < segs; s++)
                    for (int k = 0; k < 2; k++)
                    {
                        int a0 = o + s * 3 + k, a1 = a0 + 1, c0 = a0 + 3, c1 = a1 + 3;
                        t.AddRange(new[] { a0, c0, c1, a0, c1, a1 });
                    }
            }
            var m = new Mesh { name = "DawnLanceFlower" };
            m.SetVertices(v); m.SetColors(c); m.uv = new Vector2[v.Count];
            m.SetTriangles(MeshSides.Both(t), 0);
            m.RecalculateBounds(); m.MarkDynamic();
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
            if (_age >= Life(_d)) { Destroy(gameObject); return; }
            Step();
        }

        void Step()
        {
            var D = _d;
            float fall = FallAt(_age, D), w = WidthAt(_age, D);
            WidthShown = w;
            float H = Mathf.Max(0.5f, D.LanceHeight);
            // the falling lance: its foot comes down from the sky; once landed it stands full height
            float foot = (1f - fall) * H;
            _lance.localPosition = Vector3.up * foot;
            _lance.localScale = new Vector3(Mathf.Max(0.001f, D.LanceWidth * w), Mathf.Max(0.05f, H - foot), Mathf.Max(0.001f, D.LanceWidth * w));
            float lb = D.LanceBrightness * Mathf.Clamp01(w);
            var outer = _color * lb;
            var mid = Color.Lerp(_core, Color.white, 0.5f) * lb * 1.3f;
            float coreShare = D.LanceWidth > 0.01f ? Mathf.Clamp01(D.LanceCore / D.LanceWidth) : 0.3f;
            for (int i = 0; i < _lanceCol.Length; i++)
            {
                float b = _lanceBase[i].r;
                _lanceCol[i] = Color.Lerp(outer, mid, coreShare) * b;
            }
            _lanceMesh.colors = _lanceCol;

            float open = OpenAt(_age, D), ff = FlowerFadeAt(_age, D);
            OpenShown = open;
            float len = Mathf.Max(0.001f, D.LancePetalLength * open);
            _flower.localScale = new Vector3(len, 1f, len);
            _flower.localRotation = Quaternion.Euler(0f, D.LanceTurn * open, 0f);
            var fc = Color.Lerp(_color, _core, 0.4f) * (D.LanceBrightness * 0.8f * ff * (open > 0f ? 1f : 0f));
            for (int i = 0; i < _flowerCol.Length; i++) _flowerCol[i] = fc * _flowerBase[i].r;
            _flowerMesh.colors = _flowerCol;

            if (!_landed && fall >= 1f)
            {
                _landed = true;
                CombatFx.ImpactLight(transform.position + Vector3.up * 0.8f, _core, D.LanceLight);
            }
        }

        void OnDestroy()
        {
            if (_lanceMesh != null) Destroy(_lanceMesh);
            if (_flowerMesh != null) Destroy(_flowerMesh);
            if (Last == this) Last = null;
        }
    }
}
