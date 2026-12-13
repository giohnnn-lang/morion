using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A few little stars circling above a monster's head while it stands dizzy after a missed charge, so the
    // opening to hit back reads at a glance. Five-point stars facing the camera, bobbing as they go round, in the
    // additive spark material. They fade in, and fade out quickly once the dizziness ends (or a counter knocks it
    // out of it). Real time. Numbers: CreatureMotionProfile.Counter (DizzyStar*).
    public class DizzyStars : MonoBehaviour
    {
        public static int Shown { get; private set; }
        public static DizzyStars Current { get; private set; }

        MonsterAI _ai;
        readonly List<Transform> _stars = new();
        Mesh _mesh;
        Color[] _base, _cols;
        float _head, _age, _fade, _spin;
        public float Fade => _fade;
        public int StarCount => _stars.Count;
        public MonsterAI Over => _ai;   // MonsterAI.RiposteStars: so a second open doesn't stack a second ring

        static Mesh StarMesh(out Color[] baseCols)
        {
            var v = new List<Vector3> { Vector3.zero };
            var c = new List<Color> { Color.white };
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                float r = i % 2 == 0 ? 1f : 0.45f;
                v.Add(new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f));
                c.Add(new Color(1f, 1f, 1f, 1f) * (i % 2 == 0 ? 0.55f : 0.8f));
            }
            var t = new List<int>();
            for (int i = 0; i < 10; i++) t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % 10 });
            var m = new Mesh { name = "DizzyStar" };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(MeshSides.Both(t), 0);
            m.uv = new Vector2[v.Count];
            m.RecalculateBounds();
            baseCols = c.ToArray();
            return m;
        }

        public static DizzyStars Show(MonsterAI ai)
        {
            if (ai == null) return null;
            var M = ai.Motion;
            if (M == null || M.DizzyStarCount <= 0) return null;
            var go = new GameObject("DizzyStars");
            var s = go.AddComponent<DizzyStars>();
            s._ai = ai;
            float top = 1f;
            bool any = false;
            Bounds b = default;
            foreach (var r in ai.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) top = b.max.y - ai.transform.position.y;
            s._head = Mathf.Clamp(top + 0.2f, 0.5f, 3.5f);
            s._mesh = StarMesh(out s._base);
            s._cols = new Color[s._base.Length];
            var feel = HitFeedback.Instance;
            var mat = feel != null && feel.Data != null ? feel.Data.SparkMaterial : null;
            int n = Mathf.Clamp(M.DizzyStarCount, 1, 8);
            for (int i = 0; i < n; i++)
            {
                var st = new GameObject("Star");
                st.transform.SetParent(go.transform, false);
                st.AddComponent<MeshFilter>().sharedMesh = s._mesh;
                var mr = st.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                if (mat != null) mr.sharedMaterial = mat;
                s._stars.Add(st.transform);
            }
            Shown++;
            Current = s;
            s.Place();
            return s;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (Current == this) Current = null; }

        void LateUpdate()
        {
            if (_ai == null) { Destroy(gameObject); return; }
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            var body = _ai.GetComponent<Combatant>();
            bool dizzy = (_ai.ChargeNow == MonsterAI.ChargePhase.Dizzy || _ai.KnockLying || _ai.BreakGroggy || _ai.RiposteStarsHold) && (body == null || !body.IsDead);   // KnockLying: MonsterAI.Knockdown
            _fade = dizzy ? Mathf.Min(1f, _fade + dt / 0.12f) : Mathf.Max(0f, _fade - dt / 0.15f);
            if (!dizzy && _fade <= 0f) { Destroy(gameObject); return; }
            _spin += _ai.Motion.DizzyStarSpin * dt;
            Place();
        }

        void Place()
        {
            var M = _ai.Motion;
            transform.position = _ai.transform.position + Vector3.up * _head;
            var cam = UnityEngine.Camera.main;
            Quaternion face = cam != null ? Quaternion.LookRotation(cam.transform.forward, Vector3.up) : Quaternion.identity;
            int n = _stars.Count;
            float size = Mathf.Max(0.02f, M.DizzyStarSize) * (0.6f + 0.4f * _fade);
            for (int i = 0; i < n; i++)
            {
                float a = (_spin + i * 360f / n) * Mathf.Deg2Rad;
                var st = _stars[i];
                st.localPosition = new Vector3(Mathf.Sin(a) * M.DizzyStarRadius, Mathf.Sin(a * 2f) * 0.05f, Mathf.Cos(a) * M.DizzyStarRadius);
                st.rotation = face * Quaternion.Euler(0f, 0f, _age * 120f + i * 40f);
                st.localScale = Vector3.one * size;
            }
            Color col = M.DizzyStarColor * Mathf.Max(0f, M.DizzyStarBrightness) * _fade;
            col.a = _fade;
            for (int i = 0; i < _base.Length; i++) _cols[i] = _base[i] * col;
            _mesh.colors = _cols;
        }
    }
}
