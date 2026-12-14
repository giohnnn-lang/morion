using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // UI_SLEEPZ: a creature that has nodded off at night (MonsterBounce drowsy weight over a threshold) lets little
    // "z"s float up from over its head every so often: each one starts small, grows as it rises, sways from side to
    // side and fades away; small and big letters take turns. The moment it wakes no more come, and the ones in the
    // air fade out quickly. Only for creatures fairly near the camera and on screen; hidden while a menu is open.
    // Watches MonsterBounce from outside. Tunables: LookProfile.SleepZ*.
    public class SleepZ : MonoBehaviour
    {
        public static SleepZ Instance { get; private set; }

        class Sleeper { public MonsterBounce B; public float Head, NextIn; public int Count; }
        class Glyph { public RectTransform Root; public Text Text; public Outline Edge; public Sleeper S; public float T = -1f, Life, Wake = -1f, Seed; }

        // read-outs for the self-test
        public int Spawned { get; private set; }
        public int Showing { get { int n = 0; foreach (var g in _glyphs) if (g.T >= 0f) n++; return n; } }
        public float PeakAlphaNow { get; private set; }

        readonly List<Sleeper> _sleepers = new();
        readonly List<Glyph> _glyphs = new();
        Canvas _canvas;
        Font _font;
        float _rescan;
        [System.NonSerialized] internal MonsterBounce ForceForTest;   // self-tests: treat this creature as asleep

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("SleepZ").AddComponent<SleepZ>();
            else Instance.ClearForScene();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -5;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void ClearForScene()
        {
            _sleepers.Clear(); _rescan = 0f;
            foreach (var g in _glyphs) { g.T = -1f; g.S = null; if (g.Text != null) g.Text.color = Color.clear; }
        }

        // ---- pure rules ----
        public static bool SleepZDue(float drowsy, float threshold) => drowsy >= Mathf.Clamp01(threshold) && drowsy > 0f;
        // Where a letter is (px from its start) u = 0..1 through its life: rising, swaying wider as it goes.
        public static Vector2 SleepZPath(float u, float rise, float sway, float swayHz, float seed)
        {
            float k = Mathf.Clamp01(u);
            float up = Mathf.Max(0f, rise) * (1f - (1f - k) * (1f - k));
            float side = Mathf.Sin((k * Mathf.Max(0f, swayHz) + seed) * Mathf.PI * 2f) * Mathf.Max(0f, sway) * (0.3f + 0.7f * k);
            return new Vector2(side, up);
        }
        // Its size share through its life: from `from` to `to`, eased.
        public static float SleepZScale(float u, float from, float to) => Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u)));
        // How visible it is: in over the first `inShare` of its life, out over the last `outShare`.
        public static float SleepZAlpha(float u, float inShare, float outShare)
        {
            if (u <= 0f || u >= 1f) return 0f;
            return Mathf.Min(Mathf.Clamp01(u / Mathf.Max(0.01f, inShare)), Mathf.Clamp01((1f - u) / Mathf.Max(0.01f, outShare)));
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!L.SleepZEnabled) { foreach (var g in _glyphs) Hide(g); return; }
            _rescan -= dt;
            if (_rescan <= 0f)
            {
                _rescan = 1f;
                _sleepers.RemoveAll(s => s.B == null);
                foreach (var b in FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                {
                    bool known = false;
                    foreach (var s in _sleepers) if (s.B == b) { known = true; break; }
                    if (!known) _sleepers.Add(new Sleeper { B = b, Head = SpeechBubble.HeadHeight(b.transform), NextIn = Random.Range(0f, L.SleepZEvery) });
                }
            }
            var cam = UnityEngine.Camera.main;
            float gameDt = Time.deltaTime;
            foreach (var s in _sleepers)
            {
                if (s.B == null || !s.B.isActiveAndEnabled) continue;
                bool asleep = s.B == ForceForTest || SleepZDue(s.B.DrowsyWeight, L.SleepZThreshold);
                if (!asleep) { s.NextIn = Mathf.Min(s.NextIn, L.SleepZFirst); continue; }
                if (cam != null && (s.B.transform.position - cam.transform.position).sqrMagnitude > L.SleepZMaxDistance * L.SleepZMaxDistance && s.B != ForceForTest) continue;
                s.NextIn -= gameDt;
                if (s.NextIn <= 0f) { s.NextIn = Mathf.Max(0.2f, L.SleepZEvery) * Random.Range(0.85f, 1.15f); Spawn(L, s); }
            }
            Animate(L, dt, cam);
        }

        void Spawn(LookProfile L, Sleeper s)
        {
            Glyph g = null;
            foreach (var q in _glyphs) if (q.T < 0f) { g = q; break; }
            if (g == null) { g = Build(); _glyphs.Add(g); }
            g.S = s; g.T = 0f; g.Wake = -1f; g.Life = Mathf.Max(0.3f, L.SleepZLife); g.Seed = Random.value;
            bool big = (s.Count++ & 1) == 1;
            g.Text.text = big ? L.SleepZBigGlyph : L.SleepZSmallGlyph;
            g.Text.fontSize = Mathf.RoundToInt(L.SleepZFontSize * (big ? 1f : L.SleepZSmallShare));
            Spawned++;
        }

        Glyph Build()
        {
            if (_font == null)
            {
                var hud = FindAnyObjectByType<HudController>();
                _font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            var go = new GameObject("SleepZ", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var g = new Glyph { Root = (RectTransform)go.transform, Text = go.GetComponent<Text>() };
            g.Root.anchorMin = g.Root.anchorMax = Vector2.zero; g.Root.pivot = new Vector2(0.5f, 0f);
            g.Root.sizeDelta = new Vector2(60f, 60f);
            g.Text.font = _font; g.Text.fontStyle = FontStyle.BoldAndItalic; g.Text.alignment = TextAnchor.LowerCenter;
            g.Text.raycastTarget = false; g.Text.horizontalOverflow = HorizontalWrapMode.Overflow; g.Text.verticalOverflow = VerticalWrapMode.Overflow;
            g.Text.color = Color.clear;
            var o = go.AddComponent<Outline>(); o.effectDistance = new Vector2(1.5f, -1.5f); g.Edge = o;
            return g;
        }

        void Hide(Glyph g) { g.T = -1f; g.S = null; g.Text.color = Color.clear; }

        void Animate(LookProfile L, float dt, UnityEngine.Camera cam)
        {
            bool menu = MenuState.AnyOpen;
            float scale = _canvas != null && _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
            float peak = 0f;
            foreach (var g in _glyphs)
            {
                if (g.T < 0f) continue;
                if (g.S == null || g.S.B == null) { Hide(g); continue; }
                g.T += dt;
                bool asleep = g.S.B == ForceForTest || SleepZDue(g.S.B.DrowsyWeight, L.SleepZThreshold);
                if (!asleep && g.Wake < 0f) g.Wake = 0f;   // it woke: fade this one out fast
                if (g.Wake >= 0f) g.Wake += dt;
                float u = g.T / g.Life;
                if (u >= 1f || (g.Wake >= 0f && g.Wake >= L.SleepZWakeFade)) { Hide(g); continue; }
                Vector3 at = g.S.B.transform.position + Vector3.up * (g.S.Head + L.SleepZHeadroom);
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(at) : new Vector3(0f, 0f, -1f);
                float a = SleepZAlpha(u, L.SleepZInShare, L.SleepZOutShare);
                if (g.Wake >= 0f) a *= 1f - Mathf.Clamp01(g.Wake / Mathf.Max(0.01f, L.SleepZWakeFade));
                if (sp.z <= 0.1f || menu) a = 0f;
                var p = SleepZPath(u, L.SleepZRise, L.SleepZSway, L.SleepZSwayHz, g.Seed);
                g.Root.anchoredPosition = new Vector2(sp.x, sp.y) / scale + new Vector2(L.SleepZSideOffset, 0f) + p;
                float s = SleepZScale(u, L.SleepZScaleFrom, L.SleepZScaleTo);
                g.Root.localScale = new Vector3(s, s, 1f);
                g.Root.localRotation = Quaternion.Euler(0f, 0f, L.SleepZTiltDeg * Mathf.Sin((u + g.Seed) * Mathf.PI * 2f));
                var c = L.SleepZColor; c.a *= a; g.Text.color = c;
                if (g.Edge != null) { var oc = L.SleepZOutline; oc.a *= a; g.Edge.effectColor = oc; }
                peak = Mathf.Max(peak, a);
            }
            PeakAlphaNow = peak;
        }

        internal void ResetForTest() { ForceForTest = null; foreach (var g in _glyphs) Hide(g); }
        internal void RescanForTest() { _rescan = 0f; }
    }
}
