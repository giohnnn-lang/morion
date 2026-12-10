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
    }
}
