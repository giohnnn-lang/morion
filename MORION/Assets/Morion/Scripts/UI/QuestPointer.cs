using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // Quest pointer: where to go next for the quest.
    //  - a quest to pick up, or a goal reached: the villager who gives it;
    //  - a hunt in progress: the nearest living monster of the hunted kind (within QuestPointerHuntRange).
    // Off-screen (or behind the camera) the goal gets a small arrow on the screen edge, pointing at it, with its
    // name and distance; on screen but further than QuestPointerNear, a small diamond floats over it; near and
    // on screen, nothing (the ! / ? badge and the monster itself say enough). Hidden while a menu is open or
    // she is down. Tunables: LookProfile.QuestPointer*.
    public class QuestPointer : MonoBehaviour
    {
        public static QuestPointer Instance { get; private set; }
        public enum Mode { None, Talk, Hunt }

        Canvas _canvas;
        RectTransform _root, _arrow, _diamond;
        CanvasGroup _group;
        Image _arrowImg, _diamondImg;
        Text _label;
        Font _font;
        PlayerController _player;
        float _scan;
        Vector2 _shown;
        bool _placed;
        float _goalScan, _head;
        Mode _mode;
        Transform _goal, _headOf;
        string _name = "";

        // read-outs for the self-test
        public Mode CurrentMode { get; private set; }
        public Transform Goal { get; private set; }
        public bool Visible => _group != null && _group.alpha > 0.5f;
        public bool OnEdge { get; private set; }
        public string LabelText => _label != null ? _label.text : "";
        public float Alpha => _group != null ? _group.alpha : 0f;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("QuestPointer").AddComponent<QuestPointer>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -2;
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

        // A soft chevron pointing up (+y), drawn once into a small texture.
        static Sprite _chevron, _gem;
        static Sprite Chevron()
        {
            if (_chevron != null) return _chevron;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    // two strokes meeting at the top: distance to the lines from (0,0.7) down to (+-0.75,-0.45)
                    float d = Mathf.Min(SegDist(u, v, 0f, 0.7f, -0.75f, -0.45f), SegDist(u, v, 0f, 0.7f, 0.75f, -0.45f));
                    float a = Mathf.Clamp01((0.2f - d) / 0.06f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            _chevron = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return _chevron;
        }

        static Sprite Gem()
        {
            if (_gem != null) return _gem;
            const int N = 32;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Abs(u) + Mathf.Abs(v);
                    float a = Mathf.Clamp01((0.92f - d) / 0.1f);
                    float shine = d < 0.55f ? 1f : 0.82f;
                    byte c = (byte)(255f * shine);
                    px[y * N + x] = new Color32(c, c, c, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            _gem = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return _gem;
        }

        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            var p = new Vector2(px, py); var a = new Vector2(ax, ay); var b = new Vector2(bx, by);
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        void Ensure()
        {
            if (_root != null) return;
            var L = Look;
            var go = new GameObject("Pointer", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = Vector2.zero; _root.pivot = new Vector2(0.5f, 0.5f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;

            var a = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            a.transform.SetParent(_root, false);
            _arrow = (RectTransform)a.transform;
            _arrowImg = a.GetComponent<Image>(); _arrowImg.sprite = Chevron(); _arrowImg.raycastTarget = false;
            _arrow.sizeDelta = Vector2.one * L.QuestPointerArrowSize;
            var sh = a.AddComponent<Shadow>(); sh.effectColor = new Color(0.25f, 0.15f, 0.08f, 0.55f); sh.effectDistance = new Vector2(1.5f, -1.5f);

            var d = new GameObject("Diamond", typeof(RectTransform), typeof(Image));
            d.transform.SetParent(_root, false);
            _diamond = (RectTransform)d.transform;
            _diamondImg = d.GetComponent<Image>(); _diamondImg.sprite = Gem(); _diamondImg.raycastTarget = false;
            _diamond.sizeDelta = Vector2.one * L.QuestPointerDiamondSize;

            var t = new GameObject("Label", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(_root, false);
            _label = t.GetComponent<Text>();
            _label.font = UiFont(); _label.fontSize = L.QuestPointerFontSize; _label.alignment = TextAnchor.MiddleCenter;
            _label.raycastTarget = false; _label.horizontalOverflow = HorizontalWrapMode.Overflow; _label.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.Text(_label);
            var o = t.AddComponent<Outline>(); o.effectColor = new Color(0.22f, 0.13f, 0.06f, 0.7f); o.effectDistance = new Vector2(1.2f, -1.2f);
        }

        // The quest's next goal right now.
        public static Mode FindGoal(Vector3 from, LookProfile L, out Transform goal, out string name)
        {
            goal = null; name = "";
            var giver = FindFirstObjectByType<QuestGiver>();
            if (giver == null || giver.Quest == null || !giver.isActiveAndEnabled) return Mode.None;
            string s = giver.QuestState;
            if (s == "NotAccepted" || s == "Ready") { goal = giver.transform; name = giver.NpcName; return Mode.Talk; }
            if (s != "Active") return Mode.None;
            string id = giver.Quest.TargetMonsterId;
            float best = L.QuestPointerHuntRange * L.QuestPointerHuntRange;
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (ai.Data == null || ai.Data.Id != id || !ai.isActiveAndEnabled) continue;
                var body = ai.GetComponent<Combatant>();
                if (body != null && body.IsDead) continue;
                float d = (ai.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; goal = ai.transform; }
            }
            if (goal == null) return Mode.None;
            name = !string.IsNullOrEmpty(giver.Quest.TargetName) ? giver.Quest.TargetName : goal.GetComponent<MonsterAI>().Data.DisplayName;
            return Mode.Hunt;
        }

        static bool IsDown(Transform t)
        {
            var c = t.GetComponent<Combatant>();
            return c != null && c.IsDead;
        }

        public void RescanForTest() { _goalScan = 0f; }

        // Where an off-screen point goes on the screen edge (inset by margin), and the arrow's angle (deg, 0 = up).
        // `sp` is the camera's screen point; behind the camera (z < 0) it is mirrored so the arrow still points the
        // way to turn.
        public static Vector2 EdgePoint(Vector3 sp, Vector2 screen, float margin, out float angle)
        {
            Vector2 c = screen * 0.5f;
            Vector2 d = new Vector2(sp.x, sp.y) - c;
            if (sp.z < 0f) d = -d;
            if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
            float hx = Mathf.Max(1f, c.x - margin), hy = Mathf.Max(1f, c.y - margin);
            float k = Mathf.Min(hx / Mathf.Max(1e-4f, Mathf.Abs(d.x)), hy / Mathf.Max(1e-4f, Mathf.Abs(d.y)));
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
            return c + d * k;
        }

        void LateUpdate()
        {
            var L = Look;
            float dt = Time.unscaledDeltaTime;
            if (_player == null)
            {
                _scan -= dt;
                if (_scan <= 0f) { _scan = 1f; _player = FindAnyObjectByType<PlayerController>(); }
            }
            var cam = UnityEngine.Camera.main;
            bool show = false;
            CurrentMode = Mode.None; Goal = null; OnEdge = false;
            if (L.QuestPointerEnabled && _player != null && cam != null && !MenuState.AnyOpen)
            {
                var body = _player.GetComponent<Combatant>();
                if (body == null || !body.IsDead)
                {
                    // the goal is looked up a few times a second; a goal that died or went away is dropped at once
                    _goalScan -= dt;
                    bool lost = _goal == null || !_goal.gameObject.activeInHierarchy || (_mode == Mode.Hunt && IsDown(_goal));
                    if (_goalScan <= 0f || lost)
                    {
                        _goalScan = 0.25f;
                        _mode = FindGoal(_player.transform.position, L, out _goal, out _name);
                    }
                    var mode = _goal != null ? _mode : Mode.None;
                    var goal = _goal;
                    string nm = _name;
                    if (mode != Mode.None)
                    {
                        Ensure();
                        CurrentMode = mode; Goal = goal;
                        if (_headOf != goal) { _headOf = goal; _head = SpeechBubble.HeadHeight(goal); }
                        float head = _head;
                        Vector3 sp = cam.WorldToScreenPoint(goal.position + Vector3.up * (head + 0.35f));
                        Vector2 screen = new Vector2(Screen.width, Screen.height);
                        float scale = _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
                        float margin = L.QuestPointerMargin * scale;
                        bool onScreen = sp.z > 0f && sp.x > margin && sp.x < screen.x - margin && sp.y > margin && sp.y < screen.y - margin;
                        float dist = Vector3.Distance(_player.transform.position, goal.position);
                        if (!onScreen || dist > L.QuestPointerNear)
                        {
                            show = true;
                            OnEdge = !onScreen;
                            Vector2 at; float ang = 0f;
                            if (OnEdge) at = EdgePoint(sp, screen, margin, out ang);
                            else at = new Vector2(sp.x, sp.y);
                            if (!_placed || Alpha < 0.05f) { _shown = at; _placed = true; }
                            else _shown = Vector2.Lerp(_shown, at, 1f - Mathf.Exp(-dt / Mathf.Max(0.005f, L.QuestPointerFollow)));
                            _root.anchoredPosition = _shown / scale;

                            Color col = mode == Mode.Talk ? L.QuestPointerTalkColor : L.QuestPointerHuntColor;
                            _arrowImg.color = col; _diamondImg.color = col;
                            _arrow.gameObject.SetActive(OnEdge);
                            _diamond.gameObject.SetActive(!OnEdge);
                            float bob = Mathf.Sin(Time.unscaledTime * L.QuestPointerBobSpeed) * L.QuestPointerBob;
                            if (OnEdge)
                            {
                                _arrow.localRotation = Quaternion.Euler(0f, 0f, ang);
                                _arrow.anchoredPosition = (Vector2)(_arrow.localRotation * Vector3.up) * bob * 0.5f;
                                // label sits on the inner side of the arrow
                                Vector2 inward = -(Vector2)(_arrow.localRotation * Vector3.up);
                                _label.rectTransform.anchoredPosition = inward * L.QuestPointerLabelGap;
                            }
                            else
                            {
                                _diamond.anchoredPosition = new Vector2(0f, bob * 0.4f);
                                _label.rectTransform.anchoredPosition = new Vector2(0f, L.QuestPointerLabelGap * 0.8f);
                            }
                            string text = $"{nm} {Mathf.RoundToInt(dist)}m";
                            if (_label.text != text) _label.text = text;
                        }
                    }
                }
            }
            if (_group != null)
                _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, dt / Mathf.Max(0.02f, L.QuestPointerFade));
            if (!show && _group != null && _group.alpha <= 0f) _placed = false;
        }
    }
}
