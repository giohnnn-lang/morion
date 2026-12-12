using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Soft contact shadows: one flat quad on the ground under every Combatant (heroine and monsters), with a
    // radial falloff shader (Art/Shaders/MorionBlobShadow, material Resources/MorionFeel/BlobShadow). Follows
    // the character's feet on the ground below (raycast, own colliders skipped), fades and widens as it
    // leaves the ground (jumps, dodge hops), fades out on death. Boots itself; no scene edit.
    public partial class BlobShadows : MonoBehaviour
    {
        public static BlobShadows Instance { get; private set; }

        class Blob
        {
            public Combatant Target;
            public MonsterBounce Bounce;   // its hop and pounce move the Visual, not the root (BlobShadows.Lift)
            public Transform Quad;
            public MeshRenderer Renderer;
            public float Footprint, Alpha, DeadT;
        }

        readonly List<Blob> _blobs = new List<Blob>();
        readonly RaycastHit[] _hits = new RaycastHit[8];
        MaterialPropertyBlock _mpb;
        Material _mat;
        Mesh _quad;
        float _scanTimer;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SoftId = Shader.PropertyToID("_Softness");

        public int Count => _blobs.Count;
        LookProfile Data => LookDirector.Instance != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("BlobShadows").AddComponent<BlobShadows>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mpb = new MaterialPropertyBlock();
            _mat = Resources.Load<Material>("MorionFeel/BlobShadow");
            if (_mat == null)
            {
                var sh = Shader.Find("Morion/BlobShadow");
                if (sh != null) _mat = new Material(sh);
            }
            _quad = BuildQuad();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "BlobQuad" };
            m.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateBounds();
            return m;
        }

        public Transform BlobOf(Combatant c)
        {
            foreach (var b in _blobs) if (b.Target == c) return b.Quad;
            return null;
        }

        public float AlphaOf(Combatant c)
        {
            foreach (var b in _blobs) if (b.Target == c) return b.Alpha;
            return 0f;
        }

        partial void VisualLift(Blob b, LookProfile D, ref Vector3 p, ref float h);

        public void ScanNow() { _scanTimer = 0f; Scan(); }

        void Scan()
        {
            if (_mat == null) return;
            foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None))
            {
                if (c.IsDead || BlobOf(c) != null) continue;
                var go = new GameObject("Blob_" + c.name);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _quad;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                _blobs.Add(new Blob { Target = c, Bounce = c.GetComponent<MonsterBounce>(), Quad = go.transform, Renderer = r, Footprint = Footprint(c) });
            }
        }

        static float Footprint(Combatant c)
        {
            var cc = c.GetComponent<CharacterController>();
            if (cc != null)
            {
                var s = c.transform.lossyScale;
                return cc.radius * 2f * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
            }
            bool any = false; Bounds b = default;
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? Mathf.Max(b.size.x, b.size.z) * 0.6f : 0.6f;
        }

        bool GroundBelow(Combatant c, out float groundY)
        {
            Vector3 o = c.transform.position + Vector3.up * 0.5f;
            int n = Physics.RaycastNonAlloc(o, Vector3.down, _hits, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; groundY = 0f; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.transform.IsChildOf(c.transform) || h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.distance < best) { best = h.distance; groundY = h.point.y; found = true; }
            }
            return found;
        }

        void LateUpdate()
        {
            var D = Data;
            float dt = Time.deltaTime;
            _scanTimer -= Time.unscaledDeltaTime;
            if (_scanTimer <= 0f) { _scanTimer = 1f; if (D.BlobShadowsEnabled) Scan(); }

            for (int i = _blobs.Count - 1; i >= 0; i--)
            {
                var b = _blobs[i];
                if (b.Target == null || b.Quad == null || (b.Target.IsDead && b.DeadT >= D.BlobDeathFade))
                {
                    if (b.Quad != null) Destroy(b.Quad.gameObject);
                    _blobs.RemoveAt(i);
                    continue;
                }
                bool show = D.BlobShadowsEnabled && b.Target.isActiveAndEnabled;
                if (b.Target.IsDead) b.DeadT += dt;
                float a = 0f;
                float diameter = Mathf.Clamp(b.Footprint * D.BlobSizeMul, D.BlobMinDiameter, D.BlobMaxDiameter);
                if (show && GroundBelow(b.Target, out float gy))
                {
                    float h = Mathf.Max(0f, b.Target.transform.position.y - gy);
                    var p = b.Target.transform.position;
                    VisualLift(b, D, ref p, ref h);   // BlobShadows.Lift: a hop or pounce lifts the body off its shadow
                    a = 1f - Mathf.Clamp01(h / Mathf.Max(0.05f, D.BlobFadeHeight));
                    if (b.Target.IsDead) a *= 1f - Mathf.Clamp01(b.DeadT / Mathf.Max(0.05f, D.BlobDeathFade));
                    diameter *= 1f + h * D.BlobGrowPerMeter;
                    b.Quad.SetPositionAndRotation(new Vector3(p.x, gy + 0.02f, p.z), Quaternion.identity);
                    b.Quad.localScale = new Vector3(diameter, 1f, diameter);
                }
                b.Alpha = a;
                b.Renderer.enabled = a > 0.01f;
                if (!b.Renderer.enabled) continue;
                var col = D.BlobColor; col.a *= a;
                _mpb.SetColor(ColorId, col);
                _mpb.SetFloat(SoftId, D.BlobSoftness);
                b.Renderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
