using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    // NPC dialogue + kill quests. Talk via E near NPC (handled by GameLoop interact scan).
    // Quest line: when a quest is turned in and it names a NextQuestId, the same NPC offers that quest next
    // (slime -> fox -> mushroom -> boss). Each quest may bring its own lines; empty = the NPC's own lines.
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
        public string CurrentQuestId => Quest != null ? Quest.Id : "";
        public int Baseline => _baseline;
        public int QuestsCompleted { get; private set; }

        // Quest moments the HUD reacts to (accept banner, tracker pop on a kill, "goal reached", turn-in banner).
        // Completed fires before the line moves on, so giver.Quest is still the quest just turned in.
        public enum QuestNote { Accepted, Progress, Ready, Completed }
        public static event System.Action<QuestGiver, QuestNote> Noted;
        public int NotedProgress => _notedProgress;
        private int _notedProgress = -1;   // -1: not counting yet (not accepted, or just restored)

        void Note(QuestNote n)
        {
            try { Noted?.Invoke(this, n); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        internal void NoteForTest(QuestNote n) => Note(n);

        private enum QState { NotAccepted, Active, Ready, Done }
        private QState _state = QState.NotAccepted;
        private int _lineIndex, _baseline;
        private GameLoop _loop;
        private Transform _bob;
        private float _bobBaseY;
        private QuestData _first;

        void Awake() { _first = Quest; }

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

        GameState PlayerState()
        {
            if (_loop == null) return null;
            var pc = _loop.GetComponent<PlayerController>();
            return pc != null ? pc.State : null;
        }

        // Kills that count toward the current quest.
        public int Progress
        {
            get
            {
                if (Quest == null || _loop == null) return 0;
                var st = PlayerState();
                if (Quest.CountFromAccept) return st != null ? Mathf.Max(0, st.GetKills(Quest.TargetMonsterId) - _baseline) : 0;
                if (Quest.TargetMonsterId == "slime") return _loop.SlimeKills;          // first quest's original rule
                return st != null ? st.GetKills(Quest.TargetMonsterId) : 0;
            }
        }

        string TargetLabel => Quest != null && !string.IsNullOrEmpty(Quest.TargetName) ? Quest.TargetName + " " : "";

        void RefreshQuestText()
        {
            if (Quest == null) return;
            // auto-transition to Ready when kills reached
            if (_state == QState.Active && _loop != null)
            {
                int p = Mathf.Min(Progress, Quest.RequiredKills);
                if (_notedProgress < 0) _notedProgress = p;
                else if (p > _notedProgress) { _notedProgress = p; if (p < Quest.RequiredKills) Note(QuestNote.Progress); }
            }
            if (_state == QState.Active && _loop != null && Progress >= Quest.RequiredKills)
            {
                _state = QState.Ready; _lineIndex = 0;
                _loop.Log($"퀘스트 목표 달성! {NpcName}에게 보고하세요 (E)");
                Note(QuestNote.Ready);
            }
            if (QuestText == null) return;
            string t = _state switch
            {
                QState.NotAccepted => QuestsCompleted > 0 ? $"[새 퀘스트] {NpcName}에게 말을 걸어 보세요" : "",
                QState.Active => $"[퀘스트] {Quest.Title}  {TargetLabel}{Mathf.Min(Progress, Quest.RequiredKills)}/{Quest.RequiredKills}",
                QState.Ready => $"[퀘스트] {Quest.Title}  완료! 이장에게 보고하세요",
                _ => $"[퀘스트 완료] {Quest.Title}",
            };
            if (QuestText.text != t) QuestText.text = t;
        }

        string[] Lines(QState s)
        {
            string[] own = s switch
            {
                QState.NotAccepted => Quest != null ? Quest.BeforeLines : null,
                QState.Active => Quest != null ? Quest.DuringLines : null,
                QState.Ready => Quest != null ? Quest.ReadyLines : null,
                _ => Quest != null ? Quest.DoneLines : null,
            };
            if (own != null && own.Length > 0) return own;
            return s switch
            {
                QState.NotAccepted => BeforeLines,
                QState.Active => DuringLines,
                QState.Ready => ReadyLines,
                _ => DoneLines,
            };
        }

        public void Talk()
        {
            if (_loop == null || Quest == null) return;
            string[] lines = Lines(_state);
            if (lines == null || lines.Length == 0) return;
            if (_lineIndex >= lines.Length) _lineIndex = lines.Length - 1;
            _loop.Log($"【{NpcName}】 {lines[_lineIndex]}");
            Morion.SpeechBubble.Say(transform, NpcName, lines[_lineIndex]);
            _lineIndex++;
            if (_lineIndex >= lines.Length)
            {
                _lineIndex = 0;
                if (_state == QState.NotAccepted)
                {
                    _state = QState.Active;
                    var st = PlayerState();
                    _baseline = st != null ? st.GetKills(Quest.TargetMonsterId) : 0;
                    _loop.Log($"퀘스트 수락: {Quest.Title} ({TargetLabel}{Mathf.Min(Progress, Quest.RequiredKills)}/{Quest.RequiredKills})");
                    _notedProgress = Mathf.Min(Progress, Quest.RequiredKills);
                    Note(QuestNote.Accepted);
                }
                else if (_state == QState.Ready)
                {
                    _state = QState.Done;
                    QuestsCompleted++;
                    _loop.GrantQuestReward(Quest);
                    Note(QuestNote.Completed);
                    SayFarewell();
                    AdvanceLine();
                }
            }
            RefreshQuestText();
        }

        // Last thing said when a quest was turned in and the line moves on (self-test reads it).
        public string LastFarewell { get; private set; } = "";

        // Turned in and a next quest follows: say this quest's done lines (or the NPC's own, e.g. the slime
        // quest's "동굴 쪽 슬라임킹도 조심하세요!") before offering the next one, so they are not skipped.
        // At the end of the line nothing changes: the NPC stays Done and Talk() shows the done lines as before.
        void SayFarewell()
        {
            var next = QuestCatalog.Find(Quest.NextQuestId);
            if (next == null || next == Quest) return;
            string[] done = Lines(QState.Done);
            if (done == null) return;
            foreach (var line in done)
            {
                if (string.IsNullOrEmpty(line)) continue;
                _loop.Log($"【{NpcName}】 {line}");
                Morion.SpeechBubble.Say(transform, NpcName, line, queue: true);
                LastFarewell = line;
            }
        }

        // Turned in: move to the next quest of the line, if any.
        void AdvanceLine()
        {
            var next = QuestCatalog.Find(Quest.NextQuestId);
            if (next == null || next == Quest) return;
            Quest = next;
            _state = QState.NotAccepted;
            _lineIndex = 0;
            _baseline = 0;
            _notedProgress = -1;
            _loop.Log($"{NpcName}에게 새 부탁이 생겼어요: {next.Title} (E로 대화)");
        }

        // Save/load and self-tests: put the NPC on a given quest and state.
        public bool Restore(string questId, string state, int baseline)
        {
            var q = QuestCatalog.Find(questId);
            if (q == null || !System.Enum.TryParse(state, out QState s)) return false;
            Quest = q; _state = s; _baseline = baseline; _lineIndex = 0; _notedProgress = -1;
            // a saved later quest means earlier ones were turned in (keeps the "[새 퀘스트]" hint after loading)
            if (QuestsCompleted == 0 && q != _first) QuestsCompleted = 1;
            RefreshQuestText();
            return true;
        }
    }
}
