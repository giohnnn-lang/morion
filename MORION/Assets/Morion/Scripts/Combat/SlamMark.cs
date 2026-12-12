using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The boss slam's warning: a circle on the ground where it will land, as wide as the hurt radius. The rim
    // shows at once; a soft disc grows from the middle out to the rim as the squat and the jump run out, with a
    // last brighten just before it lands. It follows her while the boss squats and stays put once it leaps. Same
    // colour and additive material as the other telegraphs. One per boss, built once, hidden between slams.
    public class SlamMark : MonoBehaviour
    {
        const int Seg = 48;
        MonsterAI _ai;
        Transform _fillT;
        Mesh _edge, _fill;
        Color[] _edgeBase, _fillBase, _edgeCol, _fillCol;
        float _fade;
        public bool Visible => _fade > 0.01f && transform.childCount > 0 && transform.GetChild(0).gameObject.activeSelf;
        public float FillShown { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        public static SlamMark For(MonsterAI ai)
        {
            var go = new GameObject("SlamMark");
            var m = go.AddComponent<SlamMark>();
            m._ai = ai;
            m.Build();
            return m;
        }

        void Build()
        {
            var root = new GameObject("Mark").transform;
            root.SetParent(transform, false);
            // rim: a unit-radius band, bright outside, dark inside; with short ticks pointing in
            var ev = new List<Vector3>(); var ec = new List<Color>(); var et = new List<int>();
            for (int i = 0; i <= Seg; i++)
            {
                float a = i * Mathf.PI * 2f / Seg;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ev.Add(d); ev.Add(d * 0.93f);
                ec.Add(Color.white); ec.Add(Color.black);
                if (i < Seg) { int b = i * 2; et.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, w = 0.04f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var s = new Vector3(-d.z, 0f, d.x) * w;
                int b = ev.Count;
                ev.Add(d * 0.93f + s); ev.Add(d * 0.93f - s); ev.Add(d * 0.8f);
                ec.Add(Color.white * 0.8f); ec.Add(Color.white * 0.8f); ec.Add(Color.black);
                et.AddRange(new[] { b, b + 2, b + 1 });
            }
            _edge = MakeMesh("SlamMarkEdge", ev, ec, et);
            _edgeBase = ec.ToArray(); _edgeCol = new Color[_edgeBase.Length];
            Part(root, "Edge", _edge);

            // fill: a disc, dim in the middle, brighter toward its growing edge, soft at the very edge
            var fv = new List<Vector3> { Vector3.zero }; var fc = new List<Color> { Color.white * 0.25f }; var ft = new List<int>();
            float[] rs = { 0.85f, 1f };
            float[] ws = { 1f, 0f };
            for (int r = 0; r < rs.Length; r++)
                for (int i = 0; i <= Seg; i++)
                {
                    float a = i * Mathf.PI * 2f / Seg;
                    fv.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rs[r]);
                    fc.Add(Color.white * ws[r]);
                }
            int n = Seg + 1;
            for (int i = 0; i < Seg; i++)
            {
                ft.AddRange(new[] { 0, 1 + i + 1, 1 + i });
                int a0 = 1 + i, b0 = 1 + n + i;
                ft.AddRange(new[] { a0, a0 + 1, b0 + 1, a0, b0 + 1, b0 });
            }
            _fill = MakeMesh("SlamMarkFill", fv, fc, ft);
            _fillBase = fc.ToArray(); _fillCol = new Color[_fillBase.Length];
            _fillT = Part(root, "Fill", _fill);
            _fillT.localPosition = Vector3.up * 0.005f;
            root.gameObject.SetActive(false);
        }

        static Mesh MakeMesh(string name, List<Vector3> v, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(MeshSides.Both(t), 0);
            m.uv = new Vector2[v.Count];
            m.RecalculateBounds();
            m.MarkDynamic();
            return m;
        }

        static Transform Part(Transform parent, string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var feel = HitFeedback.Instance;
            if (feel != null && feel.Data != null) r.sharedMaterial = feel.Data.SparkMaterial;
            return go.transform;
        }

        void OnDestroy()
        {
            if (_edge != null) Destroy(_edge);
            if (_fill != null) Destroy(_fill);
        }

        void LateUpdate()
        {
            if (_ai == null) { Destroy(gameObject); return; }
            var L = Look;
            var body = _ai.GetComponent<Combatant>();
            var ph = _ai.SlamNow;
            bool warn = L.TelegraphEnabled && _ai.isActiveAndEnabled && (ph == MonsterAI.SlamPhase.Crouch || ph == MonsterAI.SlamPhase.Air)
                        && (body == null || !body.IsDead);
            float dt = Time.deltaTime;
            if (warn) _fade = 1f;
            else if (_fade > 0f) _fade = Mathf.Max(0f, _fade - dt / Mathf.Max(0.02f, L.TelegraphFadeOut));
            var root = transform.GetChild(0).gameObject;
            bool on = _fade > 0f;
            if (root.activeSelf != on) root.SetActive(on);
            if (!on) { FillShown = 0f; return; }

            float r = Mathf.Max(0.3f, _ai.Motion.SlamRadius);
            if (warn) transform.position = _ai.SlamLanding + Vector3.up * 0.06f;
            transform.localScale = new Vector3(r, 1f, r);
            float p = warn ? _ai.SlamMarkProgress : 1f;
            float ease = 1f - (1f - p) * (1f - p);
            FillShown = ease;
            _fillT.localScale = new Vector3(Mathf.Max(0.02f, ease), 1f, Mathf.Max(0.02f, ease));
            float flash = p > 0.85f ? Mathf.InverseLerp(0.85f, 1f, p) * L.TelegraphFlash : 0f;
            float bright = (1f + flash) * _fade;
            var col = L.TelegraphColor;
            for (int i = 0; i < _edgeCol.Length; i++) _edgeCol[i] = _edgeBase[i] * col * (L.TelegraphEdge * bright);
            for (int i = 0; i < _fillCol.Length; i++) _fillCol[i] = _fillBase[i] * col * (L.TelegraphFill * bright);
            _edge.colors = _edgeCol;
            _fill.colors = _fillCol;
        }
    }
}
