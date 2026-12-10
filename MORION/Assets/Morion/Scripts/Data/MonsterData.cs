using UnityEngine;

namespace Morion.Data
{
    [CreateAssetMenu(menuName = "Morion/Monster", fileName = "Monster_")]
    public class MonsterData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public float MaxHP = 30f;
        public float Attack = 5f;
        public float Defense = 0f;
        public float MoveSpeed = 3f;
        public float AttackRange = 1.8f;
        public float SightRange = 10f;
        public int XPReward = 12;
        public int GoldReward = 5;
        public LootEntry[] Loot;
        [Tooltip("Seconds until the monster reappears at its home spot. 0 = never (bosses).")]
        public float RespawnSeconds = 0f;
        public Color DeathPuffColor = Color.white;
    }
}
