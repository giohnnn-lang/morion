using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    public enum ItemSlot { Weapon, Shield, Head, Hair, Face, Torso, Legs, Gloves, Shoes, Cape, Accessory }
    public enum Rarity { Common, Fine, Rare, Epic, Legendary, Unique }

    [CreateAssetMenu(menuName = "Morion/Item", fileName = "Item_")]
    public class ItemData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public ItemSlot Slot;
        public Rarity Rarity;
        public StatBlock BaseBonus;
        public Color Tint = Color.white;

        public StatBlock BonusAtQuality(int quality01to100)
        {
            float q = 0.75f + Mathf.Clamp01(quality01to100 / 100f) * 0.7f; // 0.75 .. 1.45
            return new StatBlock
            {
                MaxHP = BaseBonus.MaxHP * q,
                MaxMP = BaseBonus.MaxMP * q,
                Attack = BaseBonus.Attack * q,
                Defense = BaseBonus.Defense * q,
                CritChance = BaseBonus.CritChance * q,
                MoveSpeed = BaseBonus.MoveSpeed * q,
                AttackSpeed = BaseBonus.AttackSpeed * q
            };
        }
    }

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
    }

    [CreateAssetMenu(menuName = "Morion/Skill", fileName = "Skill_")]
    public class SkillData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public float DamageMultiplier = 1.8f;
        public float CooldownSeconds = 6f;
        public float MPCost = 10f;
        public float Radius = 3.5f;
    }
}
