using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // An elite's golden aura: a ring on the ground under it (a soft band, an inner hairline and three turning
    // arcs) that breathes, plus a golden mote rising from its body every so often. Follows the monster without
    // being its child (so its squash and death shrink leave the ring alone); hidden while it is dead, vanished or
    // no longer elite. Additive telegraph material, one mesh. Numbers: CreatureMotionProfile.Elite*.
    public class EliteAura : MonoBehaviour
    {
        const int Seg = 56;
        MonsterAI _ai;
        Combatant _body;
        Transform _ring;
        Mesh _mesh;
        Color[] _base, _col;
        float _spin, _mote;
        public bool Visible => _ring != null && _ring.gameObject.activeSelf;
        public float BrightShown { get; private set; }
        public int Motes { get; private set; }

        public static EliteAura For(MonsterAI ai)
        {
            var go = new GameObject("EliteAura");
            var a = go.AddComponent<EliteAura>();
            a._ai = ai;
            a._body = ai.GetComponent<Combatant>();
            a.Build();
            return a;
        }

        void Build()
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            void Band(float r0, float r1, float w0, float w1, float a0, float a1)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(Seg * (a1 - a0) / (Mathf.PI * 2f)));
                int b = v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n);
                    float end = (a1 - a0) < Mathf.PI * 1.99f ? Mathf.Sin(Mathf.PI * i / n) : 1f;   // arcs soften at their tips
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(d * r0); v.Add(d * r1);
                    c.Add(Color.white * (w0 * end)); c.Add(Color.white * (w1 * end));
                    if (i < n) { int k = b + i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
                }
            }
            Band(0.55f, 1f, 0.35f, 0f, 0f, Mathf.PI * 2f);    // soft band, brightest inside
            Band(0.53f, 0.57f, 0.9f, 0.9f, 0f, Mathf.PI * 2f); // hairline
            for (int i = 0; i < 3; i++)                          // turning arcs outside it
            {
                float a = i * Mathf.PI * 2f / 3f;
                Band(0.66f, 0.74f, 1f, 0.6f, a, a + 1.1f);
            }
            _mesh = new Mesh { name = "EliteAura" };
            _mesh.SetVertices(v); _mesh.SetColors(c); _mesh.SetTriangles(MeshSides.Both(t), 0);
            _mesh.uv = new Vector2[v.Count];
            _mesh.RecalculateBounds();
            _mesh.MarkDynamic();
            _base = c.ToArray(); _col = new Color[_base.Length];
            _ring = new GameObject("Ring").transform;
            _ring.SetParent(transform, false);
            _ring.gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = _ring.gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) mr.sharedMaterial = hf.Data.SparkMaterial;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        void LateUpdate()
        {
            if (_ai == null) { Destroy(gameObject); return; }
            bool on = _ai.IsElite && _ai.isActiveAndEnabled && !_ai.Vanished && (_body == null || !_body.IsDead);
            if (_ring.gameObject.activeSelf != on) _ring.gameObject.SetActive(on);
            if (!on) { BrightShown = 0f; return; }
            var M = _ai.Motion;
            float size = Mathf.Max(0.3f, M.EliteRingRadius) * Mathf.Max(0.5f, _ai.transform.lossyScale.x);
            transform.position = _ai.transform.position + Vector3.up * 0.05f;
            _spin += M.EliteRingSpin * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, _spin, 0f);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * Mathf.PI * 2f * Mathf.Max(0.01f, M.EliteRingPulseHz));
            transform.localScale = new Vector3(size, 1f, size) * (0.97f + 0.03f * pulse);
            float bright = M.EliteBrightness * pulse;
            BrightShown = bright;
            for (int i = 0; i < _col.Length; i++) _col[i] = _base[i] * _ai.AuraColor * bright;   // tinted by its trait (MonsterAI.EliteAffix)
            _mesh.colors = _col;

            _mote -= Time.deltaTime;
            if (_mote <= 0f && M.EliteMoteEvery > 0f)
            {
                _mote = M.EliteMoteEvery * Random.Range(0.7f, 1.3f);
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    var p = _ai.transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.6f + Vector3.up * Random.Range(0.2f, 0.9f);
                    hf.Burst(p, 1, _ai.AuraColor);
                    Motes++;
                }
            }
        }
    }
}
