using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // When the heroine walks into a new area its name fades in at the top of the screen: the title, a small
    // subtitle under it, and two thin lines that grow out either side; it holds, then fades. Areas come from
    // LookProfile.Regions (anchored on scene objects by name, so no scene edit) with a fallback name for the
    // open field. A short settle time and an exit margin keep it from flickering on a border; the same title
    // does not repeat within RegionRepeatGap. Hidden while a menu is open. Tunables: LookProfile.Region*.
    public class RegionTitle : MonoBehaviour
    {
        public static RegionTitle Instance { get; private set; }

        // read-outs for the self-test
        public string Current { get; private set; } = "";
        public string Shown => _title != null ? _title.text : "";
        public float Alpha => _group != null ? _group.alpha : 0f;
        public int Titles { get; private set; }

        CanvasGroup _group;
        RectTransform _root, _lineL, _lineR;
        Text _title, _sub;
        Transform _player;
        string _pending = "";
        float _pendingFor, _t = -1f, _bootAt;
        readonly System.Collections.Generic.Dictionary<string, float> _lastShown = new();
        readonly System.Collections.Generic.Dictionary<string, Transform> _anchors = new();
        float _anchorScan;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("RegionTitle").AddComponent<RegionTitle>();
            else Instance.OnSceneStart();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Build();
            OnSceneStart();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnSceneStart()
        {
            _bootAt = Time.unscaledTime; Current = ""; _pending = ""; _player = null;
            _anchors.Clear(); _anchorScan = 0f;
        }

        void Build()
        {
            var L = Look;
            var go = new GameObject("Region", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1f); _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = new Vector2(900f, 120f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;
            var hud = FindAnyObjectByType<HudController>();
            Font font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _title = MakeText("Title", font, L.RegionTitleSize, new Vector2(0f, 10f));
            _title.fontStyle = FontStyle.Bold;
            _sub = MakeText("Subtitle", font, L.RegionSubtitleSize, new Vector2(0f, -30f));
            _lineL = MakeLine("LineL", new Vector2(1f, 0.5f));
            _lineR = MakeLine("LineR", new Vector2(0f, 0.5f));
        }

        Text MakeText(string name, Font font, int size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900f, size + 14f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>(); sh.effectDistance = new Vector2(1.5f, -2f);
            return t;
        }

        RectTransform MakeLine(string name, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = pivot;
            rt.sizeDelta = new Vector2(0f, 2f);
            go.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        Transform Anchor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_anchors.TryGetValue(name, out var t) && t != null) return t;
            var go = GameObject.Find(name);
            t = go != null ? go.transform : null;
            _anchors[name] = t;
            return t;
        }

        // Which area this point is in. `current` gets the exit margin, so leaving needs a few more metres.
        public string RegionAt(Vector3 p, string current, out string subtitle)
        {
            var L = Look;
            if (L.Regions != null)
                foreach (var r in L.Regions)
                {
                    if (r == null || string.IsNullOrEmpty(r.Name)) continue;
                    var a = Anchor(r.Anchor);
                    Vector3 c = a != null ? a.position + r.Offset : new Vector3(r.Center.x, 0f, r.Center.y);
                    float rad = r.Radius + (r.Name == current ? Mathf.Max(0f, L.RegionExitMargin) : 0f);
                    float dx = p.x - c.x, dz = p.z - c.z;
                    if (dx * dx + dz * dz <= rad * rad) { subtitle = r.Subtitle ?? ""; return r.Name; }
                }
            subtitle = L.RegionFallbackSubtitle ?? "";
            return L.RegionFallbackName ?? "";
        }

        public void Show(string name, string subtitle)
        {
            Titles++;
            _title.text = name; _sub.text = subtitle ?? "";
            _t = 0f;
            _lastShown[name] = Time.unscaledTime;
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (L.RegionsEnabled)
            {
                if (_player == null) { var pc = FindAnyObjectByType<Morion.Player.PlayerController>(); if (pc != null) _player = pc.transform; }
                _anchorScan -= dt;
                if (_anchorScan <= 0f) { _anchorScan = 2f; _anchors.Clear(); }
                if (_player != null && Time.unscaledTime - _bootAt >= L.RegionStartDelay)
                {
                    string here = RegionAt(_player.position, Current, out var sub);
                    if (here != Current)
                    {
                        if (here != _pending) { _pending = here; _pendingFor = 0f; }
                        _pendingFor += dt;
                        if (_pendingFor >= Mathf.Max(0f, L.RegionSettle) || Current.Length == 0)
                        {
                            Current = here; _pending = "";
                            bool recent = _lastShown.TryGetValue(here, out var at) && Time.unscaledTime - at < L.RegionRepeatGap;
                            if (!recent && here.Length > 0) Show(here, sub);
                        }
                    }
                    else _pending = "";
                }
            }
            Animate(L, dt);
        }

        void Animate(LookProfile L, float dt)
        {
            if (_t < 0f) { if (_group.alpha != 0f) _group.alpha = 0f; return; }
            _t += dt;
            float life = Mathf.Max(1f, L.RegionTitleSeconds);
            float a = Mathf.Min(Mathf.Clamp01(_t / 0.45f), Mathf.Clamp01((life - _t) / 0.6f));
            bool menu = MenuState.AnyOpen;
            _group.alpha = menu ? 0f : a * a * (3f - 2f * a);
            _root.anchoredPosition = new Vector2(0f, L.RegionTitleY + 8f * (1f - Mathf.Clamp01(_t / 0.6f)));
            // the title opens up a little (letter spacing is not available on legacy Text: a gentle scale instead)
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t / 0.9f), 3f);
            _title.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, open);
            _title.color = L.RegionTitleColor; _sub.color = L.RegionSubtitleColor;
            var shT = _title.GetComponent<Shadow>(); if (shT != null) shT.effectColor = L.RegionShadowColor;
            var shS = _sub.GetComponent<Shadow>(); if (shS != null) shS.effectColor = L.RegionShadowColor;
            // lines grow out from beside the title
            float half = _title.preferredWidth * 0.5f + 22f;
            float len = L.RegionLineLength * (1f - Mathf.Pow(1f - Mathf.Clamp01((_t - 0.15f) / 0.7f), 3f));
            _lineL.anchoredPosition = new Vector2(-half, 10f); _lineR.anchoredPosition = new Vector2(half, 10f);
            _lineL.sizeDelta = _lineR.sizeDelta = new Vector2(len, 2f);
            _lineL.GetComponent<Image>().color = _lineR.GetComponent<Image>().color = L.RegionLineColor;
            if (_t >= life) { _t = -1f; _group.alpha = 0f; }
        }

        internal void ResetForTest() { _t = -1f; _group.alpha = 0f; _lastShown.Clear(); }
    }
}
