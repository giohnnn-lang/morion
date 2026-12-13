using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Fire arrows (SkillCaster.FireArrow): a multi-shot arrow that flies past a burning creature catches fire")]
        [Tooltip("An arrow of her multi-shot passing within FireArrowCatchRadius of a burning creature catches its flame: it turns to fire, and the next creature it strikes bursts into flame and starts burning.")]
        public bool FireArrowEnabled = true;
        public float FireArrowCatchRadius = 1.7f;
        [Tooltip("The burn it lights is as if from a hit of the larger of the arrow's own damage and this share of the burning creature's heat.")]
        [Range(0f, 2f)] public float FireArrowHeatShare = 0.6f;
        [Tooltip("Colour of the flaming arrow, sparks where it catches and where it strikes, and the word over the first creature it lights.")]
        [ColorUsage(true, true)] public Color FireArrowColor = new Color(1.9f, 0.85f, 0.25f, 1f);
        public int FireArrowCatchSparks = 6;
        public int FireArrowHitSparks = 10;
        public string FireArrowText = "불화살!";
    }
}
