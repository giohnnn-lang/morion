using System;
using Morion.Core;
using Morion.Data;

namespace Morion.Systems
{
    public partial class GameState
    {
        public int Level = 1;
        public int XP;
        public int Gold = 50;
        public int RedPotions;
        public int BluePotions;
        public float CurrentHP = 100f;
        public float CurrentMP = 50f;

        public static StatBlock BaseStats => new StatBlock
        {
            MaxHP = 100f, MaxMP = 50f, Attack = 10f, Defense = 4f,
            CritChance = 0.05f, MoveSpeed = 5.5f, AttackSpeed = 1f
        };

        public const int InventoryCapacity = 24;
        public static readonly ItemSlot[] EquipSlots = { ItemSlot.Weapon, ItemSlot.Shield, ItemSlot.Head, ItemSlot.Torso, ItemSlot.Accessory };

        // Equipped items are NOT in Inventory; Inventory is the bag only.
        public readonly System.Collections.Generic.Dictionary<ItemSlot, ItemInstance> Equipped = new();
        public readonly System.Collections.Generic.List<ItemInstance> Inventory = new();
        public ItemInstance EquippedWeapon => GetEquipped(ItemSlot.Weapon);

        public ItemInstance GetEquipped(ItemSlot slot) => Equipped.TryGetValue(slot, out var i) ? i : null;

        public bool CanEquip(ItemInstance item, out string reason)
        {
            reason = null;
            if (item?.Data == null) { reason = "아이템 없음"; return false; }
            if (System.Array.IndexOf(EquipSlots, item.Data.Slot) < 0) { reason = "장착할 수 없는 부위"; return false; }
            if (Level < item.Data.RequiredLevel) { reason = $"Lv.{item.Data.RequiredLevel} 필요"; return false; }
            return true;
        }

        // Equip from anywhere (bag or new). The previously equipped item goes back to the bag.
        public bool Equip(ItemInstance item, out string reason)
        {
            if (!CanEquip(item, out reason)) return false;
            var slot = item.Data.Slot;
            var prev = GetEquipped(slot);
            Inventory.Remove(item);
            Equipped[slot] = item;
            if (prev != null) Inventory.Add(prev);
            ClampVitals();
            return true;
        }

        public bool Unequip(ItemSlot slot)
        {
            var cur = GetEquipped(slot);
            if (cur == null || Inventory.Count >= InventoryCapacity) return false;
            Equipped.Remove(slot);
            Inventory.Add(cur);
            ClampVitals();
            return true;
        }

        public enum PickupResult { Equipped, Stored, Better, Sold }

        // Loot/reward entry point: empty slot -> equip; otherwise store (flag if better); full bag -> auto-sell.
        public PickupResult Pickup(ItemInstance item)
        {
            var slot = item.Data.Slot;
            if (GetEquipped(slot) == null && CanEquip(item, out _)) { Equip(item, out _); return PickupResult.Equipped; }
            if (Inventory.Count >= InventoryCapacity) { Gold += item.SellValue; return PickupResult.Sold; }
            Inventory.Add(item);
            return IsUpgrade(item) ? PickupResult.Better : PickupResult.Stored;
        }

        public bool IsUpgrade(ItemInstance item)
        {
            var cur = GetEquipped(item.Data.Slot);
            return cur == null || ItemData.Score(item.Bonus) > ItemData.Score(cur.Bonus) + 0.01f;
        }

        // Shop purchase: pays the price, then follows the normal pickup rule (empty slot -> equipped).
        // Refused when gold is short or when the item would have to go to a full bag (no silent auto-sell).
        public bool Buy(ItemInstance item, int price, out PickupResult result, out string reason)
        {
            result = PickupResult.Stored; reason = null;
            if (item?.Data == null) { reason = "알 수 없는 상품"; return false; }
            if (Gold < price) { reason = $"골드 부족 ({Gold}/{price}G)"; return false; }
            bool autoEquip = GetEquipped(item.Data.Slot) == null && CanEquip(item, out _);
            if (!autoEquip && Inventory.Count >= InventoryCapacity) { reason = "가방이 가득 참"; return false; }
            Gold -= price;
            result = Pickup(item);
            return true;
        }

        public bool Sell(ItemInstance item)
        {
            if (item == null || !Inventory.Remove(item)) return false;
            Gold += item.SellValue;
            return true;
        }

        // Enhancement (GOAL 13): +0..+10, gold cost, success chance falls with level.
        // Failure never destroys or downgrades the item (gold is lost) — friendly-economy rule.
        public const int MaxEnhance = 10;

        public enum EnhanceOutcome { Success, Failed, Refused }

        public static int EnhanceCost(ItemInstance item)
        {
            if (item?.Data == null) return 0;
            return UnityEngine.Mathf.RoundToInt((30f + item.Enhance * 35f) * (1f + 0.4f * (int)item.Data.Rarity));
        }

        public static float EnhanceChance(int currentEnhance) => currentEnhance switch
        {
            <= 2 => 1f,
            3 => 0.85f,
            4 => 0.70f,
            5 => 0.55f,
            6 => 0.45f,
            7 => 0.35f,
            8 => 0.25f,
            9 => 0.18f,
            _ => 0f
        };

        public EnhanceOutcome TryEnhance(ItemInstance item, out string reason)
            => TryEnhance(item, new System.Random(), out reason);

        public EnhanceOutcome TryEnhance(ItemInstance item, System.Random rng, out string reason)
        {
            reason = null;
            if (item?.Data == null) { reason = "아이템 없음"; return EnhanceOutcome.Refused; }
            if (item.Enhance >= MaxEnhance) { reason = $"강화 최대 (+{MaxEnhance})"; return EnhanceOutcome.Refused; }
            int cost = EnhanceCost(item);
            if (Gold < cost) { reason = $"골드 부족 ({Gold}/{cost}G)"; return EnhanceOutcome.Refused; }
            Gold -= cost;
            if (rng.NextDouble() < EnhanceChance(item.Enhance))
            {
                item.Enhance++;
                return EnhanceOutcome.Success;
            }
            return EnhanceOutcome.Failed;
        }

        void ClampVitals()
        {
            var s = ComputeStats();
            CurrentHP = UnityEngine.Mathf.Min(CurrentHP, s.MaxHP);
            CurrentMP = UnityEngine.Mathf.Min(CurrentMP, s.MaxMP);
        }

        // Monster codex (GOAL 13): kills per monster species id, saved in v3.
        public readonly System.Collections.Generic.Dictionary<string, int> KillCounts = new();

        public void RecordKill(string monsterId)
        {
            if (string.IsNullOrEmpty(monsterId)) return;
            bool first = GetKills(monsterId) == 0;
            KillCounts[monsterId] = GetKills(monsterId) + 1;
            if (first) RaiseFirstKill(monsterId);   // GameState.FirstKill: a new codex entry (UI CodexNew)
        }

        public int GetKills(string monsterId)
            => monsterId != null && KillCounts.TryGetValue(monsterId, out var n) ? n : 0;

        public int TotalKills
        {
            get { int t = 0; foreach (var kv in KillCounts) t += kv.Value; return t; }
        }

        public JobData CurrentJob;
        public readonly System.Collections.Generic.List<string> UnlockedJobIds = new() { JobDefinitions.SwordfighterId, JobDefinitions.MageId, JobDefinitions.ArcherId };

        public void EnsureDefaultJob(JobData[] available = null)
        {
            if (CurrentJob != null) return;
            CurrentJob = JobDefinitions.FindById(available, JobDefinitions.SwordfighterId);
            if (CurrentJob == null) CurrentJob = JobDefinitions.CreateAll()[0];
        }

        public bool IsJobUnlocked(JobData job)
            => job != null && Level >= job.RequiredLevel && UnlockedJobIds.Contains(job.Id);

        public bool SwitchJob(JobData job)
        {
            if (!IsJobUnlocked(job)) return false;
            if (CurrentJob != null && CurrentJob.Id == job.Id) return false;

            StatBlock before = ComputeStats();
            float hpFrac = before.MaxHP > 0f ? UnityEngine.Mathf.Clamp01(CurrentHP / before.MaxHP) : 1f;
            float mpFrac = before.MaxMP > 0f ? UnityEngine.Mathf.Clamp01(CurrentMP / before.MaxMP) : 1f;

            CurrentJob = job;
            StatBlock after = ComputeStats();
            CurrentHP = after.MaxHP * hpFrac;
            CurrentMP = after.MaxMP * mpFrac;
            return true;
        }

        public StatBlock ComputeStats()
        {
            StatBlock s;
            if (CurrentJob != null)
            {
                s = CurrentJob.BaseStats;
                for (int i = 1; i < Level; i++) s += CurrentJob.GrowthPerLevel;
            }
            else
            {
                s = BaseStats;
                for (int i = 1; i < Level; i++) s += LevelCurve.GrowthPerLevel();
            }
            foreach (var kv in Equipped) if (kv.Value?.Data != null) s += kv.Value.Bonus;
            s += GearSets.BonusFor(this);   // GEAR_SETS: matching pieces worn together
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

        public SaveData ToSave(UnityEngine.Vector3 playerPos)
        {
            var ids = new string[Inventory.Count];
            var qs = new int[Inventory.Count];
            var es = new int[Inventory.Count];
            for (int i = 0; i < Inventory.Count; i++) { ids[i] = Inventory[i].Data.Id; qs[i] = Inventory[i].Quality; es[i] = Inventory[i].Enhance; }
            var eqIds = new System.Collections.Generic.List<string>();
            var eqQs = new System.Collections.Generic.List<int>();
            var eqEs = new System.Collections.Generic.List<int>();
            foreach (var slot in EquipSlots)
            {
                var e = GetEquipped(slot);
                if (e?.Data == null) continue;
                eqIds.Add(e.Data.Id); eqQs.Add(e.Quality); eqEs.Add(e.Enhance);
            }
            var killIds = new System.Collections.Generic.List<string>(KillCounts.Keys);
            var killNs = new int[killIds.Count];
            for (int i = 0; i < killIds.Count; i++) killNs[i] = KillCounts[killIds[i]];
            return new SaveData
            {
                Level = Level, XP = XP, Gold = Gold, RedPotions = RedPotions, BluePotions = BluePotions, HP = CurrentHP, CurrentMP = CurrentMP,
                JobId = CurrentJob?.Id ?? "",
                EquippedIds = eqIds.ToArray(), EquippedQualities = eqQs.ToArray(), EquippedEnhances = eqEs.ToArray(),
                InventoryItemIds = ids, InventoryItemQualities = qs, InventoryEnhances = es,
                KillMonsterIds = killIds.ToArray(), KillCounts = killNs,
                UnlockedAbilities = ExportAbilityIds(), ActiveElement = (int)Element, Crystals = Crystals, Keys = Keys,
                PlayerPosition = playerPos
            };
        }

        // Restores level/gold/items (vitals and job are applied by the caller). Unknown item ids are skipped.
        // v1 saves listed the equipped weapon inside the inventory as well, so it is removed from the bag once.
        public int ApplyItems(SaveData save, ItemCatalog catalog)
        {
            Level = UnityEngine.Mathf.Max(1, save.Level); XP = save.XP; Gold = save.Gold;
            RedPotions = UnityEngine.Mathf.Max(0, save.RedPotions); BluePotions = UnityEngine.Mathf.Max(0, save.BluePotions);
            ImportAbilityState(save);
            KillCounts.Clear();
            if (save.KillMonsterIds != null)
                for (int i = 0; i < save.KillMonsterIds.Length; i++)
                {
                    int n = save.KillCounts != null && i < save.KillCounts.Length ? save.KillCounts[i] : 0;
                    if (!string.IsNullOrEmpty(save.KillMonsterIds[i]) && n > 0) KillCounts[save.KillMonsterIds[i]] = n;
                }
            Equipped.Clear(); Inventory.Clear();
            int skipped = 0;
            if (save.InventoryItemIds != null)
                for (int i = 0; i < save.InventoryItemIds.Length; i++)
                {
                    int q = save.InventoryItemQualities != null && i < save.InventoryItemQualities.Length ? save.InventoryItemQualities[i] : 50;
                    var it = catalog.Create(save.InventoryItemIds[i], q);
                    if (it != null) { it.Enhance = EnhanceAt(save.InventoryEnhances, i); Inventory.Add(it); } else skipped++;
                }

            if (save.Version >= 2)
            {
                for (int i = 0; i < (save.EquippedIds?.Length ?? 0); i++)
                {
                    int q = save.EquippedQualities != null && i < save.EquippedQualities.Length ? save.EquippedQualities[i] : 50;
                    var it = catalog.Create(save.EquippedIds[i], q);
                    if (it != null) { it.Enhance = EnhanceAt(save.EquippedEnhances, i); Equipped[it.Data.Slot] = it; } else skipped++;
                }
            }
            else if (!string.IsNullOrEmpty(save.EquippedWeaponId))
            {
                var dup = Inventory.Find(x => x.Data.Id == save.EquippedWeaponId && x.Quality == save.EquippedWeaponQuality);
                if (dup != null) Inventory.Remove(dup);
                var w = catalog.Create(save.EquippedWeaponId, save.EquippedWeaponQuality);
                if (w != null) Equipped[w.Data.Slot] = w; else skipped++;
            }
            while (Inventory.Count > InventoryCapacity) Inventory.RemoveAt(Inventory.Count - 1);
            return skipped;
        }

        static int EnhanceAt(int[] enhances, int i)
            => enhances != null && i < enhances.Length ? UnityEngine.Mathf.Clamp(enhances[i], 0, MaxEnhance) : 0;
    }

    [Serializable]
    public class ItemInstance
    {
        public ItemData Data;
        public int Quality; // 0..100
        public int Enhance; // 0..GameState.MaxEnhance
        public ItemInstance(ItemData data, int quality, int enhance = 0) { Data = data; Quality = quality; Enhance = enhance; }
        // Enhancement scales every bonus by +12% per level (crit is re-clamped in ComputeStats).
        public static float BonusScale(int enhance) => 1f + 0.12f * UnityEngine.Mathf.Clamp(enhance, 0, GameState.MaxEnhance);
        public StatBlock Bonus => Data.BonusAtQuality(Quality) * BonusScale(Enhance);
        public int SellValue => UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(Data.SellPrice * (0.5f + Quality / 100f) * (1f + 0.15f * Enhance)));
    }
}
