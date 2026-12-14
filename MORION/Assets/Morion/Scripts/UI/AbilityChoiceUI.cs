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

        static readonly (MovementAbility id, string title, string sub, string desc, string keys, Color accent)[] Cards =
        {
            (MovementAbility.WallRun, "벽 달리기", "WALL RUN", "공중에서 벽을 따라 달립니다.\n다시 점프하면 벽을 차고 날아오릅니다.", "점프 유지 + 이동", new Color(0.95f, 0.72f, 0.32f)),
            (MovementAbility.DoubleJump, "2단 점프", "DOUBLE JUMP", "공중에서 한 번 더 뛰어오릅니다.\n발밑에 바람 고리가 퍼집니다.", "공중에서 Alt", new Color(0.36f, 0.90f, 0.96f)),
            (MovementAbility.Dash, "대시", "DASH", "공중에서 바라보는 쪽으로\n순식간에 돌진합니다. 짧은 무적.", "공중에서 Space", new Color(0.42f, 0.92f, 0.72f)),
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
        readonly Image[] _glows = new Image[3];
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
            PulseGlow();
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

        // Soft gold halo behind the selected card breathes so the choice reads at a glance.
        void PulseGlow()
        {
            float a = 0.30f + 0.14f * Mathf.Sin(Time.unscaledTime * 4.2f);
            for (int i = 0; i < _glows.Length; i++)
                if (_glows[i] != null) _glows[i].color = new Color(ColGold.r, ColGold.g, ColGold.b, i == SelectedIndex ? a : 0f);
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
                    _learnLabels[i].text = learned ? "·  습득 완료  ·" : (sel ? "◆  습득  ◆" : "·  습득  ·");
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
            header.text = "◆   어빌리티 선택   ◆";
            header.fontStyle = FontStyle.Bold;
            var headerSub = MakeText(_tray, "HeaderSub", font, 14, new Vector2(0f, CardHeight * 0.5f + 12f), new Vector2(720f, 22f), new Color(ColGold.r, ColGold.g, ColGold.b, 0.75f));
            headerSub.text = "CHOOSE AN ABILITY";

            for (int i = 0; i < Cards.Length; i++)
                BuildCard(i, font);

            var hint = MakeText(_tray, "Hint", font, 14, new Vector2(0f, -CardHeight * 0.5f - 34f), new Vector2(680f, 28f), new Color(0.70f, 0.74f, 0.80f, 0.85f));
            hint.text = "← / → 선택  ·  Enter / 클릭 습득  ·  Esc / B 닫기";
        }

        void BuildCard(int index, Font font)
        {
            var data = Cards[index];
            float x = (index - 1) * (CardWidth + CardGap);
            var glowGo = new GameObject($"Glow_{data.id}", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(_tray, false);
            var grt = (RectTransform)glowGo.transform;
            grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(x, 0f);
            grt.sizeDelta = new Vector2(CardWidth + 34f, CardHeight + 34f);
            var glowImg = glowGo.GetComponent<Image>();
            glowImg.sprite = UiSkin.Rounded(30f, 0f, true, 0f);
            glowImg.type = Image.Type.Sliced;
            glowImg.color = new Color(ColGold.r, ColGold.g, ColGold.b, 0f);
            glowImg.raycastTarget = false;
            _glows[index] = glowImg;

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
            artRt.sizeDelta = new Vector2(CardWidth - 28f, 192f);
            var raw = artGo.GetComponent<RawImage>();
            raw.texture = BuildCardArtwork(data.id, data.accent);
            raw.raycastTarget = false;

            var title = MakeText(irt, "Title", font, 28, new Vector2(0f, -26f), new Vector2(CardWidth - 36f, 38f), ColTitle);
            title.text = data.title;
            title.fontStyle = FontStyle.Bold;

            var sub = MakeText(irt, "Sub", font, 13, new Vector2(0f, -54f), new Vector2(CardWidth - 36f, 20f), new Color(data.accent.r, data.accent.g, data.accent.b, 0.9f));
            sub.text = data.sub;

            var desc = MakeText(irt, "Desc", font, 16, new Vector2(0f, -98f), new Vector2(CardWidth - 32f, 56f), ColDesc);
            desc.text = data.desc;

            var keys = MakeText(irt, "Keys", font, 14, new Vector2(0f, -140f), new Vector2(CardWidth - 60f, 24f), new Color(0.86f, 0.88f, 0.92f, 0.9f));
            keys.text = $"[ {data.keys} ]";

            var learn = MakeText(irt, "Learn", font, 18, new Vector2(0f, -182f), new Vector2(200f, 32f), ColGold);
            learn.text = "·  습득  ·";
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

        // Card illustrations drawn with signed distances (crisp anti-aliased strokes + soft glow), one motif per
        // ability: a stone wall with footprints and a kick-off arc / two stacked wind rings with rising chevrons /
        // speed streaks with a double arrowhead. Original artwork, generated once per card.
        const int ArtW = 288, ArtH = 196;

        static float Cover(float d, float halfWidth) => Mathf.Clamp01(halfWidth - d + 0.5f);
        static float Glow(float d, float width) { float k = d / Mathf.Max(0.5f, width); return Mathf.Exp(-k * k); }
        static float SdSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-4f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }
        static float SdEllipseRing(Vector2 p, Vector2 c, float rx, float ry)
        {
            Vector2 q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return Mathf.Abs(q.magnitude - 1f) * Mathf.Min(rx, ry);
        }
        static float SdChevron(Vector2 p, Vector2 tip, Vector2 dir, float arm, float spread)
        {
            dir.Normalize();
            Vector2 n = new Vector2(-dir.y, dir.x);
            Vector2 back = tip - dir * arm;
            return Mathf.Min(SdSeg(p, tip, back + n * spread), SdSeg(p, tip, back - n * spread));
        }
        static float Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h & 0xFFFF) / 65535f; } }

        static Texture2D BuildCardArtwork(MovementAbility ability, Color accent)
        {
            int W = ArtW, H = ArtH;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[W * H];
            Color top = new Color(0.09f, 0.14f, 0.21f), bot = new Color(0.035f, 0.055f, 0.09f);
            Color light = Color.Lerp(accent, Color.white, 0.55f);
            Color stone = new Color(0.20f, 0.25f, 0.31f), stoneDark = new Color(0.12f, 0.15f, 0.20f);

            // kick-off path for Wall Run (quadratic bezier sampled into a polyline)
            const int PathN = 24;
            var path = new Vector2[PathN + 1];
            Vector2 b0 = new Vector2(W * 0.30f, H * 0.12f), b1 = new Vector2(W * 0.33f, H * 0.95f), b2 = new Vector2(W * 0.86f, H * 0.62f);
            for (int i = 0; i <= PathN; i++)
            {
                float t = i / (float)PathN;
                path[i] = (1 - t) * (1 - t) * b0 + 2 * (1 - t) * t * b1 + t * t * b2;
            }

            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float ny = y / (float)(H - 1);
                Color c = Color.Lerp(bot, top, ny);
                // accent bloom behind the motif + faint stars
                float cx = (x / (float)W - 0.55f) * 1.6f, cy = (ny - 0.55f) * 1.4f;
                c += accent * (Mathf.Exp(-(cx * cx + cy * cy) * 2.2f) * 0.22f);
                float star = Hash(x, y);
                if (star > 0.9965f) c += light * (0.35f + 0.5f * Hash(y, x));

                switch (ability)
                {
                    case MovementAbility.WallRun:
                    {
                        // stone wall on the left, staggered blocks with mortar
                        float wallR = W * 0.27f;
                        float edge = Cover(p.x - wallR, 0f);
                        if (p.x < wallR + 1f)
                        {
                            float rowH = H / 6f;
                            int row = Mathf.FloorToInt(p.y / rowH);
                            float off = (row & 1) == 0 ? 0f : W * 0.07f;
                            float bw = W * 0.14f;
                            float lx = Mathf.Repeat(p.x + off, bw), ly = Mathf.Repeat(p.y, rowH);
                            float mortar = Mathf.Min(Mathf.Min(lx, bw - lx), Mathf.Min(ly, rowH - ly));
                            float shade = 0.75f + 0.35f * Hash(row, Mathf.FloorToInt((p.x + off) / bw));
                            Color blk = Color.Lerp(stoneDark, stone * shade, Mathf.Clamp01(mortar / 2.2f));
                            c = Color.Lerp(c, blk, edge);
                        }
                        // lit wall edge
                        c += accent * Glow(Mathf.Abs(p.x - wallR), 3f) * 0.55f;
                        // kick-off trail
                        float dp = 1e9f, along = 0f;
                        for (int i = 0; i < PathN; i++)
                        {
                            float d = SdSeg(p, path[i], path[i + 1]);
                            if (d < dp) { dp = d; along = i / (float)PathN; }
                        }
                        float dash = Mathf.Repeat(along * 14f, 1f) < 0.62f ? 1f : 0.15f;
                        c += accent * Glow(dp, 9f) * 0.45f;
                        c = Color.Lerp(c, light, Cover(dp, 2.4f) * dash * Mathf.Lerp(0.55f, 1f, along));
                        // footprints along the wall section
                        for (int f = 0; f < 3; f++)
                        {
                            Vector2 fc = path[3 + f * 4] + new Vector2(-6f, 0f);
                            Vector2 q = new Vector2((p.x - fc.x) / 5f, (p.y - fc.y) / 9f);
                            float fd = (q.magnitude - 1f) * 5f;
                            c = Color.Lerp(c, accent, Cover(fd, 0.6f) * 0.95f);
                            c += accent * Glow(Mathf.Max(0f, fd), 6f) * 0.25f;
                        }
                        // arrowhead at the end of the arc
                        Vector2 tip = path[PathN], tdir = path[PathN] - path[PathN - 2];
                        float ad = SdChevron(p, tip + tdir.normalized * 4f, tdir, 16f, 11f);
                        c += accent * Glow(ad, 7f) * 0.5f;
                        c = Color.Lerp(c, light, Cover(ad, 2.6f));
                        break;
                    }
                    case MovementAbility.DoubleJump:
                    {
                        Vector2 lo = new Vector2(W * 0.5f, H * 0.24f), hi = new Vector2(W * 0.5f, H * 0.50f);
                        // soft ground shadow
                        Vector2 g = new Vector2((p.x - W * 0.5f) / (W * 0.30f), (p.y - H * 0.10f) / (H * 0.05f));
                        c = Color.Lerp(c, c * 0.55f, Mathf.Clamp01(1f - g.magnitude) * 0.8f);
                        // two perspective wind rings (lower dimmer, upper brighter)
                        float r1 = SdEllipseRing(p, lo, W * 0.30f, H * 0.085f);
                        float r2 = SdEllipseRing(p, hi, W * 0.22f, H * 0.065f);
                        c += accent * (Glow(r1, 8f) * 0.35f + Glow(r2, 9f) * 0.55f);
                        c = Color.Lerp(c, Color.Lerp(accent, light, 0.3f), Cover(r1, 2.2f) * 0.75f);
                        c = Color.Lerp(c, light, Cover(r2, 2.8f));
                        // rising wind streaks between the rings
                        for (int k = -2; k <= 2; k++)
                        {
                            float sx = W * 0.5f + k * W * 0.075f;
                            float len = H * (0.16f + 0.05f * (2 - Mathf.Abs(k)));
                            float sd = SdSeg(p, new Vector2(sx, hi.y + H * 0.06f), new Vector2(sx, hi.y + H * 0.06f + len));
                            float fade = Mathf.Clamp01((p.y - hi.y) / (H * 0.3f));
                            c += accent * Glow(sd, 3f) * 0.6f * (1f - fade * 0.6f);
                        }
                        // stacked up chevrons
                        for (int k = 0; k < 2; k++)
                        {
                            float cd = SdChevron(p, new Vector2(W * 0.5f, H * (0.86f + k * 0.08f)), Vector2.up, 14f, 20f);
                            c += accent * Glow(cd, 6f) * 0.45f;
                            c = Color.Lerp(c, light, Cover(cd, 2.4f) * (k == 0 ? 0.75f : 1f));
                        }
                        break;
                    }
                    default: // Dash
                    {
                        float cyLine = H * 0.52f;
                        // tapered speed streaks trailing to the left
                        for (int k = 0; k < 5; k++)
                        {
                            float sy = cyLine + (k - 2) * H * 0.11f;
                            float x1 = W * (0.62f - 0.05f * Mathf.Abs(k - 2));
                            float x0 = W * (0.10f + 0.07f * Hash(k, 7) + 0.06f * Mathf.Abs(k - 2));
                            float sd = SdSeg(p, new Vector2(x0, sy), new Vector2(x1, sy));
                            float tpos = Mathf.Clamp01((p.x - x0) / Mathf.Max(1f, x1 - x0));
                            float width = Mathf.Lerp(0.4f, k == 2 ? 3.4f : 2.2f, tpos);
                            c += accent * Glow(sd, 6f) * 0.3f * tpos;
                            c = Color.Lerp(c, Color.Lerp(accent, light, tpos), Cover(sd, width) * tpos);
                        }
                        // double arrowhead
                        for (int k = 0; k < 2; k++)
                        {
                            float cd = SdChevron(p, new Vector2(W * (0.78f + k * 0.10f), cyLine), Vector2.right, 26f, 30f);
                            c += accent * Glow(cd, 8f) * 0.5f;
                            c = Color.Lerp(c, light, Cover(cd, 3.6f) * (k == 0 ? 0.8f : 1f));
                        }
                        // burst sparkle at the tip
                        Vector2 bt = new Vector2(W * 0.93f, cyLine);
                        float bd = Mathf.Min(SdSeg(p, bt + new Vector2(-9, 0), bt + new Vector2(9, 0)), SdSeg(p, bt + new Vector2(0, -9), bt + new Vector2(0, 9)));
                        c += light * Glow(bd, 2.5f) * 0.9f;
                        break;
                    }
                }

                // vignette + thin accent frame
                float vx = x / (float)(W - 1) * 2f - 1f, vy = ny * 2f - 1f;
                c *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((vx * vx * 0.6f + vy * vy * 0.8f) - 0.25f));
                float fd2 = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                c = Color.Lerp(c, accent * 0.8f, Cover(Mathf.Abs(fd2 - 3f), 0.5f) * 0.55f);
                c.a = 1f;
                px[y * W + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
