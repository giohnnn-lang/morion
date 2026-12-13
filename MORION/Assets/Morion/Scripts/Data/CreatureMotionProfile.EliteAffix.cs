using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Elite traits (MonsterAI.EliteAffix): each elite also carries one trait, shown in its name and aura colour")]
        public bool AffixEnabled = true;
        [Tooltip("Swift: name, aura colour, move speed and bite-wait multipliers.")]
        public string SwiftName = "질풍";
        public Color SwiftColor = new Color(0.5f, 0.95f, 1f, 1f);
        public float SwiftSpeedMul = 1.35f;
        public float SwiftAttackCdMul = 0.75f;
        [Tooltip("Ironhide: name, aura colour, extra defence and how much of a hit's knockback it still takes.")]
        public string StoneName = "강철";
        public Color StoneColor = new Color(0.78f, 0.74f, 0.7f, 1f);
        public float StoneDefenseAdd = 2f;
        [Range(0f, 1f)] public float StoneKnockMul = 0.3f;
        [Tooltip("Vampiric: name, aura colour, the share of its bite's damage it heals, and the heal sparks.")]
        public string VampName = "흡혈";
        public Color VampColor = new Color(1f, 0.32f, 0.42f, 1f);
        [Range(0f, 2f)] public float VampHealShare = 0.6f;
        public int VampSparks = 6;
    }
}
