using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    // Readable intent for monsters: the moment one notices the heroine (she walks into its sight range) a '!'
    // pops over its head with a small rising pip; when she gets away (farther than sight x AlertLoseFactor for
    // AlertLoseSeconds) a '?' floats up instead. Watches MonsterAI from outside, so the AI is unchanged.
    // Same monster does not pop '!' again within AlertCooldown. Tunables: LookProfile.Alert*, SfxProfile.Alert.
    public partial class MonsterAlerts : MonoBehaviour
    {
        public static MonsterAlerts Instance { get; private set; }

        class Watch { public MonsterAI M; public Combatant Body; public bool Aware; public float AwayFor, LastAlert = -999f, Head; }
        class Pop { public RectTransform Root; public Text Glyph; public CanvasGroup Group; public MonsterAI M; public float T = -1f, Life, Head; public bool Alert; }

        readonly Dictionary<MonsterAI, Watch> _watch = new();
        readonly List<Pop> _pops = new();
        Canvas _canvas;
        Transform _player;
        float _rescan;
        Font _font;

        // read-outs for the self-test
        public int Alerts { get; private set; }
        public int Losts { get; private set; }
        public int Showing { get { int n = 0; foreach (var p in _pops) if (p.T >= 0f) n++; return n; } }
        public float AlphaOver(MonsterAI m) { foreach (var p in _pops) if (p.T >= 0f && p.M == m) return p.Group.alpha; return 0f; }
        public float ScaleOver(MonsterAI m) { foreach (var p in _pops) if (p.T >= 0f && p.M == m) return p.Root.localScale.x; return 0f; }
        public string GlyphOver(MonsterAI m) { foreach (var p in _pops) if (p.T >= 0f && p.M == m) return p.Glyph.text; return ""; }

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("MonsterAlerts").AddComponent<MonsterAlerts>();
            else Instance.ClearForScene();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -4;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void ClearForScene()
        {
            _watch.Clear(); _player = null; _rescan = 0f;
            foreach (var p in _pops) { p.T = -1f; p.M = null; if (p.Group != null) p.Group.alpha = 0f; }
        }

        float CanvasScale => _canvas != null && _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;

        // Pure rule for noticing / losing her, so it can be tested without moving anyone.
        // Returns the new awareness; `awayFor` accumulates time spent beyond the lose distance.
        public static bool Evaluate(bool aware, float dist, float sight, float dt, ref float awayFor, LookProfile L)
        {
            if (!aware)
            {
                awayFor = 0f;
                return dist <= sight;
            }
            if (dist > sight * Mathf.Max(1f, L.AlertLoseFactor)) awayFor += dt; else awayFor = 0f;
            return awayFor < Mathf.Max(0f, L.AlertLoseSeconds);
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (L.AlertEnabled)
            {
                _rescan -= dt;
                if (_rescan <= 0f)
                {
                    _rescan = 1f;
                    foreach (var m in FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                        if (!_watch.ContainsKey(m)) _watch[m] = new Watch { M = m, Body = m.GetComponent<Combatant>(), Head = SpeechBubble.HeadHeight(m.transform) };
                    if (_player == null) { var pc = FindAnyObjectByType<Morion.Player.PlayerController>(); if (pc != null) _player = pc.transform; }
                }
                if (_player != null) Sense(L, dt);
            }
            Animate(L, dt);
        }

        readonly List<MonsterAI> _gone = new();

        void Sense(LookProfile L, float dt)
        {
            var cam = UnityEngine.Camera.main;
            _gone.Clear();
            foreach (var kv in _watch)
            {
                var w = kv.Value;
                if (w.M == null) { _gone.Add(kv.Key); continue; }
                if (!w.M.isActiveAndEnabled || w.M.Data == null || (w.Body != null && w.Body.IsDead)) { w.Aware = false; w.AwayFor = 0f; continue; }
                if (cam != null && (w.M.transform.position - cam.transform.position).sqrMagnitude > L.AlertMaxDistance * L.AlertMaxDistance) continue;
                Vector3 d = _player.position - w.M.transform.position; d.y = 0f;
                bool was = w.Aware;
                w.Aware = Evaluate(was, d.magnitude, w.M.Data.SightRange, Time.deltaTime, ref w.AwayFor, L);
                if (w.M.Provoked) { w.Aware = true; w.AwayFor = 0f; }   // struck from afar: it's coming for her
                if (!was && w.Aware && Time.time - w.LastAlert >= L.AlertCooldown) { w.LastAlert = Time.time; Show(w.M, true, w.Head); }
                else if (was && !w.Aware) Show(w.M, false, w.Head);
            }
            foreach (var g in _gone) _watch.Remove(g);
            int aware = 0;
            foreach (var kv in _watch) if (kv.Value.Aware) aware++;
            AwareCount = aware;
        }

        // How many creatures are aware of her right now (the combat music layer listens to this).
        public int AwareCount { get; private set; }

        public void Show(MonsterAI m, bool alert, float head = -1f)
        {
            var L = Look;
            if (m == null) return;
            if (head < 0f) head = SpeechBubble.HeadHeight(m.transform);
            Pop p = null;
            foreach (var q in _pops) if (q.M == m && q.T >= 0f) { p = q; break; }
            if (p == null) foreach (var q in _pops) if (q.T < 0f) { p = q; break; }
            if (p == null) { p = Build(); _pops.Add(p); }
            p.M = m; p.T = 0f; p.Alert = alert; p.Head = head;
            p.Life = alert ? L.AlertSeconds : L.LostSeconds;
            p.Glyph.text = alert ? L.AlertGlyph : L.LostGlyph;
            p.Glyph.fontSize = L.AlertSize;
            p.Glyph.color = alert ? L.AlertColor : L.LostColor;
            var o = p.Glyph.GetComponent<Outline>(); if (o != null) o.effectColor = L.AlertOutline;
            if (alert) { Alerts++; Sfx.PlayAlert(); } else Losts++;
        }

        Pop Build()
        {
            if (_font == null)
            {
                var hud = FindAnyObjectByType<HudController>();
                _font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            var go = new GameObject("Alert", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            go.transform.SetParent(transform, false);
            var p = new Pop { Root = (RectTransform)go.transform, Group = go.GetComponent<CanvasGroup>(), Glyph = go.GetComponent<Text>() };
            p.Root.anchorMin = p.Root.anchorMax = Vector2.zero; p.Root.pivot = new Vector2(0.5f, 0f);
            p.Root.sizeDelta = new Vector2(80f, 80f);
            p.Group.alpha = 0f; p.Group.blocksRaycasts = false; p.Group.interactable = false;
            p.Glyph.font = _font; p.Glyph.fontStyle = FontStyle.Bold; p.Glyph.alignment = TextAnchor.LowerCenter;
            p.Glyph.raycastTarget = false; p.Glyph.horizontalOverflow = HorizontalWrapMode.Overflow; p.Glyph.verticalOverflow = VerticalWrapMode.Overflow;
            var o = go.AddComponent<Outline>(); o.effectDistance = new Vector2(2f, -2f);
            return p;
        }

        void Animate(LookProfile L, float dt)
        {
            var cam = UnityEngine.Camera.main;
            bool menu = MenuState.AnyOpen;
            float scale = CanvasScale;
            foreach (var p in _pops)
            {
                if (p.T < 0f) continue;
                p.T += dt;
                if (p.M == null || p.T >= p.Life) { p.T = -1f; p.Group.alpha = 0f; continue; }
                Vector3 at = p.M.transform.position + Vector3.up * (p.Head + L.AlertHeadroom);
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(at) : new Vector3(0f, 0f, -1f);
                if (sp.z <= 0.1f || menu) { p.Group.alpha = 0f; continue; }
                float u = p.T / Mathf.Max(0.1f, p.Life);
                float pop;
                if (p.Alert)
                {
                    // snap up past full size, then settle with one small bounce
                    float a = Mathf.Clamp01(p.T / 0.09f);
                    pop = p.T < 0.09f ? Mathf.Lerp(0.3f, L.AlertPop, a * a)
                        : 1f + (L.AlertPop - 1f) * Mathf.Exp(-(p.T - 0.09f) * 9f) * Mathf.Cos((p.T - 0.09f) * 22f);
                }
                else pop = Mathf.Lerp(0.7f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(p.T / 0.25f), 3f));
                p.Root.localScale = new Vector3(pop, pop, 1f);
                float tilt = p.Alert ? 0f : Mathf.Sin(p.T * 5f) * 8f;
                p.Root.localRotation = Quaternion.Euler(0f, 0f, tilt);
                float rise = L.AlertRise * (1f - Mathf.Pow(1f - Mathf.Clamp01(u), 2f));
                p.Root.anchoredPosition = new Vector2(sp.x, sp.y) / scale + new Vector2(0f, rise);
                p.Group.alpha = Mathf.Clamp01(p.T / 0.05f) * Mathf.Clamp01((p.Life - p.T) / 0.25f);
            }
        }

        internal void ResetForTest() { foreach (var p in _pops) { p.T = -1f; p.Group.alpha = 0f; } }
    }
}
