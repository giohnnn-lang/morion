using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // Several creatures felled close together: when one falls within MultiKillWindow of the last, a word pops up
    // high in the middle of the screen ("더블 처치!", "트리플 처치!", ...), each count with its own colour. It pops
    // in large and settles, holds, then fades; a further kill upgrades the word and pops it again. Watches the
    // global damage feed for kills of creatures; unscaled time. Tunables: LookProfile.MultiKill*.
    public class MultiKillBanner : MonoBehaviour
    {
        public static MultiKillBanner Instance { get; private set; }

        RectTransform _root;
        Text _text;
        CanvasGroup _group;
        float _lastKill = -99f, _shownAt = -99f;
        int _run;

        // read-outs for the self-test
        public int Run => _run;
        public int Banners { get; private set; }
        public int LastCount { get; private set; }
        public string LastText => _text != null ? _text.text : "";
        public float Alpha => _group != null ? _group.alpha : 0f;
        public float Scale => _root != null ? _root.localScale.x : 1f;
        public Color LastColor => _text != null ? _text.color : Color.clear;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("MultiKillBanner").AddComponent<MultiKillBanner>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // The word for `n` kills in a row ("" below 2).
        public static string Title(LookProfile L, int n)
        {
            if (L == null || n < 2) return "";
            int i = n - 2;
            if (L.MultiKillWords != null && i < L.MultiKillWords.Length && !string.IsNullOrEmpty(L.MultiKillWords[i])) return L.MultiKillWords[i];
            return string.Format(string.IsNullOrEmpty(L.MultiKillMore) ? "{0}" : L.MultiKillMore, n);
        }

        public static Color ColorFor(LookProfile L, int n)
        {
            if (L == null || L.MultiKillColors == null || L.MultiKillColors.Length == 0) return Color.white;
            return L.MultiKillColors[Mathf.Clamp(n - 2, 0, L.MultiKillColors.Length - 1)];
        }

        // The run after a kill at `now`, given the last kill time.
        public static int NextRun(int run, float last, float now, float window) => now - last <= Mathf.Max(0.05f, window) ? run + 1 : 1;

        // Banner strength and scale at age t.
        public static float AlphaAt(float t, float hold, float fade)
        {
            if (t < 0f) return 0f;
            if (t <= hold) return 1f;
            return fade > 1e-4f ? Mathf.Clamp01(1f - (t - hold) / fade) : 0f;
        }
        public static float ScaleAt(float t, float pop)
        {
            float k = Mathf.Clamp01(t / 0.18f);
            float e = 1f - (1f - k) * (1f - k);
            return Mathf.Lerp(Mathf.Max(1f, pop), 1f, e) + Mathf.Sin(k * Mathf.PI) * 0.06f;
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (!killed || c == null || c.IsPlayer) return;
            Kill(Time.unscaledTime);
        }

        void Kill(float now)
        {
            var L = Look;
            if (!L.MultiKillEnabled) { _run = 0; return; }
            _run = NextRun(_run, _lastKill, now, L.MultiKillWindow);
            _lastKill = now;
            if (_run < 2) return;
            Ensure();
            _text.text = Title(L, _run);
            _text.color = ColorFor(L, _run);
            _shownAt = now;
            Banners++; LastCount = _run;
        }

        void Ensure()
        {
            if (_root != null) return;
            var L = Look;
            var go = new GameObject("Banner", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0f); _root.pivot = new Vector2(0.5f, 0.5f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(_root, false);
            var rt = (RectTransform)t.transform;
            rt.sizeDelta = new Vector2(900f, L.MultiKillFontSize + 30f);
            _text = t.GetComponent<Text>();
            var hud = FindAnyObjectByType<HudController>();
            _text.font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = L.MultiKillFontSize; _text.fontStyle = FontStyle.Bold; _text.alignment = TextAnchor.MiddleCenter;
            _text.raycastTarget = false; _text.horizontalOverflow = HorizontalWrapMode.Overflow; _text.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.Text(_text);
            var o = t.AddComponent<Outline>(); o.effectColor = new Color(0.28f, 0.12f, 0.06f, 0.85f); o.effectDistance = new Vector2(2f, -2f);
            var sh = t.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.35f); sh.effectDistance = new Vector2(0f, -4f);
        }

        void LateUpdate()
        {
            if (_root == null) return;
            var L = Look;
            float t = Time.unscaledTime - _shownAt;
            float a = MenuState.AnyOpen ? 0f : AlphaAt(t, L.MultiKillHold, L.MultiKillFade);
            _group.alpha = a;
            _root.localScale = Vector3.one * ScaleAt(t, L.MultiKillPop);
            _root.anchoredPosition = new Vector2(0f, 1080f * Mathf.Clamp01(L.MultiKillHeight) + Mathf.Clamp01(t / 0.3f) * 6f);
        }

        // ---- test hooks ----
        internal void KillForTest(float now) => Kill(now);
        internal void ResetForTest() { _run = 0; _lastKill = -99f; _shownAt = -99f; if (_group != null) _group.alpha = 0f; }
        internal static MultiKillBanner EnsureForTest()
        {
            if (Instance == null) new GameObject("MultiKillBanner").AddComponent<MultiKillBanner>();
            return Instance;
        }
    }
}
