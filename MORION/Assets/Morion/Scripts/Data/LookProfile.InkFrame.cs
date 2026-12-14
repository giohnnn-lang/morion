using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ink frame (UI InkFrame): at the biggest blows the screen flashes for a blink to a storybook impact panel, a paper wash with an ink burst around the hit")]
        public bool InkFrameEnabled = true;
        [Tooltip("Which moments: her ultimate let go, a critical blow that finishes a creature, the boss's fall.")]
        public bool InkOnUltRelease = true;
        public bool InkOnCritKill = false;
        public bool InkOnBossKill = true;
        [Tooltip("Strength of each (0..1, scales the whole panel).")]
        [Range(0f, 1f)] public float InkReleaseStrength = 1f;
        [Range(0f, 1f)] public float InkCritKillStrength = 0.6f;
        [Range(0f, 1f)] public float InkBossKillStrength = 1f;
        [Tooltip("Real seconds the panel holds, then fades out over; and the least time between two panels (s), so it never strobes.")]
        public float InkHold = 0.07f;
        public float InkOut = 0.12f;
        public float InkMinGap = 1f;
        [Tooltip("The paper wash over the whole screen, and the ink of the burst.")]
        public Color InkWash = new Color(1f, 0.95f, 0.84f, 0.5f);
        public Color InkColor = new Color(0.2f, 0.12f, 0.1f, 0.85f);
        [Tooltip("The burst: how many ink spikes, how far out they start (px at 1080p) and how long they run (px, the longest; each a share of it).")]
        public int InkSpikes = 22;
        public float InkSpikeStart = 90f;
        public float InkSpikeLength = 520f;
        public float InkSpikeWidth = 34f;
        [Tooltip("A bright disc at the hit (px radius) in this colour.")]
        public float InkCoreRadius = 70f;
        public Color InkCoreColor = new Color(1f, 1f, 0.97f, 0.95f);
    }
}
