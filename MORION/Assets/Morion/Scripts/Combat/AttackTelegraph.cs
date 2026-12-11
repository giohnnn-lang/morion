using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Readable monster attacks: while a monster crouches for its pounce, a warm fan lies on the ground in front
    // of it showing where the pounce will land. Its outline appears at once and the inside fills outward to
    // the edge as the pounce nears, with a last brighten right before it springs; a hit that staggers the
    // monster cancels the attack and the fan fades at once. Uses the additive spark material (vertex colour),
    // one small mesh pair per attacking monster, built once and reused. Tunables: LookProfile.Telegraph*.
    public class AttackTelegraph : MonoBehaviour
    {
        public static AttackTelegraph Instance { get; private set; }

        class Fan
        {
            public GameObject Root;
            public Transform FillT;
            public Mesh Edge, Fill;
            public Color[] EdgeBase, FillBase, EdgeCol, FillCol;
            public float Fade;      // 1 while winding up, falls to 0 after
            public float Progress;
            public float Brightness;
        }

        readonly Dictionary<MonsterAI, Fan> _fans = new();
        readonly List<MonsterAI> _monsters = new();
        readonly List<MonsterAI> _dead = new();
        float _rescan;
        public int Shown { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("AttackTelegraph").AddComponent<AttackTelegraph>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool TryGet(MonsterAI ai, out float progress, out float brightness, out bool visible)
        {
            progress = brightness = 0f; visible = false;
            if (ai == null || !_fans.TryGetValue(ai, out var f) || f.Root == null) return false;
            progress = f.Progress; brightness = f.Brightness; visible = f.Root.activeSelf && f.Fade > 0.01f;
            return true;
        }

        void LateUpdate()
        {
            var L = Look;
            if ((_rescan -= Time.unscaledDeltaTime) <= 0f)
            {
                _rescan = 1f;
                _monsters.Clear();
                _monsters.AddRange(FindObjectsByType<MonsterAI>(FindObjectsSortMode.None));
            }
            float dt = Time.deltaTime;   // game time: a hit-stop holds the warning where it is
            foreach (var ai in _monsters)
            {
                if (ai == null) continue;
                bool winding = L.TelegraphEnabled && ai.isActiveAndEnabled && ai.WindingUp;
                _fans.TryGetValue(ai, out var f);
                if (winding && f == null) { f = Build(); _fans[ai] = f; }
                if (f == null) continue;
                if (winding)
                {
                    if (f.Fade <= 0.01f) Shown++;
                    f.Fade = 1f;
                    f.Progress = ai.WindupProgress;
                }
                else if (f.Fade > 0f)
                {
                    f.Fade = Mathf.Max(0f, f.Fade - dt / Mathf.Max(0.02f, L.TelegraphFadeOut));
                }
                bool on = f.Fade > 0f;
                if (f.Root.activeSelf != on) f.Root.SetActive(on);
                if (on) Place(ai, f, L);
            }
            // drop fans of monsters that are gone
            _dead.Clear();
            foreach (var kv in _fans) if (kv.Key == null) _dead.Add(kv.Key);
            foreach (var k in _dead) { var f = _fans[k]; if (f.Root != null) Destroy(f.Root); _fans.Remove(k); }
        }

        void Place(MonsterAI ai, Fan f, LookProfile L)
        {
            bool boss = ai.Data != null && ai.Data.XPReward >= 100;
            float r = (ai.AttackReach + L.TelegraphExtra) * (boss ? L.TelegraphBossScale : 1f);
            // the monster's rotation includes its model correction (ModelRotation); undo it to get where it faces
            var fwd = (ai.transform.rotation * Quaternion.Inverse(ai.ModelRotation)) * Vector3.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            f.Root.transform.SetPositionAndRotation(ai.transform.position + Vector3.up * 0.06f, Quaternion.LookRotation(fwd.normalized));
            f.Root.transform.localScale = new Vector3(r, 1f, r);
            float p = f.Progress;
            float ease = 1f - (1f - p) * (1f - p);
            f.FillT.localScale = new Vector3(Mathf.Max(0.02f, ease), 1f, Mathf.Max(0.02f, ease));
            float flash = p > 0.82f ? Mathf.InverseLerp(0.82f, 1f, p) * L.TelegraphFlash : 0f;
            f.Brightness = (1f + flash) * f.Fade;
            var col = L.TelegraphColor;
            for (int i = 0; i < f.EdgeCol.Length; i++) f.EdgeCol[i] = f.EdgeBase[i] * col * (L.TelegraphEdge * f.Brightness);
            for (int i = 0; i < f.FillCol.Length; i++) f.FillCol[i] = f.FillBase[i] * col * (L.TelegraphFill * f.Brightness);
            f.Edge.colors = f.EdgeCol;
            f.Fill.colors = f.FillCol;
        }

        Fan Build()
        {
            var L = Look;
            var f = new Fan();
            f.Root = new GameObject("TelegraphFan");
            f.Root.transform.SetParent(transform, false);
            float half = Mathf.Clamp(L.TelegraphAngle, 10f, 340f) * 0.5f * Mathf.Deg2Rad;
            const int N = 22;

            // outline: arc band at the rim plus the two straight sides
            var ev = new List<Vector3>(); var ec = new List<Color>(); var et = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)N);
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                ev.Add(d * 0.9f); ec.Add(Color.black);
                ev.Add(d * 1.0f); ec.Add(Color.white);
                if (i < N) { int b = i * 2; et.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
            }
            foreach (float a in new[] { -half, half })
            {
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var side = Vector3.Cross(Vector3.up, d) * 0.035f * Mathf.Sign(a);
                int b = ev.Count;
                ev.Add(Vector3.zero); ev.Add(d); ev.Add(d - side); ev.Add(-side);
                ec.Add(new Color(0.4f, 0.4f, 0.4f, 1f)); ec.Add(Color.white); ec.Add(Color.black); ec.Add(Color.black);
                et.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            f.Edge = MakeMesh("TelegraphEdge", ev, ec, et);
            f.EdgeBase = ec.ToArray(); f.EdgeCol = new Color[f.EdgeBase.Length];
            Part(f.Root.transform, "Edge", f.Edge);

            // fill: a fan from the monster out to radius 1 (scaled by progress), brighter toward its front edge
            var fv = new List<Vector3> { Vector3.zero }; var fc = new List<Color> { new Color(0.25f, 0.25f, 0.25f, 1f) }; var ft = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)N);
                fv.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
                fc.Add(Color.white);
                if (i < N) ft.AddRange(new[] { 0, i + 1, i + 2 });
            }
            f.Fill = MakeMesh("TelegraphFill", fv, fc, ft);
            f.FillBase = fc.ToArray(); f.FillCol = new Color[f.FillBase.Length];
            f.FillT = Part(f.Root.transform, "Fill", f.Fill);
            f.FillT.localPosition = Vector3.up * 0.005f;
            f.Root.SetActive(false);
            return f;
        }

        static Mesh MakeMesh(string name, List<Vector3> v, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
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
    }
}
