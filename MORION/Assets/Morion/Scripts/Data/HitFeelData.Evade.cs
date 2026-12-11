using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Dodge evade (Combatant.TryEvade, MonsterAI)")]
        [Tooltip("A monster's bite that lands while she is evading misses: this word pops over her instead of a number.")]
        public bool EvadeShowText = true;
        public string EvadeText = "DODGE";
        [Tooltip("Puffs of light around her on a dodged bite, and their colour.")]
        public int EvadeBurstPuffs = 6;
        public Color EvadeBurstColor = new Color(0.75f, 0.95f, 1f, 1f);
    }
}
