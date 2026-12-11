using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Sword arc: the slash sweeps in from its leading edge and the tail dissolves after it")]
        [Tooltip("Off = the old arc that appears whole and fades.")]
        public bool SlashSweepEnabled = true;
        [Tooltip("Whole life of the arc (s), and how long the leading edge takes to cross it.")]
        public float SlashLife = 0.24f;
        public float SlashReveal = 0.075f;
        [Tooltip("Finisher (third swing) lasts this much longer.")]
        public float SlashFinisherLife = 1.25f;
        [Tooltip("When the tail starts eating the arc (0..1 of the life after the reveal) and how soft the tail is (0..1 of the arc).")]
        [Range(0f, 1f)] public float SlashTailStart = 0.15f;
        [Range(0.05f, 1f)] public float SlashTailSoft = 0.55f;
        [Tooltip("Arc colours: normal swings and the finisher; the outer edge is lifted toward white by SlashEdgeWhite.")]
        public Color SlashColor = new Color(0.65f, 0.85f, 1f);
        public Color SlashFinisherColor = new Color(1f, 0.72f, 0.28f);
        [Range(0f, 1f)] public float SlashEdgeWhite = 0.7f;
        [Tooltip("Brightness of the whole arc (additive; above 1 catches the bloom).")]
        public float SlashBrightness = 1.15f;
        [Tooltip("Arc size: angle swept (deg) and outer radius (m), normal / finisher; band width (m).")]
        public float SlashSweep = 150f;
        public float SlashFinisherSweep = 250f;
        public float SlashOuter = 1.7f;
        public float SlashFinisherOuter = 2.1f;
        public float SlashWidth = 0.75f;
    }
}
