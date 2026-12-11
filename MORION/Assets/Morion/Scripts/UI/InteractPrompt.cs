using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // Two small world-anchored UI hints, drawn on a screen overlay so they stay crisp:
    //  - interact prompt: a dark chip with a cream key cap, "[E] 대화" / "상점" / "보고하기" / "열기", over whatever
    //    the soft outline (InteractHighlight) says is in reach right now; pops in, fades out, steps aside while
    //    that villager's speech bubble is up;
    //  - quest markers: a gold "!" badge over a villager who has a quest to give and a green "?" when one is ready
    //    to turn in; bobs gently, gives a little squash-bounce now and then, shrinks with distance.
    // Hidden while a menu is open or the spot is behind the camera. Tunables: LookProfile.Prompt*, Marker*.
    public class InteractPrompt : MonoBehaviour
    {
        public static InteractPrompt Instance { get; private set; }

        class Marker
        {
            public QuestGiver Giver;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Badge;
            public Text Glyph;
            public float Head, Pop = 1f, PopVel, Phase;
            public string Shown = "";
        }

        readonly List<Marker> _markers = new();
        Canvas _canvas;
        Font _font;
        Transform _player;
        float _rescan;

        RectTransform _prompt;
        CanvasGroup _promptGroup;
        Image _promptBack, _keyBack;
        Text _promptLabel, _keyText;
        Component _promptTarget;
        float _promptHead, _promptT;
        readonly Dictionary<Transform, float> _heads = new();

        // read-outs for the self-test
        public bool PromptVisible => _promptGroup != null && _promptGroup.alpha > 0.5f;
        public float PromptAlpha => _promptGroup != null ? _promptGroup.alpha : 0f;
        public string PromptLabel => _promptLabel != null ? _promptLabel.text : "";
        public Component PromptTarget => _promptTarget;
        public Vector2 PromptScreen => _prompt != null ? _prompt.anchoredPosition * CanvasScale : Vector2.zero;
        float CanvasScale => _canvas != null && _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("InteractPrompt").AddComponent<InteractPrompt>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -3;   // under the speech bubbles, over the world
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        Font UiFont()
        {
            if (_font != null) return _font;
            var hud = FindAnyObjectByType<HudController>();
            _font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        float Head(Transform t)
        {
            if (t == null) return 1.5f;
            if (!_heads.TryGetValue(t, out var h)) { h = SpeechBubble.HeadHeight(t); _heads[t] = h; }
            return h;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static RectTransform Stretch(Component c, Vector2 min, Vector2 max)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = min; rt.offsetMax = max;
            return rt;
        }

        void EnsurePrompt()
        {
            if (_prompt != null) return;
            var L = Look;
            var go = new GameObject("Prompt", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(transform, false);
            _prompt = (RectTransform)go.transform;
            _prompt.anchorMin = _prompt.anchorMax = Vector2.zero;
            _prompt.pivot = new Vector2(0.5f, 0f);
            _promptGroup = go.GetComponent<CanvasGroup>(); _promptGroup.alpha = 0f;
            _promptGroup.blocksRaycasts = false; _promptGroup.interactable = false;
            _promptBack = go.GetComponent<Image>(); _promptBack.raycastTarget = false;
            _promptBack.sprite = UiSkin.Rounded(16f, 0f, true, 0.1f); _promptBack.type = Image.Type.Sliced;

            var key = new GameObject("Key", typeof(RectTransform), typeof(Image));
            key.transform.SetParent(go.transform, false);
            var krt = (RectTransform)key.transform;
            krt.anchorMin = krt.anchorMax = new Vector2(0f, 0.5f); krt.pivot = new Vector2(0f, 0.5f);
            krt.anchoredPosition = new Vector2(6f, 1f);
            _keyBack = key.GetComponent<Image>(); _keyBack.raycastTarget = false;
            _keyBack.sprite = UiSkin.Rounded(7f, 0f, true, 0.22f); _keyBack.type = Image.Type.Sliced;
            _keyText = MakeText(key.transform, "E", UiFont(), L.PromptFontSize, TextAnchor.MiddleCenter);
            _keyText.text = "E"; _keyText.fontStyle = FontStyle.Bold;
            Stretch(_keyText, Vector2.zero, Vector2.zero);

            _promptLabel = MakeText(go.transform, "Label", UiFont(), L.PromptFontSize, TextAnchor.MiddleLeft);
            var lrt = (RectTransform)_promptLabel.transform;
            lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 1f); lrt.pivot = new Vector2(0f, 0.5f);
            go.SetActive(true);
        }

        static string LabelFor(Component c)
        {
            if (c is Shopkeeper) return "상점";
            if (c is QuestGiver q) return q.QuestState == "Ready" ? "보고하기" : "대화";
            if (c is Interactable) return "열기";
            return "";
        }

        public static string GlyphFor(QuestGiver g)
        {
            if (g == null || g.Quest == null || !g.isActiveAndEnabled) return "";
            string s = g.QuestState;
            return s == "NotAccepted" ? "!" : s == "Ready" ? "?" : "";
        }

        static bool BubbleUp(Transform t)
        {
            var sb = SpeechBubble.Instance;
            return sb != null && t != null && sb.TryGet(t, out _, out _, out var a, out _, out _) && a > 0.05f;
        }

        void LateUpdate()
        {
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool menu = MenuState.AnyOpen;
            if (_player == null) { var pc = FindAnyObjectByType<Morion.Player.PlayerController>(); if (pc != null) _player = pc.transform; }
            float promptLift = UpdatePrompt(L, cam, dt, menu);
            UpdateMarkers(L, cam, dt, menu, promptLift);
        }

        // Returns how far (px at 1080p) the prompt pushes up a marker on the same villager.
        float UpdatePrompt(LookProfile L, UnityEngine.Camera cam, float dt, bool menu)
        {
            if (!L.PromptEnabled) { if (_promptGroup != null) _promptGroup.alpha = 0f; return 0f; }
            EnsurePrompt();
            var h = InteractHighlight.Instance;
            Component target = h != null ? h.Current : null;
            bool inReach = target != null && h.TargetAlpha >= 0.99f;
            if (inReach && target != _promptTarget)
            {
                _promptTarget = target;
                _promptHead = Head(target.transform);
                _promptT = 0f;
            }
            string label = inReach ? LabelFor(target) : PromptLabel;
            if (label != PromptLabel)
            {
                _promptLabel.text = label;
                _keyText.fontSize = L.PromptFontSize; _promptLabel.fontSize = L.PromptFontSize;
                float key = L.PromptFontSize + 10f;
                ((RectTransform)_keyBack.transform).sizeDelta = new Vector2(key, key);
                float w = _promptLabel.preferredWidth;
                _prompt.sizeDelta = new Vector2(key + w + 26f, key + 10f);
                ((RectTransform)_promptLabel.transform).offsetMin = new Vector2(key + 14f, 0f);
                ((RectTransform)_promptLabel.transform).offsetMax = new Vector2(-10f, 0f);
            }
            _promptBack.color = L.PromptBack; _keyBack.color = L.PromptKeyBack;
            _keyText.color = L.PromptKeyText; _promptLabel.color = L.PromptText;

            bool show = inReach && !menu && _promptTarget != null && !string.IsNullOrEmpty(label) && !BubbleUp(_promptTarget.transform);
            Vector3 sp = new Vector3(-1000f, -1000f, -1f);
            if (_promptTarget != null && cam != null) sp = cam.WorldToScreenPoint(_promptTarget.transform.position + Vector3.up * (_promptHead + L.PromptGap));
            if (sp.z <= 0.1f) show = false;
            float k = 1f - Mathf.Exp(-dt * Mathf.Max(0.1f, L.PromptFade));
            _promptGroup.alpha = Mathf.Lerp(_promptGroup.alpha, show ? 1f : 0f, k);
            if (show) _promptT += dt;
            float pop = Mathf.Lerp(Mathf.Clamp(L.PromptPop, 0.3f, 1f), 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(_promptT / 0.16f), 3f));
            // a hint of overshoot at the end of the pop
            pop += 0.06f * Mathf.Sin(Mathf.Clamp01((_promptT - 0.12f) / 0.18f) * Mathf.PI);
            _prompt.localScale = new Vector3(pop, pop, 1f);
            if (sp.z > 0.1f) _prompt.anchoredPosition = new Vector2(sp.x, sp.y) / CanvasScale;
            return _promptTarget is QuestGiver ? (_prompt.sizeDelta.y + 6f) * _promptGroup.alpha : 0f;
        }

        void UpdateMarkers(LookProfile L, UnityEngine.Camera cam, float dt, bool menu, float promptLift)
        {
            _rescan -= dt;
            if (_rescan <= 0f)
            {
                _rescan = 1f;
                foreach (var g in FindObjectsByType<QuestGiver>(FindObjectsSortMode.None))
                {
                    bool known = false;
                    foreach (var m in _markers) if (m.Giver == g) { known = true; break; }
                    if (!known) _markers.Add(BuildMarker(g));
                }
            }
            float scale = CanvasScale;
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                var m = _markers[i];
                if (m.Giver == null) { if (m.Root != null) Destroy(m.Root.gameObject); _markers.RemoveAt(i); continue; }
                string glyph = L.QuestMarkerEnabled ? GlyphFor(m.Giver) : "";
                if (glyph != m.Shown)
                {
                    m.Shown = glyph;
                    if (glyph.Length > 0) { m.Glyph.text = glyph; m.Pop = 0.4f; m.PopVel = 0f; }
                }
                Vector3 at = m.Giver.transform.position + Vector3.up * (m.Head + L.MarkerGap);
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(at) : new Vector3(0f, 0f, -1f);
                float dist = cam != null ? Vector3.Distance(cam.transform.position, at) : 999f;
                bool show = glyph.Length > 0 && !menu && sp.z > 0.1f && dist < L.MarkerHideDistance && !BubbleUp(m.Giver.transform);
                float k = 1f - Mathf.Exp(-dt * 10f);
                m.Group.alpha = Mathf.Lerp(m.Group.alpha, show ? 1f : 0f, k);
                if (m.Group.alpha < 0.01f && !show) continue;

                // spring pop when the glyph changes, a squash-bounce every few seconds, a gentle bob
                m.PopVel += (-240f * (m.Pop - 1f) - 14f * m.PopVel) * dt;
                m.Pop += m.PopVel * dt;
                m.Phase += dt;
                float every = Mathf.Max(0.5f, L.MarkerBounceEvery);
                float bt = m.Phase % every;
                float bounce = bt < 0.35f ? Mathf.Sin(bt / 0.35f * Mathf.PI) : 0f;
                float far = Mathf.InverseLerp(6f, L.MarkerHideDistance, dist);
                float size = L.MarkerSize * Mathf.Lerp(1f, Mathf.Clamp(L.MarkerMinScale, 0.2f, 1f), far);
                m.Root.sizeDelta = new Vector2(size, size);
                m.Glyph.fontSize = Mathf.RoundToInt(size * 0.66f);
                m.Root.localScale = new Vector3(m.Pop * (1f + 0.12f * bounce), m.Pop * (1f - 0.08f * bounce), 1f);
                float bob = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * L.MarkerBobHz + i) * L.MarkerBob + bounce * L.MarkerBob * 1.6f;
                float lift = _promptTarget == m.Giver ? promptLift : 0f;
                m.Root.anchoredPosition = new Vector2(sp.x, sp.y) / scale + new Vector2(0f, bob + lift);
                m.Badge.color = glyph == "?" ? L.MarkerReady : L.MarkerNew;
                m.Glyph.color = L.MarkerGlyph;
            }
        }

        Marker BuildMarker(QuestGiver g)
        {
            var L = Look;
            var m = new Marker { Giver = g, Head = Head(g.transform), Phase = Random.value * 2f };
            var go = new GameObject("QuestMarker", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            m.Root = (RectTransform)go.transform;
            m.Root.anchorMin = m.Root.anchorMax = Vector2.zero;
            m.Root.pivot = new Vector2(0.5f, 0f);
            m.Root.sizeDelta = new Vector2(L.MarkerSize, L.MarkerSize);
            m.Group = go.GetComponent<CanvasGroup>(); m.Group.alpha = 0f;
            m.Group.blocksRaycasts = false; m.Group.interactable = false;

            // rim disc behind, badge disc in front, glyph on top
            var rim = new GameObject("Rim", typeof(RectTransform), typeof(Image));
            rim.transform.SetParent(go.transform, false);
            var rimImg = rim.GetComponent<Image>(); rimImg.raycastTarget = false;
            rimImg.sprite = UiSkin.Rounded(48f, 0f, true, 0f); rimImg.type = Image.Type.Simple; rimImg.color = L.MarkerRim;
            Stretch(rimImg, new Vector2(-3f, -3f), new Vector2(3f, 3f));
            var badge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(go.transform, false);
            m.Badge = badge.GetComponent<Image>(); m.Badge.raycastTarget = false;
            m.Badge.sprite = UiSkin.Rounded(48f, 0f, true, 0.18f); m.Badge.type = Image.Type.Simple;
            Stretch(m.Badge, Vector2.zero, Vector2.zero);
            m.Glyph = MakeText(go.transform, "Glyph", UiFont(), Mathf.RoundToInt(L.MarkerSize * 0.66f), TextAnchor.MiddleCenter);
            m.Glyph.fontStyle = FontStyle.Bold;
            Stretch(m.Glyph, new Vector2(0f, 2f), Vector2.zero);
            return m;
        }

        // Self-test: what the marker over this villager shows and how visible it is.
        public bool TryGetMarker(QuestGiver g, out string glyph, out float alpha)
        {
            foreach (var m in _markers)
                if (m.Giver == g) { glyph = m.Shown; alpha = m.Group.alpha; return true; }
            glyph = ""; alpha = 0f; return false;
        }

        public void RescanNow() { _rescan = 0f; }
    }
}
