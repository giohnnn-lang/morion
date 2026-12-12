using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The charge's warning: while a monster paws the ground before a charge, a lane lies on the ground along the
    // line it will run, as long as the run. Its outline (two side lines and chevrons pointing the way) shows at
    // once; the inside fills from the monster to the far end as the wind-up runs out, with a last brighten right
    // before it goes. Same colour and additive material as the pounce fan (AttackTelegraph). One per charging
    // monster, built once, hidden when not winding up, gone with its monster. Game time.
    public class ChargeLane : MonoBehaviour
    {
        MonsterAI _ai;
        Transform _fillT;
        Mesh _edge, _fill;
        Color[] _edgeBase, _fillBase, _edgeCol, _fillCol;
        float _fade;
        public bool Visible => _fade > 0.01f && transform.childCount > 0 && transform.GetChild(0).gameObject.activeSelf;
        public float FillShown { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        public static ChargeLane For(MonsterAI ai)
        {
            var go = new GameObject("ChargeLane");
            var lane = go.AddComponent<ChargeLane>();
            lane._ai = ai;
            lane.Build();
            return lane;
        }

        void Build()
        {
            var root = new GameObject("Lane").transform;
            root.SetParent(transform, false);
            // outline in a unit lane: x -0.5..0.5 across, z 0..1 along
            var ev = new List<Vector3>(); var ec = new List<Color>(); var et = new List<int>();
            foreach (float x in new[] { -0.5f, 0.5f })
            {
                float inward = -Mathf.Sign(x) * 0.06f;
                int b = ev.Count;
                ev.Add(new Vector3(x, 0f, 0f)); ev.Add(new Vector3(x, 0f, 1f)); ev.Add(new Vector3(x + inward, 0f, 1f)); ev.Add(new Vector3(x + inward, 0f, 0f));
                ec.Add(new Color(0.4f, 0.4f, 0.4f, 1f)); ec.Add(Color.white); ec.Add(Color.black); ec.Add(Color.black);
                et.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            for (int i = 1; i <= 4; i++)   // chevrons pointing along the run
            {
                float z = i / 5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    int b = ev.Count;
                    var tip = new Vector3(0f, 0f, z + 0.06f);
                    var wing = new Vector3(0.32f * side, 0f, z - 0.02f);
                    ev.Add(tip); ev.Add(wing); ev.Add(wing + new Vector3(0f, 0f, -0.035f)); ev.Add(tip + new Vector3(0f, 0f, -0.035f));
                    ec.Add(Color.white * 0.8f); ec.Add(Color.white * 0.5f); ec.Add(Color.black); ec.Add(Color.black);
                    et.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
            }
            _edge = MakeMesh("ChargeLaneEdge", ev, ec, et);
            _edgeBase = ec.ToArray(); _edgeCol = new Color[_edgeBase.Length];
            Part(root, "Edge", _edge);

            // fill: a strip from the monster to the end (scaled by progress), soft at the sides, brighter at its front
            var fv = new List<Vector3>(); var fc = new List<Color>(); var ft = new List<int>();
            float[] xs = { -0.5f, -0.3f, 0.3f, 0.5f };
            float[] ws = { 0f, 1f, 1f, 0f };
            for (int r = 0; r <= 1; r++)
                for (int c = 0; c < xs.Length; c++)
                {
                    fv.Add(new Vector3(xs[c], 0f, r));
                    fc.Add(Color.white * ws[c] * (r == 0 ? 0.35f : 1f));
                }
            int n = xs.Length;
            for (int c = 0; c < n - 1; c++) ft.AddRange(new[] { c, c + n, c + n + 1, c, c + n + 1, c + 1 });
            _fill = MakeMesh("ChargeLaneFill", fv, fc, ft);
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
            bool winding = L.TelegraphEnabled && _ai.isActiveAndEnabled && _ai.ChargeNow == MonsterAI.ChargePhase.Wind
                           && (body == null || !body.IsDead);
            float dt = Time.deltaTime;
            if (winding) _fade = 1f;
            else if (_fade > 0f) _fade = Mathf.Max(0f, _fade - dt / Mathf.Max(0.02f, L.TelegraphFadeOut));
            var root = transform.GetChild(0).gameObject;
            bool on = _fade > 0f;
            if (root.activeSelf != on) root.SetActive(on);
            if (!on) { FillShown = 0f; return; }

            var M = _ai.Motion;
            Vector3 dir = _ai.ChargeLaneDir; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            if (winding)
                transform.SetPositionAndRotation(_ai.transform.position + Vector3.up * 0.06f, Quaternion.LookRotation(dir.normalized));
            transform.localScale = new Vector3(Mathf.Max(0.2f, M.ChargeLaneWidth), 1f, Mathf.Max(0.5f, M.ChargeDistance));
            float p = winding ? _ai.ChargeWindProgress : 1f;
            float ease = 1f - (1f - p) * (1f - p);
            FillShown = ease;
            _fillT.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, ease));
            float flash = p > 0.82f ? Mathf.InverseLerp(0.82f, 1f, p) * L.TelegraphFlash : 0f;
            float bright = (1f + flash) * _fade;
            var col = L.TelegraphColor;
            for (int i = 0; i < _edgeCol.Length; i++) _edgeCol[i] = _edgeBase[i] * col * (L.TelegraphEdge * bright);
            for (int i = 0; i < _fillCol.Length; i++) _fillCol[i] = _fillBase[i] * col * (L.TelegraphFill * bright);
            _edge.colors = _edgeCol;
            _fill.colors = _fillCol;
        }
    }
}
