using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The shadow strike's landing: two blade strokes are cut across the creature in an X, the second a moment after
    // the first. Each stroke is a thin lens (pointed at both ends, bright down its middle) standing upright across
    // her line of attack, so the follow camera behind her sees it face on. It is drawn from one end to the other
    // with a white-hot head, holds, then fades while it widens. When the second stroke finishes, sparks fly out
    // from the crossing. Two-sided, additive telegraph material, game time. Numbers: HitFeelData.Shadow.
    public class ShadowCross : MonoBehaviour
    {
        const int Segs = 18;
        HitFeelData _d;
        Mesh[] _mesh = new Mesh[2];
        Transform[] _stroke = new Transform[2];
        Color[] _col;
        Color _color;
        float _age;
        bool _sparked;

        public static int Spawned { get; private set; }
        public static ShadowCross Last { get; private set; }
        public float Age => _age;
        public bool Sparked => _sparked;
        public float RevealShown(int i) => RevealAt(_age, i, _d);

        // How much of stroke i (0 or 1) has been cut (0..1).
        public static float RevealAt(float t, int i, HitFeelData D)
        {
            float start = i == 0 ? 0f : Mathf.Max(0f, D.ShadowGap);
            return Mathf.Clamp01((t - start) / Mathf.Max(0.01f, D.ShadowStroke));
        }

        // Brightness of stroke i (0..1): full while cut and held, then it fades out.
        public static float FadeAt(float t, int i, HitFeelData D)
        {
            float start = (i == 0 ? 0f : Mathf.Max(0f, D.ShadowGap)) + D.ShadowStroke + D.ShadowHold;
            if (t <= start) return 1f;
            float k = Mathf.Clamp01((t - start) / Mathf.Max(0.01f, D.ShadowFade));
            return 1f - k * k;
        }

        public static float Life(HitFeelData D) => Mathf.Max(0f, D.ShadowGap) + D.ShadowStroke + D.ShadowHold + D.ShadowFade;

        public static ShadowCross Spawn(Vector3 at, Vector3 along, Color color)
        {
            var hf = HitFeedback.Instance;
            var D = hf != null ? hf.Data : null;
            if (D == null || !D.ShadowEnabled) return null;
            along.y = 0f;
            if (along.sqrMagnitude < 1e-4f) along = Vector3.forward;
            var go = new GameObject("ShadowCross");
            go.transform.SetPositionAndRotation(at + Vector3.up * D.ShadowHeight, Quaternion.LookRotation(along.normalized));
            var sc = go.AddComponent<ShadowCross>();
            sc.Build(D, color);
            Spawned++;
            Last = sc;
            return sc;
        }

        void Build(HitFeelData D, Color color)
        {
            _d = D; _color = color;
            _col = new Color[(Segs + 1) * 3];
            var hf = HitFeedback.Instance;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Stroke" + i);
                go.transform.SetParent(transform, false);
                // upright across her line of attack, leaning left for the first stroke and right for the second
                go.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? D.ShadowTilt : -D.ShadowTilt);
                _mesh[i] = Lens(D);
                go.AddComponent<MeshFilter>().sharedMesh = _mesh[i];
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
                _stroke[i] = go.transform;
            }
            Step();
        }

        // A unit lens along local Y (-0.5..0.5) in the XY plane: three vertices across (edge, middle, edge).
        static Mesh Lens(HitFeelData D)
        {
            var v = new Vector3[(Segs + 1) * 3];
            var t = new int[Segs * 12];
            for (int s = 0; s <= Segs; s++)
            {
                float k = s / (float)Segs, y = k - 0.5f, w = Mathf.Sin(k * Mathf.PI) * 0.5f;
                v[s * 3] = new Vector3(-w, y, 0f);
                v[s * 3 + 1] = new Vector3(0f, y, 0f);
                v[s * 3 + 2] = new Vector3(w, y, 0f);
            }
            int n = 0;
            for (int s = 0; s < Segs; s++)
                for (int b = 0; b < 2; b++)
                {
                    int a0 = s * 3 + b, a1 = a0 + 1, c0 = a0 + 3, c1 = a1 + 3;
                    t[n++] = a0; t[n++] = c0; t[n++] = c1;
                    t[n++] = a0; t[n++] = c1; t[n++] = a1;
                }
            var m = new Mesh { name = "ShadowStroke" };
            m.vertices = v; m.colors = new Color[v.Length]; m.uv = new Vector2[v.Length];
            m.triangles = MeshSides.Both(t);
            m.RecalculateBounds();
            m.MarkDynamic();
            return m;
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
            for (int i = 0; i < 2; i++)
            {
                float reveal = RevealAt(_age, i, D), fade = FadeAt(_age, i, D);
                float widen = 1f + (D.ShadowSpread - 1f) * (1f - fade);
                _stroke[i].localScale = new Vector3(D.ShadowWidth * widen, D.ShadowLength, 1f);
                float bright = D.ShadowBrightness * fade;
                var mid = Color.Lerp(_color, Color.white, 0.35f) * bright;
                var head = Color.white * bright * 1.4f;
                for (int s = 0; s <= Segs; s++)
                {
                    float k = s / (float)Segs;
                    // cut from the top end down; a short white-hot head leads while it is being cut
                    float along = 1f - k;
                    float shown = reveal >= 1f || along <= reveal ? 1f : 0f;
                    float nearHead = reveal < 1f ? Mathf.Clamp01(1f - (reveal - along) / 0.15f) : 0f;
                    var c = Color.Lerp(mid, head, nearHead * shown) * shown;
                    _col[s * 3] = c * 0.15f;
                    _col[s * 3 + 1] = c;
                    _col[s * 3 + 2] = c * 0.15f;
                }
                _mesh[i].colors = _col;
            }
            if (!_sparked && RevealAt(_age, 1, D) >= 1f)
            {
                _sparked = true;
                var hf = HitFeedback.Instance;
                if (hf != null && D.ShadowSparks > 0) hf.Burst(transform.position, D.ShadowSparks, Color.Lerp(_color, Color.white, 0.5f));
            }
        }

        void OnDestroy()
        {
            for (int i = 0; i < 2; i++) if (_mesh[i] != null) Destroy(_mesh[i]);
            if (Last == this) Last = null;
        }
    }
}
