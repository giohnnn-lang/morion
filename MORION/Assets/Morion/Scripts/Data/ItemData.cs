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
        [TextArea] public string Description;
        public ItemSlot Slot;
        public Rarity Rarity;
        public int RequiredLevel = 1;
        public int SellPrice = 5;
        public StatBlock BaseBonus;
        public Color Tint = Color.white;
        public Texture2D Icon;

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

        // Single number used to compare two items of the same slot ("better" hint, sorting).
        public static float Score(StatBlock s) =>
            s.Attack * 3f + s.Defense * 2.5f + s.MaxHP * 0.4f + s.MaxMP * 0.3f
            + s.CritChance * 150f + s.MoveSpeed * 10f + s.AttackSpeed * 50f;

        public static string RarityName(Rarity r) => r switch
        {
            Rarity.Common => "일반", Rarity.Fine => "고급", Rarity.Rare => "희귀",
            Rarity.Epic => "영웅", Rarity.Legendary => "전설", _ => "고유"
        };

        public static string SlotName(ItemSlot s) => s switch
        {
            ItemSlot.Weapon => "무기", ItemSlot.Shield => "방패", ItemSlot.Head => "머리",
            ItemSlot.Torso => "몸", ItemSlot.Accessory => "장신구", _ => s.ToString()
        };
    }
}
