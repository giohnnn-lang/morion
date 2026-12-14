using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_CODEXNEW: the first time the heroine beats a kind of creature (GameState.FirstKill on her own state), a
    // card slides in from the right edge of the screen: a small gold diamond, "도감 등록!", the creature's name
    // large, and the key that opens the codex. A gleam sweeps across it once, it holds, then slides back out and
    // fades. Several new kinds in a row queue up and play one after another. Hidden while a menu is open (it keeps
    // its place). Names come from the creatures' own data in the scene. Tunables: LookProfile.CodexNew*.
    public class CodexNew : MonoBehaviour
    {
        public static CodexNew Instance { get; private set; }

        // read-outs for the self-test
        public int Shown { get; private set; }
        public int Queued => _queue.Count;
        public string Current { get; private set; } = "";
        public float Alpha => _group != null ? _group.alpha : 0f;
        public float SlideNow { get; private set; }   // px still off its resting place (to the right)
        public float GleamNow { get; private set; }   // 0..1 across the card while it sweeps, -1 otherwise

        CanvasGroup _group;
        RectTransform _root, _gleam, _diamond;
        Text _label, _name, _hint;
        Image _diamondImg, _gleamImg;
        readonly List<Shadow> _shadows = new();
        float _t = -1f;
        readonly Queue<string> _queue = new();
        readonly Dictionary<string, string> _names = new();
        PlayerController _player;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("CodexNew").AddComponent<CodexNew>();
            GameState.FirstKill -= OnFirstKill;
            GameState.FirstKill += OnFirstKill;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static void OnFirstKill(GameState st, string id)
        {
            var self = Instance;
            if (self == null || st == null) return;
            if (self._player == null) self._player = FindAnyObjectByType<PlayerController>();
            if (self._player == null || self._player.State != st) return;   // only her own codex
            self.Enqueue(self.NameOf(id));
        }

        // ---- pure rules ----
        // How visible the card is t s in, over a life of `life` s with `fadeIn` and `fadeOut` s at the ends.
        public static float CodexNewAlpha(float t, float life, float fadeIn, float fadeOut)
        {
            if (t < 0f || t >= life) return 0f;
            float a = Mathf.Min(Mathf.Clamp01(t / Mathf.Max(0.01f, fadeIn)), Mathf.Clamp01((life - t) / Mathf.Max(0.01f, fadeOut)));
            return a * a * (3f - 2f * a);
        }
        // How far off its place (px, to the right) it is: slides in over `slideIn` s with a soft landing, and back out
        // over the last `fadeOut` s; 0 while it holds.
        public static float CodexNewSlide(float t, float life, float slideIn, float fadeOut, float distance)
        {
            float d = Mathf.Max(0f, distance);
            if (t <= 0f) return d;
            if (t >= life) return d;
            float inK = Mathf.Clamp01(t / Mathf.Max(0.01f, slideIn));
            float inOff = Mathf.Pow(1f - inK, 3f);
            float outK = Mathf.Clamp01((t - (life - Mathf.Max(0.01f, fadeOut))) / Mathf.Max(0.01f, fadeOut));
            float outOff = outK * outK;
            return d * Mathf.Max(inOff, outOff);
        }
        // Where the gleam is across the card (0..1) t s in, sweeping from `at` for `dur` s; -1 outside the sweep.
        public static float CodexNewGleam(float t, float at, float dur)
        {
            float u = (t - at) / Mathf.Max(0.01f, dur);
            return u < 0f || u > 1f ? -1f : u;
        }

        public void Enqueue(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (!Look.CodexNewEnabled) return;
            _queue.Enqueue(name);
        }

        string NameOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (_names.TryGetValue(id, out var n)) return n;
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsInactive.Include))
                if (ai.Data != null && !string.IsNullOrEmpty(ai.Data.Id) && !_names.ContainsKey(ai.Data.Id))
                    _names[ai.Data.Id] = string.IsNullOrEmpty(ai.Data.DisplayName) ? ai.Data.Id : ai.Data.DisplayName;
            return _names.TryGetValue(id, out n) ? n : id;
        }

        void Build()
        {
            var L = Look;
            var go = new GameObject("CodexCard", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(1f, 0.5f); _root.pivot = new Vector2(1f, 0.5f);
            _root.sizeDelta = new Vector2(L.CodexNewWidth, L.CodexNewHeight);
            var bg = go.GetComponent<Image>(); bg.raycastTarget = false;
            bg.color = L.CodexNewPanel;
            UiSkin.Panel(bg);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;

            var hud = FindAnyObjectByType<HudController>();
            Font font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var dg = new GameObject("Diamond", typeof(RectTransform), typeof(Image));
            dg.transform.SetParent(_root, false);
            _diamond = (RectTransform)dg.transform;
            _diamond.anchorMin = _diamond.anchorMax = _diamond.pivot = new Vector2(0f, 0.5f);
            _diamond.anchoredPosition = new Vector2(30f, 6f);
            _diamond.sizeDelta = new Vector2(22f, 22f);
            _diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var di = dg.GetComponent<Image>(); _diamondImg = di; di.raycastTarget = false; di.sprite = UiSkin.Rounded(6f, 0f, true, 0.25f); di.type = Image.Type.Sliced;

            _label = MakeText("Label", font, L.CodexNewLabelSize, new Vector2(68f, 22f), FontStyle.Bold);
            _name = MakeText("Name", font, L.CodexNewNameSize, new Vector2(68f, -8f), FontStyle.Bold);
            _hint = MakeText("Hint", font, L.CodexNewHintSize, new Vector2(68f, -36f), FontStyle.Normal);

            var gl = new GameObject("Gleam", typeof(RectTransform), typeof(Image));
            gl.transform.SetParent(_root, false);
            _gleam = (RectTransform)gl.transform;
            _gleam.anchorMin = new Vector2(0f, 0.12f); _gleam.anchorMax = new Vector2(0f, 0.88f); _gleam.pivot = new Vector2(0.5f, 0.5f);
            _gleam.sizeDelta = new Vector2(L.CodexNewGleamWidth, 0f);
            _gleam.localRotation = Quaternion.Euler(0f, 0f, -14f);
            var gi = gl.GetComponent<Image>(); _gleamImg = gi; gi.raycastTarget = false; gi.color = Color.clear;
        }

        Text MakeText(string name, Font font, int size, Vector2 pos, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(Look.CodexNewWidth - 84f, size + 10f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>(); sh.effectDistance = new Vector2(1f, -1.5f); _shadows.Add(sh);
            return t;
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool menu = MenuState.AnyOpen;
            if (_t < 0f)
            {
                if (_queue.Count == 0 || menu || !L.CodexNewEnabled) { _group.alpha = 0f; SlideNow = 0f; GleamNow = -1f; return; }
                Current = _queue.Dequeue();
                _t = 0f; Shown++;
                _label.text = L.CodexNewLabel;
                _name.text = Current;
                _hint.text = L.CodexNewHint;
            }
            if (!menu) _t += dt;   // a menu holds it where it is
            Animate(L, menu);
        }

        void Animate(LookProfile L, bool menu)
        {
            float life = Mathf.Max(1f, L.CodexNewSeconds);
            if (_t >= life) { _t = -1f; Current = ""; _group.alpha = 0f; SlideNow = 0f; GleamNow = -1f; return; }
            float a = CodexNewAlpha(_t, life, L.CodexNewFadeIn, L.CodexNewFadeOut);
            _group.alpha = menu ? 0f : a;
            SlideNow = CodexNewSlide(_t, life, L.CodexNewSlideIn, L.CodexNewFadeOut, L.CodexNewSlidePx);
            _root.anchoredPosition = new Vector2(-L.CodexNewMargin + SlideNow, L.CodexNewY);
            _root.sizeDelta = new Vector2(L.CodexNewWidth, L.CodexNewHeight);
            _label.color = L.CodexNewLabelColor; _name.color = L.CodexNewNameColor; _hint.color = L.CodexNewHintColor;
            foreach (var sh in _shadows) sh.effectColor = L.CodexNewShadow;
            // the diamond pops in with a small overshoot and keeps a faint pulse
            float pop = Mathf.Clamp01(_t / 0.35f);
            float s = pop < 1f ? 1f + Mathf.Sin(pop * Mathf.PI) * 0.35f * (1f - pop * 0.5f) : 1f + 0.06f * Mathf.Sin(_t * 5f);
            _diamond.localScale = Vector3.one * s * Mathf.Clamp01(pop * 3f);
            _diamondImg.color = L.CodexNewDiamond;
            // the gleam sweeps once across
            GleamNow = CodexNewGleam(_t, L.CodexNewGleamAt, L.CodexNewGleamSeconds);
            var gi = _gleamImg;
            if (GleamNow < 0f) gi.color = Color.clear;
            else
            {
                _gleam.anchoredPosition = new Vector2(Mathf.Lerp(-10f, L.CodexNewWidth + 10f, GleamNow), 0f);
                var c = L.CodexNewGleamColor; c.a *= Mathf.Sin(GleamNow * Mathf.PI);
                gi.color = c;
            }
        }

        internal void ResetForTest() { _queue.Clear(); _t = -1f; Current = ""; if (_group != null) _group.alpha = 0f; SlideNow = 0f; GleamNow = -1f; }
        internal static void HookForTest(GameState st, string id) => OnFirstKill(st, id);
        internal string NameOfForTest(string id) => NameOf(id);
    }
}
