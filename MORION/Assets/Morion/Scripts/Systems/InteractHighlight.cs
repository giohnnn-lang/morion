using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Soft white outline on what the heroine can interact with: shopkeepers and quest villagers first, then
    // unopened chests (the same order GameLoop.TryInteract uses). Full rim inside the E reach, faint hint a
    // little further. Drawn as an inverted hull (Art/Shaders/MorionOutline, Resources/MorionFeel/Outline)
    // with Graphics.RenderMesh; skinned villagers are baked once per frame. Boots itself; no scene edit.
    public class InteractHighlight : MonoBehaviour
    {
        public static InteractHighlight Instance { get; private set; }

        readonly List<MonoBehaviour> _candidates = new List<MonoBehaviour>();
        readonly List<Renderer> _rends = new List<Renderer>();
        readonly Dictionary<SkinnedMeshRenderer, Mesh> _baked = new Dictionary<SkinnedMeshRenderer, Mesh>();
        Material _mat;
        MaterialPropertyBlock _mpb;
        Transform _player;
        float _scan;
        Component _shown;
        float _alpha, _alphaTarget;

        public Component Current => _alpha > 0.01f ? _shown : null;
        public float Alpha => _alpha;
        public float TargetAlpha => _alphaTarget;
        // Self-test: consider only this one (so a villager standing near the spawn can't win the pick).
        public MonoBehaviour OnlyForTest { get; set; }
        // Diagnostics for the self-test: who the rim measures from, and why the last frame picked nothing.
        public Transform Player => _player;
        public string LastSkip { get; private set; } = "";
        public float LastPickDistance { get; private set; }

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int WidthId = Shader.PropertyToID("_WidthPx");

        LookProfile Data => LookDirector.Instance != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("InteractHighlight").AddComponent<InteractHighlight>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mat = Resources.Load<Material>("MorionFeel/Outline");
            if (_mat == null) { var sh = Shader.Find("Morion/Outline"); if (sh != null) _mat = new Material(sh); }
            _mpb = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in _baked.Values) if (m != null) Destroy(m);
        }

        public void ScanNow() { _scan = 0f; Scan(); }

        void Scan()
        {
            _candidates.Clear();
            foreach (var s in FindObjectsByType<Shopkeeper>(FindObjectsSortMode.None)) _candidates.Add(s);
            foreach (var q in FindObjectsByType<QuestGiver>(FindObjectsSortMode.None)) _candidates.Add(q);
            foreach (var i in FindObjectsByType<Interactable>(FindObjectsSortMode.None)) _candidates.Add(i);
            if (_player == null)
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
        }

        static int Priority(MonoBehaviour m) => m is Interactable ? 1 : 0;

        // Distance from p to the nearest collider surface of m (what the E reach sphere measures).
        static readonly List<Collider> _colBuf = new List<Collider>();
        public static float ReachDistance(Component m, Vector3 p)
        {
            float best = float.MaxValue;
            _colBuf.Clear();
            m.GetComponentsInChildren(false, _colBuf);   // no per-frame array allocation (GC spikes read as stutter)
            foreach (var c in _colBuf)
            {
                if (!c.enabled || c.isTrigger) continue;
                Vector3 q = c is MeshCollider mc && !mc.convex ? c.bounds.ClosestPoint(p) : c.ClosestPoint(p);
                best = Mathf.Min(best, Vector3.Distance(p, q));
            }
            if (best == float.MaxValue) best = Vector3.Distance(p, m.transform.position);
            return best;
        }

        void LateUpdate()
        {
            var D = Data;
            _scan -= Time.unscaledDeltaTime;
            if (_scan <= 0f) { _scan = 1f; Scan(); }

            MonoBehaviour pick = null; float pickD = float.MaxValue; int pickP = int.MaxValue;
            string skip = !D.OutlineEnabled ? "off" : _player == null ? "noPlayer" : MenuState.AnyOpen ? "menu" : "";
            if (skip.Length == 0)
            {
                Vector3 p = _player.position;
                foreach (var m in _candidates)
                {
                    if (OnlyForTest != null && m != OnlyForTest) continue;
                    if (m == null || !m.isActiveAndEnabled) { skip = "inactive"; continue; }
                    if (m is Interactable it && it.Consumed) { skip = "opened"; continue; }
                    float d = ReachDistance(m, p);
                    if (d > D.OutlineHintRadius) { skip = $"far {d:F1}m"; continue; }
                    // anything in reach beats anything only hinted; inside reach, villagers/shops before chests
                    int pr = (d <= D.OutlineReach ? 0 : 10) + Priority(m);
                    if (pr < pickP || (pr == pickP && d < pickD)) { pick = m; pickD = d; pickP = pr; }
                }
            }

            LastSkip = pick != null ? "" : (skip.Length > 0 ? skip : "none");
            LastPickDistance = pick != null ? pickD : -1f;
            float target = pick == null ? 0f : (pickD <= D.OutlineReach ? 1f : D.OutlineHintAlpha);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * Mathf.Max(0.1f, D.OutlineFade));
            if (pick != _shown)
            {
                // fade the old one out before switching
                if (_alpha > 0.05f && _shown != null) target = 0f;
                else { _shown = pick; _alpha = 0f; }
            }
            _alphaTarget = target;
            _alpha = Mathf.Lerp(_alpha, target, k);
            if (_shown == null || _alpha <= 0.01f || _mat == null) return;

            float pulse = 1f - D.OutlinePulse * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * D.OutlinePulseHz));
            var col = D.OutlineColor; col.a *= _alpha * pulse;
            _mpb.SetColor(ColorId, col);
            _mpb.SetFloat(WidthId, D.OutlineWidthPx);
            var rp = new RenderParams(_mat) { matProps = _mpb, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };

            _rends.Clear();
            _shown.GetComponentsInChildren(false, _rends);
            int drawn = 0;
            foreach (var r in _rends)
            {
                if (drawn >= 16) break;
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (r is SkinnedMeshRenderer sr)
                {
                    if (sr.sharedMesh == null) continue;
                    if (!_baked.TryGetValue(sr, out var bm) || bm == null) { bm = new Mesh { name = "OutlineBake" }; _baked[sr] = bm; }
                    sr.BakeMesh(bm, true);
                    var mtx = Matrix4x4.TRS(sr.transform.position, sr.transform.rotation, Vector3.one);
                    for (int s = 0; s < bm.subMeshCount; s++) Graphics.RenderMesh(rp, bm, s, mtx);
                    drawn++;
                }
                else if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) Graphics.RenderMesh(rp, mf.sharedMesh, s, r.transform.localToWorldMatrix);
                    drawn++;
                }
            }
        }
    }
}
