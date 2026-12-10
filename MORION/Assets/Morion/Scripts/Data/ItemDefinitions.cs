using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    // Single source of truth for items. Editor ItemSetup mirrors these into SO assets under Resources/MorionItems;
    // runtime loads the assets (ItemCatalog) and only falls back to this when they are missing.
    public static class ItemDefinitions
    {
        public const string NoviceSwordId = "novice_sword";
        public const string NoviceShieldId = "novice_shield";

        public static ItemData[] CreateAll() => new[]
        {
            Make(NoviceSwordId, "견습생 목검", "모리온 마을 견습 기사들이 처음 받는 가벼운 목검.", ItemSlot.Weapon, Rarity.Common, 1, 5,
                new StatBlock { Attack = 6f, CritChance = 0.02f }, new Color(0.85f, 0.65f, 0.35f)),
            Make("iron_longsword", "강철 롱소드", "대장간에서 두 번 담금질한 튼튼한 롱소드.", ItemSlot.Weapon, Rarity.Fine, 2, 25,
                new StatBlock { Attack = 11f, CritChance = 0.03f }, new Color(0.78f, 0.82f, 0.9f)),
            Make("moonlit_blade", "달빛 검", "밤이 되면 칼날에 은은한 달빛이 맺힌다.", ItemSlot.Weapon, Rarity.Rare, 4, 80,
                new StatBlock { Attack = 17f, CritChance = 0.06f, AttackSpeed = 0.05f }, new Color(0.65f, 0.8f, 1f)),
            Make("star_staff", "별빛 지팡이", "별 조각을 박아 넣은 견습 마법사의 지팡이.", ItemSlot.Weapon, Rarity.Rare, 3, 60,
                new StatBlock { Attack = 8f, MaxMP = 30f, CritChance = 0.03f }, new Color(1f, 0.9f, 0.45f)),
            Make(NoviceShieldId, "나무 방패", "가볍지만 슬라임 정도는 막아 준다.", ItemSlot.Shield, Rarity.Common, 1, 5,
                new StatBlock { Defense = 3f }, new Color(0.7f, 0.5f, 0.3f)),
            Make("guardian_shield", "수호자의 방패", "마을 수호대의 문장이 새겨진 방패.", ItemSlot.Shield, Rarity.Rare, 3, 70,
                new StatBlock { Defense = 8f, MaxHP = 20f }, new Color(0.45f, 0.75f, 0.95f)),
            Make("leaf_circlet", "잎사귀 머리띠", "숲의 정령이 엮었다는 초록 머리띠.", ItemSlot.Head, Rarity.Fine, 1, 20,
                new StatBlock { MaxMP = 10f, CritChance = 0.02f }, new Color(0.55f, 0.85f, 0.45f)),
            Make("traveler_tunic", "여행자 튜닉", "먼 길을 걷는 여행자들이 즐겨 입는 튜닉.", ItemSlot.Torso, Rarity.Common, 1, 10,
                new StatBlock { MaxHP = 20f, Defense = 2f }, new Color(0.85f, 0.78f, 0.6f)),
            Make("slime_jelly_vest", "젤리 조끼", "슬라임 젤리를 굳혀 만든 말랑하고 질긴 조끼.", ItemSlot.Torso, Rarity.Fine, 3, 40,
                new StatBlock { MaxHP = 45f, Defense = 5f }, new Color(0.5f, 0.95f, 0.55f)),
            Make("kings_mantle", "슬라임왕의 망토", "슬라임왕이 두르던 왕관 빛 망토.", ItemSlot.Torso, Rarity.Epic, 5, 200,
                new StatBlock { MaxHP = 80f, Defense = 8f, Attack = 4f }, new Color(0.3f, 0.9f, 0.4f)),
            Make("fox_charm", "여우 부적", "장난꾸러기 여우의 꼬리털을 엮은 부적.", ItemSlot.Accessory, Rarity.Fine, 2, 30,
                new StatBlock { CritChance = 0.05f, MoveSpeed = 0.3f }, new Color(1f, 0.6f, 0.25f)),
            Make("mushroom_ring", "버섯 반지", "작은 버섯 포자가 자라는 신기한 반지.", ItemSlot.Accessory, Rarity.Fine, 2, 30,
                new StatBlock { MaxMP = 25f, MaxHP = 15f }, new Color(0.95f, 0.3f, 0.3f)),
        };

        static ItemData Make(string id, string name, string desc, ItemSlot slot, Rarity rarity, int level, int sell, StatBlock bonus, Color tint)
        {
            var d = ScriptableObject.CreateInstance<ItemData>();
            d.name = id; d.Id = id; d.DisplayName = name; d.Description = desc; d.Slot = slot; d.Rarity = rarity;
            d.RequiredLevel = level; d.SellPrice = sell; d.BaseBonus = bonus; d.Tint = tint;
            return d;
        }
    }
}
