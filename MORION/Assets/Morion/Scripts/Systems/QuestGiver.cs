using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion.Systems
{
    // NPC dialogue + simple kill quest. Talk via E near NPC (handled by GameLoop interact scan).
    public class QuestGiver : MonoBehaviour
    {
        public QuestData Quest;
        public string NpcName = "모리";
        public string[] BeforeLines;
        public string[] DuringLines;
        public string[] ReadyLines;
        public string[] DoneLines;
        public Text QuestText;

        public string QuestState => _state.ToString();

        private enum QState { NotAccepted, Active, Ready, Done }
        private QState _state = QState.NotAccepted;
        private int _lineIndex;
        private GameLoop _loop;
        private Transform _bob;
        private float _bobBaseY;

        void Start()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) _loop = player.GetComponent<GameLoop>();
            _bob = transform.Find("Visual/MorionVillager_HD_v1");
            if (_bob != null) _bobBaseY = _bob.localPosition.y;
            RefreshQuestText();
        }

        void Update()
        {
            RefreshQuestText();
            if (_bob != null) _bob.localPosition = new Vector3(_bob.localPosition.x, _bobBaseY + Mathf.Sin(Time.time * 1.6f) * 0.02f, _bob.localPosition.z);
        }

        void RefreshQuestText()
        {
            if (QuestText == null || Quest == null) return;
            string t = _state switch
            {
                QState.NotAccepted => "",
                QState.Active => $"[퀘스트] {Quest.Title}  {(_loop != null ? Mathf.Min(_loop.SlimeKills, Quest.RequiredKills) : 0)}/{Quest.RequiredKills}",
                QState.Ready => $"[퀘스트] {Quest.Title}  완료! 이장에게 보고하세요",
                _ => $"[퀘스트 완료] {Quest.Title}",
            };
            if (QuestText.text != t) QuestText.text = t;
            // auto-transition to Ready when kills reached
            if (_state == QState.Active && _loop != null && _loop.SlimeKills >= Quest.RequiredKills)
            {
                _state = QState.Ready; _lineIndex = 0;
                _loop.Log("퀘스트 목표 달성! 이장에게 보고하세요 (E)");
            }
        }

        public void Talk()
        {
            if (_loop == null) return;
            string[] lines = _state switch
            {
                QState.NotAccepted => BeforeLines,
                QState.Active => DuringLines,
                QState.Ready => ReadyLines,
                _ => DoneLines,
            };
            if (lines == null || lines.Length == 0) return;
            if (_lineIndex >= lines.Length) _lineIndex = lines.Length - 1;
            _loop.Log($"【{NpcName}】 {lines[_lineIndex]}");
            _lineIndex++;
            if (_lineIndex >= lines.Length)
            {
                _lineIndex = 0;
                if (_state == QState.NotAccepted)
                {
                    _state = QState.Active;
                    _loop.Log($"퀘스트 수락: {Quest.Title} (슬라임 {_loop.SlimeKills}/{Quest.RequiredKills})");
                }
                else if (_state == QState.Ready)
                {
                    _state = QState.Done;
                    _loop.GrantQuestReward(Quest);
                }
            }
            RefreshQuestText();
        }
    }
}
