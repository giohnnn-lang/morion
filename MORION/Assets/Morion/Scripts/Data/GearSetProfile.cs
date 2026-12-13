using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    // One gear set: the pieces that belong to it, and what wearing 2 or 3 of them adds.
    [System.Serializable]
    public class GearSet
    {
        public string Id;
        public string DisplayName;
        [Tooltip("ItemData.Id of each piece.")]
        public string[] Pieces;
        [Tooltip("Added while at least TwoCount pieces are worn (normally 2).")]
        public int TwoCount = 2;
        public StatBlock TwoBonus;
        [Tooltip("Added on top while at least FullCount pieces are worn (0: no second tier).")]
        public int FullCount = 3;
        public StatBlock FullBonus;
        public Color Color = new Color(0.6f, 1f, 0.7f);

        public GearSet() { }
        public GearSet(string id, string name, string[] pieces, StatBlock two, int fullCount, StatBlock full, Color color)
        {
            Id = id; DisplayName = name; Pieces = pieces; TwoBonus = two; FullCount = fullCount; FullBonus = full; Color = color;
        }
    }

    // GEAR_SETS: matching pieces worn together add a set bonus (Systems/GearSets). An asset at
    // Resources/MorionGear/GearSets overrides these defaults; without one the defaults below are used.
    [CreateAssetMenu(menuName = "Morion/Gear Sets", fileName = "GearSets")]
    public class GearSetProfile : ScriptableObject
    {
        public bool SetsEnabled = true;
        public GearSet[] Sets =
        {
            // the forest wanderer: a leaf circlet, a traveller's tunic and the fox charm, light on their feet
            new GearSet("forest_wanderer", "숲의 방랑자", new[] { "leaf_circlet", "traveler_tunic", "fox_charm" },
                new StatBlock { MoveSpeed = 0.3f }, 3, new StatBlock { CritChance = 0.04f, Attack = 3f }, new Color(0.55f, 0.9f, 0.45f)),
            // the village guard: the tempered longsword with the guard's crested shield
            new GearSet("village_guard", "마을 수호대", new[] { "iron_longsword", "guardian_shield" },
                new StatBlock { Defense = 4f, MaxHP = 25f }, 0, default, new Color(0.5f, 0.75f, 1f)),
            // the starlit apprentice: the star staff, the leaf circlet and the mushroom ring
            new GearSet("starlit_apprentice", "별빛 견습 마법사", new[] { "star_staff", "leaf_circlet", "mushroom_ring" },
                new StatBlock { MaxMP = 20f }, 3, new StatBlock { Attack = 4f, CritChance = 0.03f }, new Color(1f, 0.9f, 0.5f)),
        };
        [Tooltip("Inventory text colour for a tier that is not reached yet.")]
        public Color OffColor = new Color(0.62f, 0.62f, 0.62f);

        static GearSetProfile _cached;
        public static GearSetProfile Load()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<GearSetProfile>("MorionGear/GearSets");
            if (_cached == null) _cached = CreateInstance<GearSetProfile>();
            return _cached;
        }
    }
}
