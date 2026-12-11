using UnityEngine;

namespace Morion.Data
{
    [CreateAssetMenu(menuName = "Morion/Quest", fileName = "Quest_")]
    public class QuestData : ScriptableObject
    {
        public string Id;
        public string Title;
        public string TargetMonsterId = "slime";
        public int RequiredKills = 3;
        public int RewardGold = 150;
        public string RewardItemId = "iron_longsword";
        public int RewardItemQuality = 95;

        [Header("Quest line")]
        [Tooltip("Id of the quest the same NPC offers after this one is turned in (empty = end of the line). Looked up in Resources/MorionQuests and Resources/Quests.")]
        public string NextQuestId = "";
        [Tooltip("Monster name shown in the quest tracker and log (e.g. 풀숲 여우).")]
        public string TargetName = "";
        [Tooltip("Count only kills made after accepting. Off = the first quest's old rule (slime kills since the game started).")]
        public bool CountFromAccept = false;

        [Header("NPC lines for this quest (empty = the NPC's own lines)")]
        public string[] BeforeLines;
        public string[] DuringLines;
        public string[] ReadyLines;
        public string[] DoneLines;
    }
}
