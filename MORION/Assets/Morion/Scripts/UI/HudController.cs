using UnityEngine;
using UnityEngine.UI;
using Morion.Player;

namespace Morion
{
    public class HudController : MonoBehaviour
    {
        public Text StatsText;
        public Text LogText;
        public Text HelpText;
        private string _lastLog = "";
        private float _logTimer;

        void Start()
        {
            UiSkin.Text(LogText); UiSkin.Text(HelpText);
            if (HelpText != null)
                HelpText.text = "WASD 이동 · Shift 달리기 · Space 회피 · Alt 점프 · 좌클릭/J 공격(길게 눌러 모아베기) · L 막기 · 숫자키 1-8 스킬 · Tab 직업전환 · I 인벤토리 · P 스킬 · C 도감 · E 상호작용 · R/F 포션\nF5 저장 · F9 불러오기 · 우클릭 드래그 카메라 · 휠 줌";
        }

        public void PushLog(string msg)
        {
            _lastLog = msg; _logTimer = 4f;
            if (LogText != null) LogText.text = msg;
        }

        public void Refresh(PlayerController player)
        {
            if (player == null || player.State == null) return;
            _logTimer -= Time.deltaTime;
            if (_logTimer <= 0f && LogText != null && LogText.text != "") LogText.text = "";
            if (StatsText == null) return;
            // plain fallback box: one stat group per line, never soft-wrapped mid-group ("가방 3" used to drop to its own line)
            if (StatsText.horizontalOverflow != HorizontalWrapMode.Overflow) StatsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var st = player.State;
            var s = st.ComputeStats();
            var body = player.GetComponent<Combat.Combatant>();
            float hp = body != null ? body.HP : st.CurrentHP;
            string eq = st.EquippedWeapon?.Data != null ? $"{st.EquippedWeapon.Data.DisplayName} Q{st.EquippedWeapon.Quality}" : "맨손";
            int worn = st.Equipped.Count;
            StatsText.text =
                $"Lv.{st.Level}  XP {st.XP}/{Morion.Core.LevelCurve.XPToNext(st.Level)}  직업 {st.CurrentJob?.DisplayName ?? "-"}\n" +
                $"HP {Mathf.RoundToInt(hp)}/{Mathf.RoundToInt(s.MaxHP)}  MP {Mathf.RoundToInt(st.CurrentMP)}/{Mathf.RoundToInt(s.MaxMP)}\n" +
                $"공격 {Mathf.RoundToInt(s.Attack)}  방어 {Mathf.RoundToInt(s.Defense)}  치명 {Mathf.RoundToInt(s.CritChance * 100)}%\n" +
                $"골드 {st.Gold}G   무기: {eq}\n" +
                $"장비 {worn}/{Morion.Systems.GameState.EquipSlots.Length} · 가방 {st.Inventory.Count}\n" +
                $"포션 빨강 {st.RedPotions} (R) · 파랑 {st.BluePotions} (F)";
            // warm status card in place of the text box (the text above stays current, just hidden)
            if (UiSkin.On && UiSkin.Look.HudSkinEnabled)
                HudPanel.Ensure(this)?.Show(player, hp, s.MaxHP, st.CurrentMP, s.MaxMP);
        }
    }
}
