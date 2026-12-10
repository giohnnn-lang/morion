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
            float q = 0.75f + Mathf.Clamp01(quality01to100 / 100f) * 0.7f;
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
}
