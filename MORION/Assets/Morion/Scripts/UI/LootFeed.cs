using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // UI_LOOTFEED: every item she is handed (GameLoop.ItemGiven) slides in as a small card on the right side of the
    // screen: the item's icon in a frame of its rarity's colour, its name in that colour, and one short line on what
    // became of it (put on, a better piece in the bag, into the bag, sold because the bag was full, or a potion).
    // Newest on top; older cards slide down to make room; at most a few at once (the oldest leaves early). The same
    // item again within a moment adds "×2" to its card instead of a new one. Each fades out after a few seconds;
    // a menu hides the stack and holds its time. Tunables: LookProfile.LootFeed*.
    public class LootFeed : MonoBehaviour
    {
        public static LootFeed Instance { get; private set; }

        class Card
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public IconSlot Icon;
            public Text Name, Tag;
            public string Id; public int Kind, Count;
            public float Age, Y, Gone = -1f;   // Gone: seconds into its early leave (-1 = not leaving early)
        }

        // read-outs for the self-test
        public int Shown { get; private set; }
        public int Merged { get; private set; }
        public int Live => _cards.Count;
        public string TopName => _cards.Count > 0 ? _cards[0].Name.text : "";
        public string TopTag => _cards.Count > 0 ? _cards[0].Tag.text : "";
        public float TopAlpha => _cards.Count > 0 ? _cards[0].Group.alpha : 0f;

        readonly List<Card> _cards = new();
        readonly Stack<Card> _pool = new();
        RectTransform _stack;
        Font _font;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("LootFeed").AddComponent<LootFeed>();
            GameLoop.ItemGiven -= OnGiven;
            GameLoop.ItemGiven += OnGiven;
        }

        static void OnGiven(ItemInstance item, string source, int result)
        {
            if (Instance != null) Instance.Push(item, result);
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
            var go = new GameObject("Stack", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _stack = (RectTransform)go.transform;
            _stack.anchorMin = _stack.anchorMax = _stack.pivot = new Vector2(1f, 0.5f);
            _stack.sizeDelta = Vector2.zero;
            var hud = FindAnyObjectByType<HudController>();
            _font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : IconSlot.UIFont;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // How visible a card is `age` s in, with a life of `life` s and fades of `fadeIn`/`fadeOut` s.
        public static float LootFeedAlpha(float age, float life, float fadeIn, float fadeOut)
        {
            if (age < 0f || age >= life) return 0f;
            float a = Mathf.Min(Mathf.Clamp01(age / Mathf.Max(0.01f, fadeIn)), Mathf.Clamp01((life - age) / Mathf.Max(0.01f, fadeOut)));
            return a * a * (3f - 2f * a);
        }
        // How far right of its place (px) a card is `age` s in while sliding in over `slideIn` s: eased, 0 after.
        public static float LootFeedSlide(float age, float slideIn, float distance)
        {
            float k = Mathf.Clamp01(age / Mathf.Max(0.01f, slideIn));
            return Mathf.Max(0f, distance) * Mathf.Pow(1f - k, 3f);
        }
        // Where card `index` (0 = newest) sits, px down from the top of the stack.
        public static float LootFeedSlotY(int index, float spacing) => -Mathf.Max(0, index) * Mathf.Max(0f, spacing);
        // Does a new hand-out join the newest card: same item, same outcome, and within `window` s of that card.
        public static bool LootFeedJoins(string topId, int topKind, float topAge, string id, int kind, float window)
            => !string.IsNullOrEmpty(id) && id == topId && kind == topKind && topAge >= 0f && topAge <= Mathf.Max(0f, window);
        // The line under the name for an outcome (-1 potion, else GameState.PickupResult as a number).
        public static string LootFeedTag(int kind, int sellValue, LookProfile L)
        {
            switch (kind)
            {
                case -1: return L.LootFeedPotionTag;
                case (int)GameState.PickupResult.Equipped: return L.LootFeedEquippedTag;
                case (int)GameState.PickupResult.Better: return L.LootFeedBetterTag;
                case (int)GameState.PickupResult.Sold: return string.Format(L.LootFeedSoldTag, sellValue);
                default: return L.LootFeedStoredTag;
            }
        }
        public static Color LootFeedTagColor(int kind, LookProfile L)
        {
            switch (kind)
            {
                case -1: return L.LootFeedPotionColor;
                case (int)GameState.PickupResult.Equipped: return L.LootFeedEquippedColor;
                case (int)GameState.PickupResult.Better: return L.LootFeedBetterColor;
                case (int)GameState.PickupResult.Sold: return L.LootFeedSoldColor;
                default: return L.LootFeedStoredColor;
            }
        }

        public void Push(ItemInstance item, int kind)
        {
            var L = Look;
            if (!L.LootFeedEnabled || item == null || item.Data == null) return;
            string id = item.Data.Id;
            if (_cards.Count > 0 && LootFeedJoins(_cards[0].Id, _cards[0].Kind, _cards[0].Age, id, kind, L.LootFeedMergeWindow) && _cards[0].Gone < 0f)
            {
                var top = _cards[0];
                top.Count++;
                top.Age = Mathf.Min(top.Age, Mathf.Max(0.01f, L.LootFeedFadeIn));   // keep it up, no second slide
                top.Name.text = NameText(item.Data, top.Count);
                Merged++;
                return;
            }
            var c = _pool.Count > 0 ? _pool.Pop() : Build();
            c.Root.gameObject.SetActive(true);
            c.Id = id; c.Kind = kind; c.Count = 1; c.Age = 0f; c.Gone = -1f;
            c.Y = LootFeedSlotY(0, L.LootFeedSpacing) + L.LootFeedSpacing * 0.5f;   // starts a little above, drops in
            var rc = IconLibrary.RarityColor(item.Data.Rarity);
            c.Icon.Set(IconLibrary.Item(item.Data), rc, Color.white);
            c.Name.text = NameText(item.Data, 1);
            c.Name.color = Color.Lerp(Color.white, rc, Mathf.Clamp01(L.LootFeedNameTint));
            c.Tag.text = LootFeedTag(kind, item.SellValue, L);
            c.Tag.color = LootFeedTagColor(kind, L);
            _cards.Insert(0, c);
            Shown++;
            int max = Mathf.Max(1, L.LootFeedMax);
            for (int i = max; i < _cards.Count; i++) if (_cards[i].Gone < 0f) _cards[i].Gone = 0f;   // too many: the oldest leave early
        }

        static string NameText(ItemData d, int count)
            => count > 1 ? $"{d.DisplayName} ×{count}" : d.DisplayName;

        Card Build()
        {
            var L = Look;
            var c = new Card();
            var go = new GameObject("LootCard", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(_stack, false);
            c.Root = (RectTransform)go.transform;
            c.Root.anchorMin = c.Root.anchorMax = c.Root.pivot = new Vector2(1f, 1f);
            c.Root.sizeDelta = new Vector2(L.LootFeedWidth, L.LootFeedHeight);
            var bg = go.GetComponent<Image>(); bg.raycastTarget = false; bg.color = L.LootFeedPanel;
            UiSkin.Panel(bg);
            c.Group = go.GetComponent<CanvasGroup>(); c.Group.blocksRaycasts = false; c.Group.interactable = false; c.Group.alpha = 0f;
            float icon = Mathf.Min(L.LootFeedIconSize, L.LootFeedHeight - 8f);
            c.Icon = IconSlot.Create("Icon", c.Root, new Vector2(0f, 0.5f), new Vector2(8f, 0f), icon);
            c.Icon.Root.pivot = new Vector2(0f, 0.5f);
            c.Name = MakeText("Name", c.Root, L.LootFeedNameSize, FontStyle.Bold, new Vector2(icon + 18f, 9f));
            c.Tag = MakeText("Tag", c.Root, L.LootFeedTagSize, FontStyle.Normal, new Vector2(icon + 18f, -13f));
            return c;
        }

        Text MakeText(string name, Transform parent, int size, FontStyle style, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(Look.LootFeedWidth - pos.x - 8f, size + 8f);
            var t = go.GetComponent<Text>();
            t.font = _font; t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.75f);
            return t;
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool menu = MenuState.AnyOpen;
            float life = Mathf.Max(0.5f, L.LootFeedSeconds);
            _stack.anchoredPosition = new Vector2(-L.LootFeedMargin, L.LootFeedTopY);
            for (int i = _cards.Count - 1; i >= 0; i--)
            {
                var c = _cards[i];
                if (!menu)
                {
                    c.Age += dt;
                    if (c.Gone >= 0f) c.Gone += dt;
                }
                float a = LootFeedAlpha(c.Age, life, L.LootFeedFadeIn, L.LootFeedFadeOut);
                if (c.Gone >= 0f) a = Mathf.Min(a, 1f - Mathf.Clamp01(c.Gone / Mathf.Max(0.01f, L.LootFeedFadeOut)));
                bool over = c.Age >= life || (c.Gone >= 0f && c.Gone >= L.LootFeedFadeOut);
                if (over) { Recycle(c); _cards.RemoveAt(i); continue; }
                float targetY = LootFeedSlotY(i, L.LootFeedSpacing);
                c.Y = Mathf.Lerp(c.Y, targetY, 1f - Mathf.Exp(-Mathf.Max(0.1f, L.LootFeedShiftRate) * dt));
                float x = LootFeedSlide(c.Age, L.LootFeedSlideIn, L.LootFeedSlidePx);
                c.Root.anchoredPosition = new Vector2(x, c.Y);
                c.Group.alpha = menu ? 0f : a;
            }
        }

        void Recycle(Card c)
        {
            c.Group.alpha = 0f;
            c.Root.gameObject.SetActive(false);
            _pool.Push(c);
        }

        internal void ResetForTest()
        {
            foreach (var c in _cards) Recycle(c);
            _cards.Clear();
        }
        internal float AgeOfForTest(int i) => i >= 0 && i < _cards.Count ? _cards[i].Age : -1f;
        internal bool LeavingForTest(int i) => i >= 0 && i < _cards.Count && _cards[i].Gone >= 0f;
        internal static void HookForTest(ItemInstance item, int kind) => OnGiven(item, "test", kind);
    }
}
