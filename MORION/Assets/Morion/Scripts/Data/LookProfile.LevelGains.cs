using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Level-up gains (LevelUpFx.Gains): under the LEVEL UP banner, what she gained comes in one stat at a time")]
        public bool LevelUpGainsEnabled = true;
        [Tooltip("Names shown for HP, MP, attack, defence and critical chance, comma separated, in that order.")]
        public string LevelUpGainLabels = "체력,마나,공격,방어,치명";
        [Tooltip("At most this many stats are listed (the biggest come first in the fixed order above).")]
        public int LevelUpGainMax = 4;
        [Tooltip("Wait after the banner pops before the first stat (s), and the gap between stats (s).")]
        public float LevelUpGainsDelay = 0.35f;
        public float LevelUpGainsStagger = 0.14f;
        [Tooltip("Each new stat pops in from this scale and settles over this many seconds.")]
        public float LevelUpGainPop = 1.25f;
        public float LevelUpGainPopSeconds = 0.18f;
        [Tooltip("Line under the level: font size, height below the banner centre (px at 1080p), name and number colours.")]
        public int LevelUpGainsFontSize = 21;
        public float LevelUpGainsY = -66f;
        public Color LevelUpGainNameColor = new Color(1f, 0.95f, 0.86f, 1f);
        public Color LevelUpGainValueColor = new Color(0.62f, 1f, 0.55f, 1f);
        [Tooltip("Values below this are shown with one decimal; at or above it they are rounded.")]
        public float LevelUpGainWholeFrom = 1f;
    }
}
