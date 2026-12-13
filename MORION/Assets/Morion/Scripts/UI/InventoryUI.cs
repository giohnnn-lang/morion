using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Morion.Core;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // I: open/close · arrows or WASD: move in the bag grid · Enter: equip · X: sell · U: enhance.
    // Shows equipped slots (icon rows), the bag as a 6x4 icon grid, and the selected item's
    // stat change versus what is worn in that slot.
    public partial class InventoryUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public GameObject Panel;
        public Text EquipText;
        public Text BagText;
        public Text DetailText;

        private PlayerController _player;
        private GameLoop _loop;
        private int _cursor;
        private GameState _preview; // editor capture only

        public const int Cols = 6, Rows = 4;
        const float Cell = 76f, Step = 84f;
        private IconSlot[] _cells;
        private IconSlot[] _equipSlots;
        private Text[] _equipLabels;
        private IconSlot _detailIcon;
        public int CellCount => _cells?.Length ?? 0;
        public Texture DetailIconTexture => _detailIcon?.Icon.texture;

        // Icon widgets are built from code under Panel the first time they are needed.
        void EnsureLayout()
        {
            if (_cells != null || Panel == null) return;
            var p = Panel.transform;
            var tl = new Vector2(0, 1);
            _cells = new IconSlot[Cols * Rows];
            for (int i = 0; i < _cells.Length; i++)
                _cells[i] = IconSlot.Create($"Cell{i}", p, tl, new Vector2(370 + (i % Cols) * Step, -92 - (i / Cols) * Step), Cell);
            _equipSlots = new IconSlot[GameState.EquipSlots.Length];
            _equipLabels = new Text[_equipSlots.Length];
            for (int i = 0; i < _equipSlots.Length; i++)
            {
                _equipSlots[i] = IconSlot.Create($"Equip{i}", p, tl, new Vector2(24, -92 - i * 66), 60);
                var lr = IconSlot.Rect($"EquipLabel{i}", p, tl, new Vector2(94, -92 - i * 66), new Vector2(250, 60));
                _equipLabels[i] = IconSlot.Label("Text", lr, 16, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one);
            }
            _detailIcon = IconSlot.Create("DetailIcon", p, tl, new Vector2(24, -440), 128);
            _cellScale = new float[_cells.Length];
            for (int i = 0; i < _cellScale.Length; i++) _cellScale[i] = 1f;
            // the panel and its texts come from the scene: skin them here (rounded warm panel, warm labels)
            UiSkin.Panel(Panel.GetComponent<Image>());
            JuiceLayout();
            foreach (var t in Panel.GetComponentsInChildren<Text>(true))
            {
                if (t.transform.parent == Panel.transform) { UiSkin.Text(t); t.text = UiSkin.WarmText(t.text); }
            }
        }

        // Selected cell springs up to UiSelectScale (overshooting a touch), the others settle back to 1.
        float[] _cellScale, _cellVel;
        public float SelectedCellScale => _cells != null && _cursor >= 0 && _cursor < _cells.Length ? _cells[_cursor].Root.localScale.x : 1f;
        void AnimateCells(float dt)
        {
            if (_cells == null || _cellScale == null || State == null) return;
            if (_cellVel == null) _cellVel = new float[_cells.Length];
            var L = UiSkin.Look;
            float k = Mathf.Max(1f, L.UiSelectSpring);
            int n = State.Inventory.Count;
            for (int i = 0; i < _cells.Length; i++)
            {
                float want = i == _cursor && i < n ? (UiSkin.On ? L.UiSelectScale : 1.08f) : 1f;
                // critically under-damped spring: quick, with a small bounce
                _cellVel[i] += ((want - _cellScale[i]) * k * k - _cellVel[i] * k * 1.1f) * dt;
                _cellScale[i] += _cellVel[i] * dt;
                _cells[i].Root.localScale = new Vector3(_cellScale[i], _cellScale[i], 1f);
            }
        }

        GameState State => _player != null && _player.State != null ? _player.State : _preview;

        // Editor capture: draw a given state without a running player.
        public void ShowPreview(GameState st, int cursor)
        {
            _preview = st; _cursor = cursor;
            if (Panel != null) Panel.SetActive(true);
            Redraw();
        }

        void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();
            _loop = _player != null ? _player.GetComponent<GameLoop>() : null;
            SetOpen(false);
        }

        void OnDestroy() { IsOpen = false; }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (Panel != null) Panel.SetActive(open);
            if (open) Redraw();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.I) && !ShopUI.IsOpen && !CodexUI.IsOpen && !SkillBookUI.IsOpen) SetOpen(!IsOpen);
            if (!IsOpen || State == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { SetOpen(false); return; }

            var bag = State.Inventory;
            int cursorBefore = _cursor;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) _cursor--;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) _cursor++;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _cursor -= Cols;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _cursor += Cols;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) EquipSelected();
            if (Input.GetKeyDown(KeyCode.X)) SellSelected();
            if (Input.GetKeyDown(KeyCode.U)) EnhanceSelected();
            _cursor = bag.Count == 0 ? 0 : Mathf.Clamp(_cursor, 0, bag.Count - 1);
            if (_cursor != cursorBefore) JuiceCursorMoved();
            Redraw();
            AnimateCells(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            AnimateJuice(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        ItemInstance Selected
        {
            get
            {
                var bag = State.Inventory;
                return _cursor >= 0 && _cursor < bag.Count ? bag[_cursor] : null;
            }
        }

        public void EquipSelected()
        {
            var item = Selected;
            if (item == null || _player == null) return;
            if (State.Equip(item, out var reason))
            {
                _player.ApplyEquipTint();
                _loop?.Log($"장착: {item.Data.DisplayName} Q{item.Quality}");
                JuiceEquipped(System.Array.IndexOf(GameState.EquipSlots, item.Data.Slot));
            }
            else { _loop?.Log($"장착 불가: {item.Data.DisplayName} ({reason})"); JuiceDenied(); }
        }

        public void SellSelected()
        {
            var item = Selected;
            if (item == null) return;
            int value = item.SellValue;
            if (State.Sell(item)) { _loop?.Log($"판매: {item.Data.DisplayName} +{value}G"); JuiceSold(); }
            else JuiceDenied();
        }

        // U: enhance the selected bag item. Failure loses gold only — the item is never destroyed.
        public void EnhanceSelected()
        {
            var item = Selected;
            if (item == null || State == null) return;
            int cost = GameState.EnhanceCost(item);
            switch (State.TryEnhance(item, out var reason))
            {
                case GameState.EnhanceOutcome.Success:
                    Sfx.PlayLevelUp();
                    JuiceEnhanced();
                    _loop?.Log($"강화 성공! {Colored(item)} -{cost}G (보너스 +{Mathf.RoundToInt((ItemInstance.BonusScale(item.Enhance) - 1f) * 100f)}%)");
                    break;
                case GameState.EnhanceOutcome.Failed:
                    JuiceDenied();
                    _loop?.Log($"강화 실패… {item.Data.DisplayName} +{item.Enhance} 유지 -{cost}G (아이템은 안전합니다)");
                    break;
                default:
                    JuiceDenied();
                    _loop?.Log($"강화 불가: {item.Data.DisplayName} ({reason})");
                    break;
            }
            Redraw();
        }

        public void SelectIndex(int i) { _cursor = i; Redraw(); }

        static string Hex(Rarity r) => r switch
        {
            Rarity.Common => "#E8E8E8", Rarity.Fine => "#7CE07C", Rarity.Rare => "#6FB6FF",
            Rarity.Epic => "#D08CFF", Rarity.Legendary => "#FFB347", _ => "#FF6F6F"
        };

        public static string Colored(ItemInstance it) =>
            $"<color={Hex(it.Data.Rarity)}>{it.Data.DisplayName}</color> Q{it.Quality}" + (it.Enhance > 0 ? $" <color=#FFD966>+{it.Enhance}</color>" : "");

        public void Redraw()
        {
            var st = State;
            if (st == null) return;
            EnsureLayout();

            if (EquipText != null) EquipText.text = $"<b>장착 중</b>   <color=#FFD966>골드 {st.Gold}G</color>";
            for (int i = 0; i < GameState.EquipSlots.Length && _equipSlots != null; i++)
            {
                var slot = GameState.EquipSlots[i];
                var e = st.GetEquipped(slot);
                var es = _equipSlots[i];
                es.Set(IconLibrary.Item(e?.Data), e != null ? IconLibrary.RarityColor(e.Data.Rarity) * 0.9f : (UiSkin.On ? new Color(0.62f, 0.48f, 0.42f) : new Color(0.3f, 0.3f, 0.36f)), Color.white);
                es.SetShade(0f);
                es.TopLeft.text = ""; es.TopRight.text = ""; es.Bottom.text = e != null ? $"Q{e.Quality}{(e.Enhance > 0 ? $" +{e.Enhance}" : "")}" : "";
                _equipLabels[i].text = UiSkin.WarmText($"<color=#AFA8C8>{ItemData.SlotName(slot)}</color>\n" +
                    (e != null ? Colored(e) : "<color=#777777>(비어 있음)</color>"));
            }

            var bag = st.Inventory;
            if (BagText != null)
                BagText.text = UiSkin.WarmText($"<b>가방 {bag.Count}/{GameState.InventoryCapacity}</b>   <size=14><color=#9C96B4><color=#7CFF7C>▲</color> 더 좋은 장비 · <color=#FF7070>Lv</color> 레벨 부족</color></size>");
            for (int i = 0; _cells != null && i < _cells.Length; i++)
            {
                var c = _cells[i];
                var it = i < bag.Count ? bag[i] : null;
                bool sel = it != null && i == _cursor;
                if (it == null)
                {
                    c.Set(null, UiSkin.On ? new Color(0.5f, 0.38f, 0.33f) : new Color(0.22f, 0.21f, 0.28f), Color.white);
                    c.TopLeft.text = c.TopRight.text = c.Bottom.text = "";
                    c.SetShade(0f);
                    if (!Application.isPlaying) c.Root.localScale = Vector3.one;
                    continue;
                }
                bool lowLv = st.Level < it.Data.RequiredLevel;
                var frame = sel ? new Color(1f, 0.93f, 0.55f) : IconLibrary.RarityColor(it.Data.Rarity) * 0.85f;
                c.Set(IconLibrary.Item(it.Data), frame, lowLv ? new Color(0.55f, 0.5f, 0.5f) : Color.white);
                c.TopRight.text = st.IsUpgrade(it) ? "<color=#7CFF7C>▲</color>" : "";
                c.TopLeft.text = lowLv ? $"<color=#FF7070>Lv{it.Data.RequiredLevel}</color>" : "";
                c.Bottom.text = $"Q{it.Quality}{(it.Enhance > 0 ? $" +{it.Enhance}" : "")}";
                c.SetShade(0f);
                if (!Application.isPlaying) c.Root.localScale = sel ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
                if (sel) c.Root.SetAsLastSibling();
            }

            var cur = Selected;
            if (_detailIcon != null)
            {
                _detailIcon.Set(IconLibrary.Item(cur?.Data), cur != null ? IconLibrary.RarityColor(cur.Data.Rarity) : (UiSkin.On ? new Color(0.62f, 0.48f, 0.42f) : new Color(0.3f, 0.3f, 0.36f)), Color.white);
                _detailIcon.SetShade(0f);
                _detailIcon.TopLeft.text = _detailIcon.TopRight.text = _detailIcon.Bottom.text = "";
            }
            if (DetailText != null) DetailText.text = UiSkin.WarmText(Detail(st, cur));
        }

        public static string Detail(GameState st, ItemInstance it, string footer = null)
        {
            if (it == null) return "방향키/WASD 선택 · Enter 장착 · X 판매 · U 강화 · I/Esc 닫기";
            var cur = st.GetEquipped(it.Data.Slot);
            StatBlock a = it.Bonus, b = cur?.Bonus ?? default;
            var sb = new StringBuilder();
            sb.Append($"<b>{Colored(it)}</b>  [{ItemData.RarityName(it.Data.Rarity)} · {ItemData.SlotName(it.Data.Slot)} · Lv.{it.Data.RequiredLevel}]\n");
            sb.Append($"<i>{it.Data.Description}</i>\n");
            sb.Append(cur != null ? $"현재 장착: {Colored(cur)}\n" : "현재 장착: 없음\n");
            var stats = new StringBuilder();
            Line(stats, "공격", a.Attack, b.Attack, 1f, "");
            Line(stats, "방어", a.Defense, b.Defense, 1f, "");
            Line(stats, "HP", a.MaxHP, b.MaxHP, 1f, "");
            Line(stats, "MP", a.MaxMP, b.MaxMP, 1f, "");
            Line(stats, "치명", a.CritChance, b.CritChance, 100f, "%");
            Line(stats, "이동", a.MoveSpeed, b.MoveSpeed, 1f, "");
            Line(stats, "공속", a.AttackSpeed, b.AttackSpeed, 100f, "%");
            sb.Append(stats).Append('\n');
            sb.Append(GearSets.Lines(st, it.Data.Id));   // GEAR_SETS
            if (it.Enhance >= GameState.MaxEnhance)
                sb.Append($"<color=#FFD966>강화 +{it.Enhance} (최대) · 보너스 +{Mathf.RoundToInt((ItemInstance.BonusScale(it.Enhance) - 1f) * 100f)}%</color>\n");
            else
            {
                int cost = GameState.EnhanceCost(it);
                string costColor = st.Gold >= cost ? "#FFD966" : "#FF7070";
                sb.Append($"강화 +{it.Enhance}→+{it.Enhance + 1} · <color={costColor}>{cost}G</color> · 성공률 {Mathf.RoundToInt(GameState.EnhanceChance(it.Enhance) * 100f)}% · U 강화 (실패해도 파괴 없음)\n");
            }
            sb.Append(footer ?? $"<color=#FFD966>판매가 {it.SellValue}G</color>   ·   Enter 장착 · X 판매 · U 강화");
            return sb.ToString();
        }

        static void Line(StringBuilder sb, string label, float mine, float worn, float scale, string unit)
        {
            if (Mathf.Abs(mine) < 0.0001f && Mathf.Abs(worn) < 0.0001f) return;
            float d = (mine - worn) * scale;
            string diff = Mathf.Abs(d) < 0.05f ? "<color=#AAAAAA>(=)</color>"
                : d > 0 ? $"<color=#7CFF7C>(+{d:0.#}{unit})</color>" : $"<color=#FF7070>({d:0.#}{unit})</color>";
            sb.Append($"{label} {mine * scale:0.#}{unit} {diff}\n");
        }
    }
}
