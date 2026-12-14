using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class MenuState
    {
        public static bool AnyOpen => InventoryUI.IsOpen || ShopUI.IsOpen || PauseMenu.IsOpen || CodexUI.IsOpen || SkillBookUI.IsOpen || AbilityChoiceUI.IsOpen;
    }

    // Merchant window: list of wares (icon, name, price), stat comparison against what is worn,
    // ↑↓/W/S select · Enter buy · Esc/E close. Widgets are built from code under the HUD canvas.
    public class ShopUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static ShopUI Instance { get; private set; }

        const int MaxRows = 8;
        const float RowH = 58f;

        private ShopData _shop;
        private ItemInstance[] _wares;
        private int[] _wareprices;
        private int _cursor;
        private int _openedFrame = -1;
        private PlayerController _player;
        private GameLoop _loop;
        private GameState _preview; // editor capture only

        private GameObject _panel;
        private Text _title, _gold, _detail, _footer;
        private IconSlot[] _icons;
        private Text[] _names, _prices;
        private Image[] _rowBacks;
        private IconSlot _bigIcon;

        GameState State => _player != null && _player.State != null ? _player.State : _preview;
        public int WareCount => _wares?.Length ?? 0;

        public static ShopUI Ensure()
        {
            if (Instance != null) return Instance;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("ShopUI", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            return go.AddComponent<ShopUI>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }

        public void Open(ShopData shop, ItemCatalog catalog, GameState previewState = null)
        {
            _shop = shop;
            _preview = previewState;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_loop == null && _player != null) _loop = _player.GetComponent<GameLoop>();
            var list = new System.Collections.Generic.List<ItemInstance>();
            var prices = new System.Collections.Generic.List<int>();
            foreach (var e in shop.Entries)
            {
                var it = catalog?.Create(e.ItemId, e.Quality);
                if (it != null) { list.Add(it); prices.Add(e.Price); }
                else Debug.LogWarning($"[SHOP] {shop.Id}: unknown item {e.ItemId}");
            }
            _wares = list.ToArray();
            _wareprices = prices.ToArray();
            _cursor = 0;
            _openedFrame = Time.frameCount;
            Build();
            _panel.SetActive(true);
            IsOpen = true;
            Redraw();
        }

        public void Close()
        {
            IsOpen = false;
            if (_panel != null) _panel.SetActive(false);
        }

        public int PriceOf(int i) => _wareprices[i];

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openedFrame) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _cursor--;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _cursor++;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) BuySelected();
            _cursor = Mathf.Clamp(_cursor, 0, Mathf.Max(0, WareCount - 1));
            Redraw();
            AnimateRows();
        }

        // ---- row juice: selected row slides out, refused buy shakes it, a buy flashes it ------------------------
        float[] _rowOff, _rowVel;
        RectTransform[][] _rowParts; Vector2[][] _rowHome;
        float _shakeT = -1f, _flashT = -1f; int _fxRow = -1;
        public float RowOffset(int i) => _rowOff != null && i >= 0 && i < _rowOff.Length ? _rowOff[i] : 0f;
        public bool Shaking => _shakeT >= 0f;
        public bool Flashing => _flashT >= 0f;

        void AnimateRows()
        {
            if (_rowOff == null || !UiSkin.On) return;
            var L = UiSkin.Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), k = Mathf.Max(1f, L.UiSelectSpring);
            if (_shakeT >= 0f && (_shakeT += dt) > Mathf.Max(0.01f, L.UiDenyShakeTime)) _shakeT = -1f;
            if (_flashT >= 0f && (_flashT += dt) > Mathf.Max(0.01f, L.UiDoneFlashTime)) _flashT = -1f;
            for (int i = 0; i < _rowOff.Length; i++)
            {
                float target = i == _cursor && i < WareCount ? L.UiRowSlide : 0f;
                _rowVel[i] += ((target - _rowOff[i]) * k * k - 2f * k * 0.8f * _rowVel[i]) * dt;
                _rowOff[i] += _rowVel[i] * dt;
                float x = _rowOff[i];
                if (i == _fxRow && _shakeT >= 0f)
                {
                    float u = _shakeT / Mathf.Max(0.01f, L.UiDenyShakeTime);
                    x += Mathf.Sin(_shakeT * 70f) * L.UiDenyShake * (1f - u);
                }
                for (int j = 0; j < _rowParts[i].Length; j++)
                    if (_rowParts[i][j] != null) _rowParts[i][j].anchoredPosition = _rowHome[i][j] + new Vector2(x, 0f);
                if (i == _fxRow && _flashT >= 0f)
                {
                    float u = _flashT / Mathf.Max(0.01f, L.UiDoneFlashTime);
                    _rowBacks[i].color = Color.Lerp(_rowBacks[i].color, L.UiDoneFlash, (1f - u) * (1f - u));
                }
            }
        }

        public void Select(int i) { _cursor = Mathf.Clamp(i, 0, Mathf.Max(0, WareCount - 1)); Redraw(); }

        public bool BuySelected()
        {
            if (WareCount == 0 || State == null) return false;
            var ware = _wares[_cursor];
            int price = PriceOf(_cursor);
            // each purchase is a fresh instance; the displayed ware stays in stock
            var bought = new ItemInstance(ware.Data, ware.Quality);
            if (!State.Buy(bought, price, out var result, out var reason))
            {
                _loop?.Log($"구매 불가: {ware.Data.DisplayName} — {reason}");
                _fxRow = _cursor; _shakeT = 0f; _flashT = -1f;
                Sfx.PlayUiDeny();
                Redraw();
                return false;
            }
            string where = result == GameState.PickupResult.Equipped ? "빈 슬롯에 장착" : result == GameState.PickupResult.Better ? "가방 ▲ 더 좋은 장비 (I키로 장착)" : "가방";
            _loop?.Log($"구매: {ware.Data.DisplayName} Q{ware.Quality} -{price}G → {where}");
            _player?.ApplyEquipTint();
            _fxRow = _cursor; _flashT = 0f; _shakeT = -1f;
            Sfx.PlayBuy();
            Redraw();
            return true;
        }

        void Build()
        {
            if (_panel != null) return;
            var p = IconSlot.Rect("Panel", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 600));
            p.pivot = new Vector2(0.5f, 0.5f); p.anchoredPosition = Vector2.zero;
            _panel = p.gameObject;
            _panel.AddComponent<Image>().color = new Color(0.13f, 0.09f, 0.07f, 0.94f);
            UiSkin.Panel(_panel.GetComponent<Image>());
            var tl = new Vector2(0, 1);
            Text T(string n, Vector2 pos, Vector2 size, int fs, TextAnchor a)
            {
                var r = IconSlot.Rect(n, p, tl, pos, size);
                var t = IconSlot.Label("Text", r, fs, a, Vector2.zero, Vector2.one);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return t;
            }
            _title = T("Title", new Vector2(24, -14), new Vector2(700, 40), 26, TextAnchor.MiddleLeft);
            _gold = T("Gold", new Vector2(720, -14), new Vector2(256, 40), 22, TextAnchor.MiddleRight);
            _icons = new IconSlot[MaxRows]; _names = new Text[MaxRows]; _prices = new Text[MaxRows]; _rowBacks = new Image[MaxRows];
            for (int i = 0; i < MaxRows; i++)
            {
                float y = -66 - i * RowH;
                var back = IconSlot.Rect($"Row{i}", p, tl, new Vector2(20, y), new Vector2(540, RowH - 4));
                _rowBacks[i] = back.gameObject.AddComponent<Image>();
                UiSkin.Highlight(_rowBacks[i], _rowBacks[i].color);
                _icons[i] = IconSlot.Create($"Icon{i}", p, tl, new Vector2(26, y - 2), RowH - 8);
                _names[i] = T($"Name{i}", new Vector2(86, y), new Vector2(330, RowH - 4), 17, TextAnchor.MiddleLeft);
                _prices[i] = T($"Price{i}", new Vector2(420, y), new Vector2(130, RowH - 4), 19, TextAnchor.MiddleRight);
            }
            _bigIcon = IconSlot.Create("BigIcon", p, tl, new Vector2(580, -66), 128);
            _detail = T("Detail", new Vector2(580, -204), new Vector2(400, 330), 16, TextAnchor.UpperLeft);
            _footer = T("Footer", new Vector2(24, -556), new Vector2(950, 34), 15, TextAnchor.MiddleLeft);
            _rowOff = new float[MaxRows]; _rowVel = new float[MaxRows];
            _rowParts = new RectTransform[MaxRows][]; _rowHome = new Vector2[MaxRows][];
            for (int i = 0; i < MaxRows; i++)
            {
                _rowParts[i] = new[] { _rowBacks[i].rectTransform, _icons[i].Root, (RectTransform)_names[i].transform.parent, (RectTransform)_prices[i].transform.parent };
                _rowHome[i] = new Vector2[_rowParts[i].Length];
                for (int j = 0; j < _rowParts[i].Length; j++) _rowHome[i][j] = _rowParts[i][j] != null ? _rowParts[i][j].anchoredPosition : Vector2.zero;
            }
        }

        public void Redraw()
        {
            if (_panel == null || _shop == null) return;
            var st = State;
            _title.text = $"<b>{_shop.DisplayName}</b>  <size=16><color=#E8D2B0>{_shop.MerchantName}: {_shop.Greeting}</color></size>";
            _gold.text = st != null ? $"<color=#FFD966>골드 {st.Gold}G</color>" : "";
            for (int i = 0; i < MaxRows; i++)
            {
                bool has = i < WareCount;
                _rowBacks[i].gameObject.SetActive(has); _icons[i].Root.gameObject.SetActive(has);
                _names[i].gameObject.SetActive(has); _prices[i].gameObject.SetActive(has);
                if (!has) continue;
                var it = _wares[i];
                bool sel = i == _cursor;
                int price = PriceOf(i);
                bool afford = st != null && st.Gold >= price;
                bool lowLv = st != null && st.Level < it.Data.RequiredLevel;
                _rowBacks[i].color = UiSkin.On
                    ? (sel ? new Color(0.86f, 0.62f, 0.38f, 0.85f) : new Color(0.55f, 0.40f, 0.34f, 0.55f))
                    : (sel ? new Color(0.55f, 0.42f, 0.18f, 0.85f) : new Color(0.22f, 0.16f, 0.12f, 0.75f));
                _icons[i].Set(IconLibrary.Item(it.Data), IconLibrary.RarityColor(it.Data.Rarity) * 0.9f, lowLv ? new Color(0.6f, 0.55f, 0.55f) : Color.white);
                _icons[i].SetShade(0f);
                _icons[i].TopLeft.text = ""; _icons[i].Bottom.text = "";
                _icons[i].TopRight.text = st != null && st.IsUpgrade(it) ? "<color=#7CFF7C>▲</color>" : "";
                string lv = lowLv ? $" <color=#FF7070>Lv.{it.Data.RequiredLevel}</color>" : "";
                _names[i].text = $"{InventoryUI.Colored(it)}{lv}\n<size=13><color=#BFAF98>{ItemData.SlotName(it.Data.Slot)} · {ItemData.RarityName(it.Data.Rarity)}</color></size>";
                _prices[i].text = afford ? $"<color=#FFD966>{price}G</color>" : $"<color=#FF7070>{price}G</color>";
            }
            var cur = WareCount > 0 ? _wares[_cursor] : null;
            _bigIcon.Set(IconLibrary.Item(cur?.Data), cur != null ? IconLibrary.RarityColor(cur.Data.Rarity) : Color.gray, Color.white);
            _bigIcon.SetShade(0f);
            _bigIcon.TopLeft.text = _bigIcon.TopRight.text = _bigIcon.Bottom.text = "";
            _detail.text = st != null && cur != null ? InventoryUI.Detail(st, cur, $"<color=#FFD966>가격 {PriceOf(_cursor)}G</color>") : "";
            _footer.text = "<color=#BFAF98>↑↓/W·S 선택 · Enter 구매 · Esc/E 닫기 · 빈 슬롯이면 바로 장착, 아니면 가방으로</color>";
        }
    }
}
