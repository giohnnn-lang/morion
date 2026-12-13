using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Elite trait looks: each trait shows in how the elite moves and takes hits (MonsterAI.AffixFx)")]
        [Tooltip("Swift elites trail thin wind streaks while they run; ironhide elites shed stone chips when struck; a vampiric bite draws red motes from her into it.")]
        public bool AffixFxEnabled = true;
        [Tooltip("Swift: faster than this (m/s) it trails streaks, this many per second, each living this long (s), this big (m), thrown back at this speed (m/s) behind it.")]
        public float SwiftStreakMinSpeed = 2.2f;
        public float SwiftStreakRate = 24f;
        public float SwiftStreakLife = 0.28f;
        public float SwiftStreakSize = 0.09f;
        public float SwiftStreakBack = 2.6f;
        [Tooltip("Ironhide: stone chips knocked off per hit, their colour, speed (m/s), life (s) and size (m).")]
        public int StoneChips = 7;
        public Color StoneChipColor = new Color(0.58f, 0.55f, 0.5f, 1f);
        public float StoneChipSpeed = 3.2f;
        public float StoneChipLife = 0.55f;
        public float StoneChipSize = 0.07f;
        [Tooltip("Vampiric: motes drawn from her into it per bite that heals, how long they take to arrive (s), and their size (m). Colour is the trait colour.")]
        public int VampDrainMotes = 9;
        public float VampDrainLife = 0.45f;
        public float VampDrainSize = 0.1f;
    }
}
