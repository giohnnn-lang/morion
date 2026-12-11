using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // Skill book (P, LookProfile.SkillBookKey): every skill in a list on the left (icon, name, hotbar key and
    // whether it can be used now: ready, cooling down, locked until a level, or another job's), and the selected
    // skill's picture, plain-language description and numbers on the right. ↑↓/W/S select, P/Esc close. The
    // description is written from the skill's data with the current job's multipliers, so it always matches
    // what the skill does. While open, MenuState blocks gameplay input.
    public class SkillBookUI : MonoBehaviour
    {
        public static SkillBookUI Instance { get; private set; }
        public static bool IsOpen { get; private set; }
        public static int LastCloseFrame = -1;

        class Row { public RectTransform Root; public Image Back; public IconSlot Icon; public Text Name, Tag; }

        GameObject _panel;
        Text _title, _detailName, _detailBody, _footer;
        IconSlot _detailIcon;
        readonly List<Row> _rows = new();
        PlayerController _player;
        SkillCaster _caster;
        int _cursor;

        public bool PanelActive => _panel != null && _panel.activeSelf;
        public int RowCount => _rows.Count;
        public int Cursor => _cursor;
        public string DetailText => _detailBody != null ? _detailBody.text : "";
        public string TagOf(int i) => i >= 0 && i < _rows.Count ? _rows[i].Tag.text : "";
        public string NameOf(int i) => i >= 0 && i < _rows.Count ? _rows[i].Name.text : "";

        static LookProfile Look => UiSkin.Look;

        public static SkillBookUI Ensure()
        {
            if (Instance != null) return Instance;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("SkillBookUI", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go.AddComponent<SkillBookUI>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; IsOpen = false; }

        SkillData[] Skills => _caster != null ? _caster.Skills : null;

        void Bind()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_caster == null && _player != null) _caster = _player.GetComponent<SkillCaster>();
        }

        public void Open()
        {
            Bind();
            if (_caster == null || _player == null || _player.State == null) return;
            Build();
            _panel.SetActive(true);
            IsOpen = true;
            _cursor = Mathf.Clamp(_cursor, 0, Mathf.Max(0, _rows.Count - 1));
            Redraw();
            Sfx.PlayUiOpen();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            LastCloseFrame = Time.frameCount;
            if (_panel != null) _panel.SetActive(false);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        void Update()
        {
            var L = Look;
            if (!L.SkillBookEnabled) { if (IsOpen) Close(); return; }
            if (Input.GetKeyDown(L.SkillBookKey))
            {
                if (IsOpen) Close();
                else if (!ShopUI.IsOpen && !InventoryUI.IsOpen && !PauseMenu.IsOpen && !CodexUI.IsOpen) Open();
            }
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            int n = _rows.Count;
            if (n > 0)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) MoveCursor(-1);
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) MoveCursor(1);
            }
            Redraw();   // live cooldowns and MP while open
        }

        public void MoveCursor(int d)
        {
            int n = _rows.Count;
            if (n == 0) return;
            _cursor = (_cursor + d + n) % n;
            Sfx.PlayUiClick();
            Redraw();
        }

        void Build()
        {
            var skills = Skills;
            int want = skills != null ? skills.Length : 0;
            if (_panel != null && _rows.Count == want) return;
            if (_panel != null) { Destroy(_panel); _rows.Clear(); }
            var L = Look;
            var size = L.SkillBookSize;
            var p = IconSlot.Rect("Panel", transform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            p.pivot = new Vector2(0.5f, 0.5f); p.anchoredPosition = Vector2.zero;
            _panel = p.gameObject;
            var bg = _panel.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.09f, 0.16f, 0.94f);
            UiSkin.Panel(bg);
            var tl = new Vector2(0f, 1f);
            _title = MakeText("Title", p, tl, new Vector2(28f, -18f), new Vector2(size.x - 56f, 36f), 24, TextAnchor.UpperLeft);

            float listW = size.x * 0.46f, rowH = Mathf.Max(30f, L.SkillBookRowHeight), icon = Mathf.Min(rowH - 6f, L.SkillBookRowIcon);
            for (int i = 0; i < want; i++)
            {
                var r = new Row();
                r.Root = IconSlot.Rect("Row" + i, p, tl, new Vector2(20f, -64f - i * rowH), new Vector2(listW, rowH - 4f));
                r.Back = r.Root.gameObject.AddComponent<Image>(); r.Back.raycastTarget = false;
                UiSkin.Highlight(r.Back, Color.clear);
                r.Icon = IconSlot.Create("Icon", r.Root, tl, new Vector2(4f, -(rowH - 4f - icon) * 0.5f), icon);
                r.Icon.CardCrop = true;
                r.Name = MakeText("Name", r.Root, tl, new Vector2(icon + 12f, -2f), new Vector2(listW - icon - 16f, rowH - 8f), 18, TextAnchor.MiddleLeft);
                r.Tag = MakeText("Tag", r.Root, tl, new Vector2(icon + 12f, -2f), new Vector2(listW - icon - 20f, rowH - 8f), 14, TextAnchor.MiddleRight);
                _rows.Add(r);
            }

            float dx = 20f + listW + 22f, dw = size.x - dx - 24f, di = L.SkillBookDetailIcon;
            _detailIcon = IconSlot.Create("DetailIcon", p, tl, new Vector2(dx, -66f), di);
            _detailIcon.CardCrop = true;
            _detailName = MakeText("DetailName", p, tl, new Vector2(dx + di + 14f, -66f), new Vector2(dw - di - 14f, di), 22, TextAnchor.MiddleLeft);
            _detailBody = MakeText("DetailBody", p, tl, new Vector2(dx, -76f - di), new Vector2(dw, size.y - 140f - di), 17, TextAnchor.UpperLeft);
            _footer = MakeText("Footer", p, tl, new Vector2(28f, -(size.y - 40f)), new Vector2(size.x - 56f, 28f), 15, TextAnchor.LowerLeft);
            _panel.SetActive(false);
        }

        public enum SkillState { Ready, Cooling, NoMana, Locked, OtherJob }

        public static SkillState StateOf(SkillData s, GameState st, float cooldown)
        {
            if (!SkillData.IsUnlocked(s, st.Level)) return SkillState.Locked;
            var job = st.CurrentJob;
            if (job != null && !job.AllowsSkill(s)) return SkillState.OtherJob;
            if (cooldown > 0f) return SkillState.Cooling;
            float mp = job != null ? job.GetEffectiveMPCost(s) : s.MPCost;
            return st.CurrentMP < mp ? SkillState.NoMana : SkillState.Ready;
        }

        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public void Redraw()
        {
            var skills = Skills;
            var st = _player != null ? _player.State : null;
            if (skills == null || st == null || _panel == null) return;
            var L = Look;
            var job = st.CurrentJob;
            if (_title != null)
                _title.text = $"<b>스킬</b>   <color=#FFD966>{(job != null ? job.DisplayName : "모험가")} · Lv.{st.Level} · MP {Mathf.RoundToInt(st.CurrentMP)}</color>";
            for (int i = 0; i < _rows.Count && i < skills.Length; i++)
            {
                var s = skills[i]; var r = _rows[i];
                float cd = _caster.CooldownRemaining(s);
                var state = StateOf(s, st, cd);
                bool usable = state == SkillState.Ready || state == SkillState.Cooling || state == SkillState.NoMana;
                r.Icon.Set(IconLibrary.Skill(s), s.EffectColor, usable ? Color.white : new Color(0.45f, 0.42f, 0.42f, 1f));
                r.Icon.SetShade(state == SkillState.Cooling ? Mathf.Clamp01(cd / Mathf.Max(0.01f, job != null ? job.GetEffectiveCooldown(s) : s.CooldownSeconds)) : 0f);
                r.Icon.TopLeft.text = s.Slot > 0 ? s.Slot.ToString() : "";
                r.Name.text = usable ? $"<b>{s.DisplayName}</b>" : $"<color=#B9A98F>{s.DisplayName}</color>";
                r.Tag.text = state switch
                {
                    SkillState.Ready => $"<color={Hex(L.SkillBookReady)}>사용 가능</color>",
                    SkillState.Cooling => $"<color=#FFD966>{cd:0.0}초</color>",
                    SkillState.NoMana => "<color=#78B4F0>마나 부족</color>",
                    SkillState.Locked => $"<color={Hex(L.SkillBookLocked)}>Lv.{s.RequiredLevel} 해금</color>",
                    _ => $"<color={Hex(L.SkillBookOtherJob)}>다른 직업</color>",
                };
                UiSkin.Highlight(r.Back, i == _cursor ? L.SkillBookSelected : Color.clear);
                if (!UiSkin.On) r.Back.color = i == _cursor ? L.SkillBookSelected : Color.clear;
            }
            if (_cursor >= 0 && _cursor < skills.Length)
            {
                var s = skills[_cursor];
                _detailIcon.Set(IconLibrary.Skill(s), s.EffectColor, Color.white);
                _detailName.text = $"<b>{s.DisplayName}</b>\n<size=15><color=#DCC4A2>{(s.Slot > 0 ? $"숫자키 {s.Slot}" : "")}</color></size>";
                _detailBody.text = UiSkin.WarmText(Describe(s, st, job));
            }
            if (_footer != null) _footer.text = UiSkin.WarmText($"<color=#9C96B4>↑↓ 선택 · {Look.SkillBookKey} / Esc 닫기</color>");
        }

        // Plain-language description of what the skill does, with the current job's multipliers applied.
        public static string Describe(SkillData s, GameState st, JobData job)
        {
            var sb = new StringBuilder();
            float pct = s.DamageMultiplier * (job != null ? job.GetDamageMultiplier(s) : 1f) * 100f;
            string dmg = $"공격력의 <color=#FFD966>{pct:0}%</color> 피해";
            switch (s.Kind)
            {
                case SkillKind.AoE: sb.Append($"주변 {s.Radius:0.#}m 안의 적 모두에게 {dmg}를 줍니다."); break;
                case SkillKind.Nova:
                    sb.Append($"주변 {s.Radius:0.#}m로 파동을 퍼뜨려 {dmg}를 줍니다.");
                    if (s.SlowFactor < 0.999f) sb.Append($" 맞은 적은 {s.Duration:0.#}초 동안 {Mathf.RoundToInt((1f - s.SlowFactor) * 100f)}% 느려집니다.");
                    break;
                case SkillKind.Single: sb.Append($"바로 앞의 적을 강하게 베어 {dmg}를 줍니다."); break;
                case SkillKind.Projectile: sb.Append($"앞으로 마법탄을 날려 처음 맞은 적에게 {dmg}를 줍니다."); break;
                case SkillKind.MultiProjectile: sb.Append($"마법탄 세 발을 부채꼴로 날려 각각 {dmg}를 줍니다."); break;
                case SkillKind.DashStrike: sb.Append($"{s.Range:0.#}m 안의 가장 가까운 적에게 돌진해 {dmg}를 줍니다. 근처에 적이 없으면 마나를 쓰지 않습니다."); break;
                case SkillKind.Heal:
                {
                    float heal = (s.HealBase + st.ComputeStats().Attack * 1.5f) * (job != null ? job.HealMultiplier : 1f);
                    sb.Append($"HP를 <color=#7CFF7C>{Mathf.RoundToInt(heal)}</color> 회복합니다.");
                    break;
                }
                case SkillKind.Shield:
                {
                    float amount = (s.HealBase + st.ComputeStats().Attack * 1.0f) * (job != null ? job.ShieldMultiplier : 1f);
                    sb.Append($"피해를 <color=#78B4F0>{Mathf.RoundToInt(amount)}</color>만큼 막아 주는 보호막을 {s.Duration:0}초 동안 두릅니다.");
                    break;
                }
            }
            sb.Append("\n\n");
            float mp = job != null ? job.GetEffectiveMPCost(s) : s.MPCost;
            float cd = job != null ? job.GetEffectiveCooldown(s) : s.CooldownSeconds;
            sb.Append($"마나 <color=#78B4F0>{Mathf.RoundToInt(mp)}</color>   ·   재사용 {cd:0.#}초\n");
            if (!SkillData.IsUnlocked(s, st.Level)) sb.Append($"<color=#FF7070>Lv.{s.RequiredLevel}에 배울 수 있습니다.</color>\n");
            else if (job != null && !job.AllowsSkill(s)) sb.Append($"<color=#BBA285>{job.DisplayName}은(는) 쓸 수 없는 스킬입니다. Tab으로 직업을 바꿔 보세요.</color>\n");
            return sb.ToString();
        }

        static Text MakeText(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var r = IconSlot.Rect(name, parent, anchor, pos, size);
            var t = IconSlot.Label("Text", r, fontSize, align, Vector2.zero, Vector2.one);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }
    }
}
