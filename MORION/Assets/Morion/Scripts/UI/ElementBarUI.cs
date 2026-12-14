using UnityEngine;
using UnityEngine.UI;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // R1 JungleSilicon-inspired 3-element circular medallion strip (Fire / Ice / Lightning, Q key or click)
    // plus compact Crystal & Key badge tucked under the top-left status card.
    public class ElementBarUI : MonoBehaviour
    {
        public static ElementBarUI Instance { get; private set; }

        public ActiveElement DisplayedElement { get; private set; } = ActiveElement.Fire;
        public string ResourceBadgeText => _resText != null ? _resText.text : "";

        static readonly (ActiveElement el, string tag, Color fill, Color core)[] Elements =
        {
            (ActiveElement.Fire, "화염", new Color(0.86f, 0.28f, 0.08f, 1f), new Color(1.00f, 0.78f, 0.30f, 1f)),
            (ActiveElement.Ice, "빙결", new Color(0.14f, 0.56f, 0.86f, 1f), new Color(0.72f, 0.96f, 1.00f, 1f)),
            (ActiveElement.Lightning, "번개", new Color(0.46f, 0.20f, 0.78f, 1f), new Color(0.88f, 0.74f, 1.00f, 1f)),
        };

        const float MedallionSize = 48f;
        const float MedallionGap = 12f;

        readonly Image[] _rings = new Image[3];
        readonly RectTransform[] _slots = new RectTransform[3];
        Text _resText;
        Text _abilityHint;
        PlayerController _player;
        int _lastCrystals = -1, _lastKeys = -1, _lastAbilities = -1;

        static readonly Color ColRingIdle = new Color(0.32f, 0.36f, 0.42f, 0.90f);
        static readonly Color ColRingActive = new Color(0.96f, 0.82f, 0.46f, 1f);

        public static ElementBarUI Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ElementBarUI");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go.AddComponent<ElementBarUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            var st = _player != null ? _player.State : null;
            if (st == null) return;

            if (!MenuState.AnyOpen && Input.GetKeyDown(KeyCode.Q))
            {
                st.CycleElement();
                Sfx.PlayQuestTick(0.5f + 0.2f * (int)st.Element);
            }

            if (st.Element != DisplayedElement)
            {
                DisplayedElement = st.Element;
                RefreshSelection();
            }

            int abCount = st.UnlockedAbilities.Count;
            if (st.Crystals != _lastCrystals || st.Keys != _lastKeys || abCount != _lastAbilities)
            {
                _lastCrystals = st.Crystals;
                _lastKeys = st.Keys;
                _lastAbilities = abCount;
                RefreshResourceBadge(st);
            }
        }

        public void SelectElement(ActiveElement el)
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player?.State == null) return;
            _player.State.SetElement(el);
            DisplayedElement = el;
            RefreshSelection();
        }

        void RefreshSelection()
        {
            for (int i = 0; i < Elements.Length; i++)
            {
                bool active = Elements[i].el == DisplayedElement;
                if (_rings[i] != null) _rings[i].color = active ? ColRingActive : ColRingIdle;
                if (_slots[i] != null) _slots[i].localScale = active ? new Vector3(1.14f, 1.14f, 1f) : Vector3.one;
            }
        }

        void RefreshResourceBadge(GameState st)
        {
            if (_resText != null)
                _resText.text = $"<color=#5CE6FF>◆</color> {st.Crystals}   <color=#F4C95D>열쇠</color> {st.Keys}   <color=#A9D8C8>★</color> {st.UnlockedAbilities.Count}/3 (B)";
            if (_abilityHint != null)
            {
                string tag = Elements[(int)st.Element].tag;
                _abilityHint.text = $"원소: {tag} (Q)";
            }
        }

        void Build()
        {
            Font font = ResolveFont();
            BuildMedallionStrip(font);
            BuildResourceBadge(font);
            RefreshSelection();
        }

        void BuildMedallionStrip(Font font)
        {
            var strip = new GameObject("ElementStrip", typeof(RectTransform));
            strip.transform.SetParent(transform, false);
            var srt = (RectTransform)strip.transform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(-560f, 26f); // left of the skill hotbar, clear of the log line
            srt.sizeDelta = new Vector2(MedallionSize * 3f + MedallionGap * 2f + 16f, MedallionSize + 24f);

            for (int i = 0; i < Elements.Length; i++)
            {
                var info = Elements[i];
                float x = (i - 1) * (MedallionSize + MedallionGap);
                var go = new GameObject($"Elem_{info.el}", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(srt, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(x, 4f);
                rt.sizeDelta = new Vector2(MedallionSize, MedallionSize);
                var ring = go.GetComponent<Image>();
                ring.sprite = UiSkin.Rounded(MedallionSize * 0.5f, 0f, true, 0f);
                ring.type = Image.Type.Simple;
                ring.color = ColRingIdle;
                _rings[i] = ring;
                _slots[i] = rt;

                var captured = info.el;
                go.GetComponent<Button>().onClick.AddListener(() => SelectElement(captured));

                var orb = new GameObject("Orb", typeof(RectTransform), typeof(RawImage));
                orb.transform.SetParent(rt, false);
                var ort = (RectTransform)orb.transform;
                ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
                ort.offsetMin = new Vector2(4f, 4f); ort.offsetMax = new Vector2(-4f, -4f);
                var raw = orb.GetComponent<RawImage>();
                raw.texture = BuildMedallionTexture(info.el, info.fill, info.core);
                raw.raycastTarget = false;
            }

            var lblGo = new GameObject("ElemHint", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(srt, false);
            var lrt = (RectTransform)lblGo.transform;
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, -6f);
            lrt.sizeDelta = new Vector2(180f, 20f);
            _abilityHint = lblGo.GetComponent<Text>();
            _abilityHint.font = font; _abilityHint.fontSize = 12; _abilityHint.alignment = TextAnchor.MiddleCenter;
            _abilityHint.color = new Color(0.92f, 0.88f, 0.78f, 0.9f); _abilityHint.raycastTarget = false;
            lblGo.AddComponent<Outline>().effectDistance = new Vector2(1f, -1f);
        }

        void BuildResourceBadge(Font font)
        {
            var pill = new GameObject("ResourceBadge", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(transform, false);
            var rt = (RectTransform)pill.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(18f, -148f);
            rt.sizeDelta = new Vector2(236f, 28f);
            var bg = pill.GetComponent<Image>();
            bg.sprite = UiSkin.Rounded(8f, 0f, true, 0f);
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.08f, 0.11f, 0.16f, 0.78f);
            bg.raycastTarget = false;

            var tgo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tgo.transform.SetParent(rt, false);
            var trt = (RectTransform)tgo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 0f); trt.offsetMax = new Vector2(-8f, 0f);
            _resText = tgo.GetComponent<Text>();
            _resText.font = font; _resText.fontSize = 14; _resText.alignment = TextAnchor.MiddleLeft;
            _resText.color = new Color(0.95f, 0.93f, 0.88f, 1f); _resText.supportRichText = true;
            _resText.raycastTarget = false;
            tgo.AddComponent<Outline>().effectDistance = new Vector2(1f, -1f);
            _resText.text = "<color=#5CE6FF>◆</color> 0   <color=#F4C95D>열쇠</color> 0   <color=#A9D8C8>★</color> 0/3 (B)";
        }

        static Font ResolveFont()
        {
            var hud = FindAnyObjectByType<HudController>();
            if (hud != null && hud.LogText != null && hud.LogText.font != null) return hud.LogText.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Texture2D BuildMedallionTexture(ActiveElement el, Color fill, Color core)
        {
            const int S = 48;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                float ny = (y / (float)(S - 1)) * 2f - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = (x / (float)(S - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f) { px[y * S + x] = Color.clear; continue; }
                    float edge = Mathf.Clamp01((1f - r) * 8f);
                    Color baseCol = Color.Lerp(fill * 0.35f, fill, Mathf.Clamp01(1f - r * 0.7f));
                    float emblem = el switch
                    {
                        ActiveElement.Fire => Mathf.Exp(-Mathf.Pow((nx * 1.6f), 2f) - Mathf.Pow((ny + 0.15f) * 1.4f, 2f)),
                        ActiveElement.Ice => Mathf.Max(
                            Mathf.Exp(-Mathf.Pow(nx * 6f, 2f)) * Mathf.Clamp01(1f - Mathf.Abs(ny) * 1.3f),
                            Mathf.Exp(-Mathf.Pow(ny * 6f, 2f)) * Mathf.Clamp01(1f - Mathf.Abs(nx) * 1.3f)),
                        _ => Mathf.Exp(-Mathf.Pow((nx - ny * 0.45f) * 6.5f, 2f)) * Mathf.Clamp01(1f - r * 0.9f)
                    };
                    Color c = Color.Lerp(baseCol, core, Mathf.Clamp01(emblem * 0.95f));
                    c.a = edge;
                    px[y * S + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
