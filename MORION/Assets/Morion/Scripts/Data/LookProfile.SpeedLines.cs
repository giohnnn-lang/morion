using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Speed lines (UI SpeedLines): storybook focus lines rush in from the screen edge at the big moments")]
        public bool SpeedLinesEnabled = true;
        [Tooltip("When: while her ultimate gathers (they close in as it builds), the moment it is let go, a critical blow that finishes a creature, and the boss's fall.")]
        public bool SpeedOnUltGather = true;
        public bool SpeedOnUltRelease = true;
        public bool SpeedOnCritKill = true;
        public bool SpeedOnBossKill = true;
        [Tooltip("How many lines go round the edge, and how much each strays from its even place (share of the gap).")]
        public int SpeedLineCount = 64;
        [Range(0f, 1f)] public float SpeedLineJitter = 0.8f;
        [Tooltip("How far in the tips reach, as a share of the way from the middle to the edge: relaxed (faint) and tight (full strength), each line picking within the spread.")]
        [Range(0.2f, 1.2f)] public float SpeedInnerRelaxed = 0.95f;
        [Range(0.2f, 1.2f)] public float SpeedInnerTight = 0.6f;
        [Range(0f, 0.5f)] public float SpeedInnerSpread = 0.18f;
        [Tooltip("Line width at the edge (px at 1080p), thinnest share, and how often the lines are dealt out afresh (per s, the flicker).")]
        public float SpeedLineWidth = 14f;
        [Range(0.1f, 1f)] public float SpeedLineThinShare = 0.35f;
        public float SpeedFlickerHz = 18f;
        [Tooltip("Strength while the ultimate gathers at its fullest (0..1), and of each burst.")]
        [Range(0f, 1f)] public float SpeedGatherMax = 0.75f;
        [Range(0f, 1f)] public float SpeedReleaseStrength = 1f;
        [Range(0f, 1f)] public float SpeedCritKillStrength = 0.55f;
        [Range(0f, 1f)] public float SpeedBossKillStrength = 1f;
        [Tooltip("A burst's shape (real seconds): rush in, hold, fade out.")]
        public float SpeedBurstIn = 0.05f;
        public float SpeedBurstHold = 0.12f;
        public float SpeedBurstOut = 0.4f;
        public float SpeedBossBurstOut = 0.9f;
        [Tooltip("Colours: the lines (alpha = their most), and the warm tint the ultimate's lines take.")]
        public Color SpeedLineColor = new Color(1f, 0.98f, 0.92f, 0.55f);
        public Color SpeedUltTint = new Color(1f, 0.86f, 0.55f, 0.65f);
    }
}
