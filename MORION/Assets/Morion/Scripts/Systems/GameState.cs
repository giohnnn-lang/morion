using System;
using Morion.Core;
using Morion.Data;

namespace Morion.Systems
{
    public class GameState
    {
        public int Level = 1;
        public int XP;
        public int Gold = 50;
        public float CurrentHP = 100f;
        public float CurrentMP = 50f;

        public static StatBlock BaseStats => new StatBlock
        {
            MaxHP = 100f, MaxMP = 50f, Attack = 10f, Defense = 4f,
            CritChance = 0.05f, MoveSpeed = 5.5f, AttackSpeed = 1f
        };

        public ItemInstance EquippedWeapon;
        public readonly System.Collections.Generic.List<ItemInstance> Inventory = new();

        public StatBlock ComputeStats()
        {
            StatBlock s = BaseStats;
            for (int i = 1; i < Level; i++) s += LevelCurve.GrowthPerLevel();
            if (EquippedWeapon?.Data != null) s += EquippedWeapon.Data.BonusAtQuality(EquippedWeapon.Quality);
            s.CritChance = UnityEngine.Mathf.Clamp01(s.CritChance);
            return s;
        }

        public bool GainXP(int amount, out int levelsGained)
        {
            levelsGained = 0;
            XP += amount;
            StatBlock before = ComputeStats();
            while (XP >= LevelCurve.XPToNext(Level))
            {
                XP -= LevelCurve.XPToNext(Level);
                Level++;
                levelsGained++;
            }
            if (levelsGained > 0)
            {
                StatBlock after = ComputeStats();
                CurrentHP += (after.MaxHP - before.MaxHP);
                CurrentMP += (after.MaxMP - before.MaxMP);
            }
            CurrentHP = UnityEngine.Mathf.Min(CurrentHP, ComputeStats().MaxHP);
            return levelsGained > 0;
        }

        public void EquipWeapon(ItemInstance item)
        {
            EquippedWeapon = item;
            if (!Inventory.Contains(item)) Inventory.Add(item);
        }

        public SaveData ToSave(UnityEngine.Vector3 playerPos)
        {
            var ids = new string[Inventory.Count];
            var qs = new int[Inventory.Count];
            for (int i = 0; i < Inventory.Count; i++) { ids[i] = Inventory[i].Data.Id; qs[i] = Inventory[i].Quality; }
            return new SaveData
            {
                Level = Level, XP = XP, Gold = Gold, HP = CurrentHP,
                EquippedWeaponId = EquippedWeapon?.Data?.Id ?? "",
                EquippedWeaponQuality = EquippedWeapon?.Quality ?? 0,
                InventoryItemIds = ids, InventoryItemQualities = qs,
                PlayerPosition = playerPos
            };
        }
    }

    [Serializable]
    public class ItemInstance
    {
        public ItemData Data;
        public int Quality; // 0..100
        public ItemInstance(ItemData data, int quality) { Data = data; Quality = quality; }
    }
}
