using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // Villagers speak in a warm rounded bubble above their heads instead of only in the log line: name tag,
    // the line typed out, a little tail pointing at the speaker, then it fades. A new line from the same
    // speaker replaces the current one (pressing E again skips ahead); Say(..., queue: true) waits for the
    // current line instead (farewell lines said one after another). Hidden while a menu is open, when the
    // speaker is behind the camera, or once she walks away. The log line is kept as the history.
    // Tunables: LookProfile.Speech*.
    public class SpeechBubble : MonoBehaviour
    {
        public static SpeechBubble Instance { get; private set; }

        class Bubble
        {
            public Transform Speaker;
            public float Head;
            public RectTransform Root;
            public CanvasGroup Group;
            public Text Body, Name;
            public RectTransform NameRt;
            public string Line = "";
            public float T, Hold;
            public int Shown;
            public readonly Queue<string> Pending = new();
        }

        readonly List<Bubble> _bubbles = new();
        Canvas _canvas;
        Transform _player;
        Font _font;

        static LookProfile Look => UiSkin.Look;

        public static void Say(Transform speaker, string who, string line, bool queue = false)
        {
            if (speaker == null || string.IsNullOrEmpty(line) || !Look.SpeechEnabled) return;
            if (Instance == null) new GameObject("SpeechBubbles").AddComponent<SpeechBubble>();
            Instance.Show(speaker, who, line, queue);
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -2;   // over the monster bars, under the HUD panels and menus
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        Font UiFont()
        {
            if (_font != null) return _font;
            // the log line's font already shows Korean in builds; fall back to the built-in one
            var hud = FindAnyObjectByType<HudController>();
            _font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        Bubble Find(Transform speaker)
        {
            foreach (var b in _bubbles) if (b.Speaker == speaker) return b;
            return null;
        }

        void Show(Transform speaker, string who, string line, bool queue)
        {
            var b = Find(speaker);
            if (b == null) { b = Build(speaker); _bubbles.Add(b); }
            b.Name.text = who ?? "";
            b.NameRt.gameObject.SetActive(!string.IsNullOrEmpty(who));
            // a line is in progress from the moment Begin() runs (its alpha is still 0 in that frame), until
            // LateUpdate switches the bubble off at the end of its fade
            bool busy = b.Root.gameObject.activeSelf && !string.IsNullOrEmpty(b.Line);
            if (queue && busy) { b.Pending.Enqueue(line); return; }
            if (!queue) b.Pending.Clear();
            Begin(b, line);
        }

        void Begin(Bubble b, string line)
        {
            var L = Look;
            b.Line = line; b.T = 0f; b.Shown = 0; b.Body.text = "";
            b.Hold = Mathf.Max(0.5f, L.SpeechHoldBase + L.SpeechHoldPerChar * line.Length);
            // size the bubble for the whole line up front so it doesn't grow while typing
            float maxW = Mathf.Max(160f, L.SpeechMaxWidth);
            var one = b.Body.GetGenerationSettings(new Vector2(10000f, 100f));
            one.horizontalOverflow = HorizontalWrapMode.Overflow;
            float wide = b.Body.cachedTextGeneratorForLayout.GetPreferredWidth(line, one) / b.Body.pixelsPerUnit;
            float w = Mathf.Min(maxW, wide + 2f);
            var wrap = b.Body.GetGenerationSettings(new Vector2(w, 100f));
            float h = b.Body.cachedTextGeneratorForLayout.GetPreferredHeight(line, wrap) / b.Body.pixelsPerUnit;
            b.Root.sizeDelta = new Vector2(w + 36f, Mathf.Max(30f, h) + 26f);
            b.Root.gameObject.SetActive(true);
            b.Root.localScale = Vector3.one * Mathf.Clamp(L.SpeechPop, 0.3f, 1f);
            b.Group.alpha = 0f;
        }

        Bubble Build(Transform speaker)
        {
            var L = Look;
            var b = new Bubble { Speaker = speaker, Head = HeadHeight(speaker) };
            var go = new GameObject("Bubble", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(transform, false);
            b.Root = (RectTransform)go.transform;
            b.Root.anchorMin = b.Root.anchorMax = Vector2.zero;
            b.Root.pivot = new Vector2(0.5f, 0f);
            b.Group = go.GetComponent<CanvasGroup>();
            b.Group.blocksRaycasts = false; b.Group.interactable = false;
            var back = go.GetComponent<Image>();
            back.raycastTarget = false;
            back.sprite = UiSkin.Rounded(18f, 0f, true, 0.06f); back.type = Image.Type.Sliced;
            back.color = L.SpeechBack;

            // tail: a small diamond tucked under the middle of the bubble
            var tail = new GameObject("Tail", typeof(RectTransform), typeof(Image));
            tail.transform.SetParent(go.transform, false);
            var trt = (RectTransform)tail.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f);
            trt.sizeDelta = new Vector2(18f, 18f);
            trt.anchoredPosition = new Vector2(0f, 1f);
            trt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var timg = tail.GetComponent<Image>(); timg.color = L.SpeechBack; timg.raycastTarget = false;
            tail.transform.SetAsFirstSibling();

            var body = new GameObject("Line", typeof(RectTransform), typeof(Text));
            body.transform.SetParent(go.transform, false);
            var brt = (RectTransform)body.transform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(18f, 12f); brt.offsetMax = new Vector2(-18f, -14f);
            b.Body = body.GetComponent<Text>();
            b.Body.font = UiFont(); b.Body.fontSize = L.SpeechFontSize; b.Body.color = L.SpeechTextColor;
            b.Body.alignment = TextAnchor.MiddleCenter; b.Body.horizontalOverflow = HorizontalWrapMode.Wrap;
            b.Body.verticalOverflow = VerticalWrapMode.Overflow; b.Body.raycastTarget = false; b.Body.supportRichText = false;

            var tag = new GameObject("Name", typeof(RectTransform), typeof(Image));
            tag.transform.SetParent(go.transform, false);
            b.NameRt = (RectTransform)tag.transform;
            b.NameRt.anchorMin = b.NameRt.anchorMax = new Vector2(0f, 1f);
            b.NameRt.pivot = new Vector2(0f, 0.5f);
            b.NameRt.anchoredPosition = new Vector2(14f, 2f);
            var timg2 = tag.GetComponent<Image>();
            timg2.sprite = UiSkin.Rounded(12f, 0f, true, 0f); timg2.type = Image.Type.Sliced;
            timg2.color = L.SpeechNameBack; timg2.raycastTarget = false;
            var nameGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(tag.transform, false);
            var nrt = (RectTransform)nameGo.transform;
            nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.one; nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            b.Name = nameGo.GetComponent<Text>();
            b.Name.font = UiFont(); b.Name.fontSize = L.SpeechNameSize; b.Name.color = L.SpeechNameColor;
            b.Name.alignment = TextAnchor.MiddleCenter; b.Name.raycastTarget = false; b.Name.fontStyle = FontStyle.Bold;
            b.NameRt.sizeDelta = new Vector2(90f, 24f);
            go.SetActive(false);
            return b;
        }

        internal static float HeadHeight(Transform t)
        {
            float top = float.NegativeInfinity;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                top = Mathf.Max(top, r.bounds.max.y);
            }
            return float.IsNegativeInfinity(top) ? 2f : Mathf.Clamp(top - t.position.y, 0.8f, 4f);
        }

        void LateUpdate()
        {
            var L = Look;
            var cam = UnityEngine.Camera.main;
            if (_player == null) { var p = FindAnyObjectByType<Morion.Player.PlayerController>(); if (p != null) _player = p.transform; }
            bool menu = Morion.MenuState.AnyOpen;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float scale = _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
            for (int i = _bubbles.Count - 1; i >= 0; i--)
            {
                var b = _bubbles[i];
                if (b.Speaker == null) { if (b.Root != null) Destroy(b.Root.gameObject); _bubbles.RemoveAt(i); continue; }
                if (!b.Root.gameObject.activeSelf) continue;

                b.T += dt;
                float typeTime = b.Line.Length / Mathf.Max(1f, L.SpeechCharsPerSec);
                int want = Mathf.Min(b.Line.Length, Mathf.FloorToInt(b.T * Mathf.Max(1f, L.SpeechCharsPerSec)) + 1);
                if (want != b.Shown) { b.Shown = want; b.Body.text = b.Line.Substring(0, want); }
                float end = typeTime + b.Hold;
                float fade = Mathf.Max(0.05f, L.SpeechFade);
                float a = b.T < fade ? b.T / fade : b.T > end ? 1f - (b.T - end) / fade : 1f;
                float pop = Mathf.Lerp(Mathf.Clamp(L.SpeechPop, 0.3f, 1f), 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(b.T / 0.18f), 3f));
                b.Root.localScale = new Vector3(pop, pop, 1f);
                if (b.T > end + fade)
                {
                    if (b.Pending.Count > 0) { Begin(b, b.Pending.Dequeue()); continue; }
                    b.Root.gameObject.SetActive(false); b.Group.alpha = 0f; continue;
                }
                bool far = _player != null && (_player.position - b.Speaker.position).sqrMagnitude > L.SpeechHideDistance * L.SpeechHideDistance;
                if (far) { b.Pending.Clear(); b.T = Mathf.Max(b.T, end); }   // walking away: let it fade now
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(b.Speaker.position + Vector3.up * (b.Head + L.SpeechHeadGap)) : new Vector3(-1000f, -1000f, -1f);
                bool visible = sp.z > 0.1f && !menu;
                b.Root.anchoredPosition = new Vector2(sp.x, sp.y) / scale;
                b.Group.alpha = visible ? Mathf.Clamp01(a) : 0f;
                // name tag sized to the name
                float nw = b.Name.preferredWidth + 20f;
                if (Mathf.Abs(b.NameRt.sizeDelta.x - nw) > 0.5f) b.NameRt.sizeDelta = new Vector2(nw, 24f);
            }
        }

        // Self-test reads.
        public bool TryGet(Transform speaker, out string shown, out string line, out float alpha, out Vector2 screen, out int pending)
        {
            var b = Find(speaker);
            shown = line = ""; alpha = 0f; screen = Vector2.zero; pending = 0;
            if (b == null || !b.Root.gameObject.activeSelf) return false;
            shown = b.Body.text; line = b.Line; alpha = b.Group.alpha; pending = b.Pending.Count;
            float scale = _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
            screen = b.Root.anchoredPosition * scale;
            return true;
        }
    }
}
