using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Knockback skid dust by ground (Combatant)")]
        [Tooltip("Skid dust takes the ground's colour (soil = KnockDustColor) and a slide through pond water throws droplets instead.")]
        public bool KnockDustBySurface = true;
        public Color KnockDustStoneColor = new Color(0.76f, 0.76f, 0.78f, 1f);
        public Color KnockDustWoodColor = new Color(0.70f, 0.58f, 0.44f, 1f);
        [Tooltip("Share of the puffs kept on stone and wood (hard ground throws less dust).")]
        [Range(0f, 1f)] public float KnockDustHardShare = 0.5f;
        [Tooltip("Droplets per puff, and splash size, when the slide goes through pond water.")]
        public int KnockWaterDropletsPerPuff = 3;
        public float KnockWaterScale = 1.1f;
    }
}
