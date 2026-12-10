using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Morion.Core;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // I: open/close · ↑↓ or W/S: select · Enter: equip · X: sell.
    // Shows equipped slots, the bag, and the selected item's stat change versus what is worn in that slot.
    public class InventoryUI : MonoBehaviour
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
            if (Input.GetKeyDown(KeyCode.I)) SetOpen(!IsOpen);
            if (!IsOpen || State == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { SetOpen(false); return; }

            var bag = State.Inventory;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _cursor--;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _cursor++;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) EquipSelected();
            if (Input.GetKeyDown(KeyCode.X)) SellSelected();
            _cursor = bag.Count == 0 ? 0 : Mathf.Clamp(_cursor, 0, bag.Count - 1);
            Redraw();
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
            }
            else _loop?.Log($"장착 불가: {item.Data.DisplayName} ({reason})");
        }

        public void SellSelected()
        {
            var item = Selected;
            if (item == null) return;
            int value = item.SellValue;
            if (State.Sell(item)) _loop?.Log($"판매: {item.Data.DisplayName} +{value}G");
        }

        public void SelectIndex(int i) { _cursor = i; Redraw(); }

        static string Hex(Rarity r) => r switch
        {
            Rarity.Common => "#E8E8E8", Rarity.Fine => "#7CE07C", Rarity.Rare => "#6FB6FF",
            Rarity.Epic => "#D08CFF", Rarity.Legendary => "#FFB347", _ => "#FF6F6F"
        };

        static string Colored(ItemInstance it) =>
            $"<color={Hex(it.Data.Rarity)}>{it.Data.DisplayName}</color> Q{it.Quality}";

        public void Redraw()
        {
            var st = State;
            if (st == null) return;

            var eq = new StringBuilder("<b>장착 중</b>\n");
            foreach (var slot in GameState.EquipSlots)
            {
                var e = st.GetEquipped(slot);
                eq.Append($"{ItemData.SlotName(slot),-4} : {(e != null ? Colored(e) : "<color=#888888>(비어 있음)</color>")}\n");
            }
            eq.Append($"\n골드 {st.Gold}G");
            if (EquipText != null) EquipText.text = eq.ToString();

            var bag = st.Inventory;
            var sb = new StringBuilder($"<b>가방 {bag.Count}/{GameState.InventoryCapacity}</b>\n");
            if (bag.Count == 0) sb.Append("<color=#888888>비어 있음 — 몬스터·상자·퀘스트에서 장비를 얻으세요</color>");
            for (int i = 0; i < bag.Count; i++)
            {
                var it = bag[i];
                string mark = st.IsUpgrade(it) ? " <color=#7CFF7C>▲</color>" : "";
                string lvl = st.Level < it.Data.RequiredLevel ? $" <color=#FF7070>Lv.{it.Data.RequiredLevel}</color>" : "";
                sb.Append(i == _cursor ? "<color=#FFE680>▶ </color>" : "   ");
                sb.Append($"[{ItemData.SlotName(it.Data.Slot)}] {Colored(it)}{mark}{lvl}\n");
            }
            if (BagText != null) BagText.text = sb.ToString();

            if (DetailText != null) DetailText.text = Detail(st, Selected);
        }

        static string Detail(GameState st, ItemInstance it)
        {
            if (it == null) return "↑↓ 선택 · Enter 장착 · X 판매 · I/Esc 닫기";
            var cur = st.GetEquipped(it.Data.Slot);
            StatBlock a = it.Bonus, b = cur?.Bonus ?? default;
            var sb = new StringBuilder();
            sb.Append($"<b>{Colored(it)}</b>  [{ItemData.RarityName(it.Data.Rarity)} · {ItemData.SlotName(it.Data.Slot)} · Lv.{it.Data.RequiredLevel}]\n");
            sb.Append($"<i>{it.Data.Description}</i>\n");
            sb.Append(cur != null ? $"현재 장착: {Colored(cur)}\n" : "현재 장착: 없음\n");
            Line(sb, "공격", a.Attack, b.Attack, 1f, "");
            Line(sb, "방어", a.Defense, b.Defense, 1f, "");
            Line(sb, "HP", a.MaxHP, b.MaxHP, 1f, "");
            Line(sb, "MP", a.MaxMP, b.MaxMP, 1f, "");
            Line(sb, "치명", a.CritChance, b.CritChance, 100f, "%");
            Line(sb, "이동", a.MoveSpeed, b.MoveSpeed, 1f, "");
            Line(sb, "공속", a.AttackSpeed, b.AttackSpeed, 100f, "%");
            sb.Append($"판매가 {it.SellValue}G   ·   Enter 장착 · X 판매");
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
