using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("World drops: the item pops out, lands on the ground and waits for her")]
        [Tooltip("Size of the item on the ground (m).")]
        public float LootItemSize = 0.8f;
        [Tooltip("Pop-out arc: time in the air (s) and peak height (m).")]
        public float LootArcTime = 0.5f;
        public float LootArcHeight = 1.3f;
        [Tooltip("Random sideways scatter of where it lands (m).")]
        public float LootScatter = 0.35f;
        [Tooltip("Resting height above the ground (m) and its slow bob (m).")]
        public float LootRestHeight = 0.42f;
        public float LootBobHeight = 0.07f;
        [Tooltip("Gentle side-to-side tilt while resting (degrees).")]
        public float LootSwayDeg = 9f;
        [Tooltip("She draws it in from this close (m); otherwise it comes to her after LootMaxWait (s). The item is in the bag from the drop either way.")]
        public float LootMagnetRadius = 2.6f;
        public float LootMaxWait = 6f;
        [Tooltip("Flight into her (s).")]
        public float LootFlyTime = 0.4f;
        [Tooltip("Rarity glow on the ground: radius (m) and strength; a light beam only from this rarity up (0 Common .. 5 Unique).")]
        public float LootGlowRadius = 0.75f;
        public float LootGlowStrength = 1.2f;
        public int LootBeamMinRarity = 2;
        public float LootBeamHeight = 2.4f;
    }
}
