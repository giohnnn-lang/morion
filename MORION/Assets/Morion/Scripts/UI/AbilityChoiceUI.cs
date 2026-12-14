using System;
using UnityEngine;
using UnityEngine.UI;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // R1 JungleSilicon-style "CHOOSE AN ABILITY" 3-card dark-navy & gold modal.
    // Opens via B key or when opening a treasure chest (if unlearned abilities remain).
    public class AbilityChoiceUI : MonoBehaviour
    {
        public static AbilityChoiceUI Instance { get; private set; }
        public static bool IsOpen { get; private set; }
        public static int LastCloseFrame = -1;

        public int SelectedIndex { get; private set; }
        public bool PanelActive => _overlay != null && _overlay.activeSelf;

        static readonly (MovementAbility id, string title, string desc, Color accent)[] Cards =
        {
            (MovementAbility.WallRun, "WALL RUN", "Hold jump and move along a\nwall. Press jump again to kick off.", new Color(0.95f, 0.72f, 0.32f)),
            (MovementAbility.DoubleJump, "DOUBLE JUMP", "Jump again in midair,\neven on the goat.", new Color(0.36f, 0.90f, 0.96f)),
            (MovementAbility.Dash, "DASH", "Surge forward on foot,\nin midair or on the goat.", new Color(0.42f, 0.92f, 0.72f)),
        };

        const float ScaleInSeconds = 0.12f;
        const float CardWidth = 310f;
        const float CardHeight = 450f;
        const float CardGap = 28f;

        GameObject _overlay;
        RectTransform _tray;
        readonly Image[] _cardBorders = new Image[3];
        readonly Text[] _learnLabels = new Text[3];
        readonly RectTransform[] _cardRects = new RectTransform[3];
        PlayerController _player;
        float _animT = 1f;
        int _openedFrame = -1;

        static readonly Color ColBackdrop = new Color(0.03f, 0.05f, 0.09f, 0.80f);
        static readonly Color ColCardBg = new Color(0.06f, 0.09f, 0.14f, 0.97f);
        static readonly Color ColBorderIdle = new Color(0.30f, 0.34f, 0.40f, 0.85f);
        static readonly Color ColBorderSel = new Color(0.94f, 0.82f, 0.52f, 1f);
        static readonly Color ColTitle = new Color(0.96f, 0.93f, 0.86f, 1f);
        static readonly Color ColDesc = new Color(0.76f, 0.80f, 0.84f, 0.95f);
        static readonly Color ColGold = new Color(0.94f, 0.82f, 0.54f, 1f);
        static readonly Color ColLearned = new Color(0.45f, 0.78f, 0.62f, 1f);

        public static AbilityChoiceUI Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AbilityChoiceUI");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go.AddComponent<AbilityChoiceUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; IsOpen = false; }
        }

        public void Open(PlayerController player = null)
        {
            _player = player != null ? player : FindFirstObjectByType<PlayerController>();
            Build();
            _overlay.SetActive(true);
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _animT = 0f;
            SelectedIndex = PickFirstUnlearned();
            RefreshCards();
        }

        public void Close()
        {
            IsOpen = false;
            LastCloseFrame = Time.frameCount;
            if (_overlay != null) _overlay.SetActive(false);
        }

        public bool SelectAndLearn(int index)
        {
            if (index < 0 || index >= Cards.Length) return false;
            SelectedIndex = index;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            var st = _player != null ? _player.State : null;
            if (st == null) { Close(); return false; }
            var c = Cards[index];
            bool learned = st.LearnAbility(c.id);
            if (learned)
            {
                Sfx.PlayLevelUp();
                _player.GetComponent<GameLoop>()?.Log($"어빌리티 습득: {c.title}");
            }
            Close();
            return learned;
        }

        int PickFirstUnlearned()
        {
            var st = _player != null ? _player.State : null;
            if (st == null) return 0;
            for (int i = 0; i < Cards.Length; i++)
                if (!st.HasAbility(Cards[i].id)) return i;
            return 0;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                if (IsOpen) Close();
                else if (!MenuState.AnyOpen) Open();
                return;
            }
            if (!IsOpen) return;
            StepScaleIn();
            if (Time.frameCount == _openedFrame) return;
            HandleInput();
        }

        void StepScaleIn()
        {
            if (_tray == null || _animT >= 1f) return;
            _animT = Mathf.Min(1f, _animT + Time.unscaledDeltaTime / ScaleInSeconds);
            float u = 1f - (1f - _animT) * (1f - _animT) * (1f - _animT);
            float s = Mathf.Lerp(0.88f, 1f, u);
            _tray.localScale = new Vector3(s, s, 1f);
        }

        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) { SelectedIndex = (SelectedIndex + 2) % 3; RefreshCards(); }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) { SelectedIndex = (SelectedIndex + 1) % 3; RefreshCards(); }
            if (Input.GetKeyDown(KeyCode.Alpha1)) { SelectedIndex = 0; RefreshCards(); }
            if (Input.GetKeyDown(KeyCode.Alpha2)) { SelectedIndex = 1; RefreshCards(); }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { SelectedIndex = 2; RefreshCards(); }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) SelectAndLearn(SelectedIndex);
        }

        void RefreshCards()
        {
            var st = _player != null ? _player.State : null;
            for (int i = 0; i < Cards.Length; i++)
            {
                bool sel = i == SelectedIndex;
                bool learned = st != null && st.HasAbility(Cards[i].id);
                if (_cardBorders[i] != null) _cardBorders[i].color = sel ? ColBorderSel : ColBorderIdle;
                if (_cardRects[i] != null) _cardRects[i].localScale = sel ? new Vector3(1.035f, 1.035f, 1f) : Vector3.one;
                if (_learnLabels[i] != null)
                {
                    _learnLabels[i].text = learned ? "·  LEARNED  ·" : "·  LEARN  ·";
                    _learnLabels[i].color = learned ? ColLearned : (sel ? ColGold : ColDesc);
                }
            }
        }

        void Build()
        {
            if (_overlay != null) return;
            Font font = ResolveFont();
            _overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            _overlay.transform.SetParent(transform, false);
            var ort = (RectTransform)_overlay.transform;
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            _overlay.GetComponent<Image>().color = ColBackdrop;

            var trayGo = new GameObject("Tray", typeof(RectTransform));
            trayGo.transform.SetParent(_overlay.transform, false);
            _tray = (RectTransform)trayGo.transform;
            _tray.anchorMin = _tray.anchorMax = _tray.pivot = new Vector2(0.5f, 0.5f);
            _tray.sizeDelta = new Vector2(CardWidth * 3f + CardGap * 2f + 40f, CardHeight + 130f);

            var header = MakeText(_tray, "Header", font, 28, new Vector2(0f, CardHeight * 0.5f + 40f), new Vector2(720f, 44f), ColTitle);
            header.text = "◆   CHOOSE AN ABILITY   ◆";
            header.fontStyle = FontStyle.Bold;

            for (int i = 0; i < Cards.Length; i++)
                BuildCard(i, font);

            var hint = MakeText(_tray, "Hint", font, 14, new Vector2(0f, -CardHeight * 0.5f - 34f), new Vector2(680f, 28f), new Color(0.70f, 0.74f, 0.80f, 0.85f));
            hint.text = "← / → 선택  ·  Enter / 클릭 습득  ·  Esc / B 닫기";
        }

        void BuildCard(int index, Font font)
        {
            var data = Cards[index];
            float x = (index - 1) * (CardWidth + CardGap);
            var borderGo = new GameObject($"Card_{data.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            borderGo.transform.SetParent(_tray, false);
            var brt = (RectTransform)borderGo.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = new Vector2(x, 0f);
            brt.sizeDelta = new Vector2(CardWidth, CardHeight);
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiSkin.Rounded(14f, 0f, true, 0f);
            borderImg.type = Image.Type.Sliced;
            borderImg.color = ColBorderIdle;
            _cardBorders[index] = borderImg;
            _cardRects[index] = brt;

            int captured = index;
            borderGo.GetComponent<Button>().onClick.AddListener(() => SelectAndLearn(captured));

            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(brt, false);
            var irt = (RectTransform)inner.transform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3f, 3f); irt.offsetMax = new Vector2(-3f, -3f);
            var innerImg = inner.GetComponent<Image>();
            innerImg.sprite = UiSkin.Rounded(12f, 0f, true, 0.18f);
            innerImg.type = Image.Type.Sliced;
            innerImg.color = ColCardBg;

            var artGo = new GameObject("Art", typeof(RectTransform), typeof(RawImage));
            artGo.transform.SetParent(irt, false);
            var artRt = (RectTransform)artGo.transform;
            artRt.anchorMin = artRt.anchorMax = artRt.pivot = new Vector2(0.5f, 1f);
            artRt.anchoredPosition = new Vector2(0f, -14f);
            artRt.sizeDelta = new Vector2(CardWidth - 32f, 210f);
            var raw = artGo.GetComponent<RawImage>();
            raw.texture = BuildCardArtwork(data.id, data.accent);
            raw.raycastTarget = false;

            var title = MakeText(irt, "Title", font, 24, new Vector2(0f, -34f), new Vector2(CardWidth - 36f, 36f), ColTitle);
            title.text = data.title;
            title.fontStyle = FontStyle.Bold;

            var desc = MakeText(irt, "Desc", font, 17, new Vector2(0f, -92f), new Vector2(CardWidth - 40f, 64f), ColDesc);
            desc.text = data.desc;

            var learn = MakeText(irt, "Learn", font, 18, new Vector2(0f, -172f), new Vector2(200f, 32f), ColGold);
            learn.text = "·  LEARN  ·";
            learn.fontStyle = FontStyle.Bold;
            _learnLabels[index] = learn;
        }

        static Text MakeText(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 box, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.7f);
            ol.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        static Font ResolveFont()
        {
            var hud = FindAnyObjectByType<HudController>();
            if (hud != null && hud.LogText != null && hud.LogText.font != null) return hud.LogText.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Texture2D BuildCardArtwork(MovementAbility ability, Color accent)
        {
            const int W = 128, H = 96;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            Color top = new Color(0.08f, 0.13f, 0.18f, 1f);
            Color bot = new Color(0.05f, 0.08f, 0.12f, 1f);
            for (int y = 0; y < H; y++)
            {
                float ny = y / (float)(H - 1);
                for (int x = 0; x < W; x++)
                {
                    float nx = (x / (float)(W - 1)) * 2f - 1f;
                    float cy = ny * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + cy * cy);
                    Color c = Color.Lerp(bot, top, ny);
                    float glow = Mathf.Exp(-r * r * 2.8f) * 0.42f;
                    float pattern = ability switch
                    {
                        MovementAbility.WallRun => Mathf.Exp(-Mathf.Pow((nx * 0.8f - cy * 0.5f) * 4.5f, 2f)) * 0.65f,
                        MovementAbility.DoubleJump => Mathf.Exp(-Mathf.Pow((r - 0.52f) * 9f, 2f)) * 0.85f
                                                    + Mathf.Exp(-Mathf.Pow((r - 0.28f) * 11f, 2f)) * 0.55f,
                        _ => Mathf.Exp(-Mathf.Pow((cy + Mathf.Sin(nx * 3.1f) * 0.18f) * 5.5f, 2f)) * (0.4f + 0.5f * Mathf.Clamp01(nx + 0.5f))
                    };
                    c += accent * (glow + pattern * 0.72f);
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
