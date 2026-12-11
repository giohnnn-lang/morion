using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Camera
{
    public partial class QuarterViewCamera
    {
        // One tree/house/rock and all its renderers, hidden and shown together.
        public sealed class OccluderGroup
        {
            public Transform Root;
            public Renderer[] Renderers;
            public bool Hidden;
            public float BlockedFor, ClearFor;
            public int Toggles;
        }

        List<OccluderGroup> _groups;
        public IReadOnlyList<OccluderGroup> OccluderGroups => _groups;
        public int HiddenOccluders { get; private set; }
        public int OccluderToggles { get; private set; }

        static bool IsOccluderRoot(Transform t) =>
            t.name.StartsWith("TreeHD_") || t.name.StartsWith("HouseHD") || t.name.StartsWith("RockHD_") || t.name == "CaveHD";

        void BuildOccluderGroups()
        {
            var byRoot = new Dictionary<Transform, List<Renderer>>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                for (var t = r.transform; t != null; t = t.parent)
                    if (IsOccluderRoot(t))
                    {
                        if (!byRoot.TryGetValue(t, out var list)) byRoot[t] = list = new List<Renderer>();
                        list.Add(r);
                        break;
                    }
            _groups = new List<OccluderGroup>(byRoot.Count);
            foreach (var kv in byRoot) _groups.Add(new OccluderGroup { Root = kv.Key, Renderers = kv.Value.ToArray() });
        }

        // Does this object stand on the view line from the camera to the heroine's head? The object is a vertical
        // column (its footprint centre, radius = radiusScale x the smaller half-size of its footprint, from its
        // bottom to its top); the view line stops headClear metres before her head.
        public static bool BlocksView(Vector3 cam, Vector3 head, Bounds b, float radiusScale, float headClear)
        {
            Vector3 d = head - cam;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            Vector3 dir = d / len;
            Vector3 end = cam + dir * Mathf.Max(0f, len - headClear);
            float radius = radiusScale * 0.5f * Mathf.Min(b.size.x, b.size.z);
            Vector3 c0 = new Vector3(b.center.x, b.min.y, b.center.z), c1 = new Vector3(b.center.x, b.max.y, b.center.z);
            return SegmentDistance(cam, end, c0, c1) < radius;
        }

        // Closest distance between segments p0-p1 and q0-q1.
        static float SegmentDistance(Vector3 p0, Vector3 p1, Vector3 q0, Vector3 q1)
        {
            Vector3 u = p1 - p0, v = q1 - q0, w = p0 - q0;
            float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
            float D = a * c - b * b, s, t;
            if (a < 1e-6f) { s = 0f; t = c > 1e-6f ? Mathf.Clamp01(e / c) : 0f; }
            else if (c < 1e-6f) { t = 0f; s = Mathf.Clamp01(-d / a); }
            else
            {
                s = D > 1e-6f ? Mathf.Clamp01((b * e - c * d) / D) : 0f;
                t = (b * s + e) / c;
                if (t < 0f) { t = 0f; s = Mathf.Clamp01(-d / a); }
                else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - d) / a); }
            }
            return ((p0 + u * s) - (q0 + v * t)).magnitude;
        }

        void HideOccluders()
        {
            if (_groups == null) BuildOccluderGroups();
            var L = CurrentLook();
            Vector3 head = Target.position + Vector3.up * 0.9f;
            float dt = Time.unscaledDeltaTime;
            int hidden = 0;
            foreach (var g in _groups)
            {
                if (g.Root == null) continue;
                bool blocks = false;
                if (L.OccluderHideEnabled)
                {
                    Bounds b = default; bool any = false;
                    foreach (var r in g.Renderers)
                        if (r != null) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                    blocks = any && BlocksView(transform.position, head, b, L.OccluderRadiusScale, L.OccluderHeadClear);
                }
                if (blocks) { g.BlockedFor += dt; g.ClearFor = 0f; } else { g.ClearFor += dt; g.BlockedFor = 0f; }
                bool want = g.Hidden ? !(g.ClearFor >= L.OccluderShowDelay) : g.BlockedFor >= L.OccluderHideDelay;
                if (!L.OccluderHideEnabled) want = false;
                if (want != g.Hidden)
                {
                    g.Hidden = want; g.Toggles++; OccluderToggles++;
                    var mode = want ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                    foreach (var r in g.Renderers) if (r != null) r.shadowCastingMode = mode;
                }
                if (g.Hidden) hidden++;
            }
            HiddenOccluders = hidden;
        }
    }
}
