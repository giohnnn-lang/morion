using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Quest moments: a ribbon banner on accept / goal reached / turn-in, and the quest tracker pops on each kill")]
        public bool QuestFxEnabled = true;
        [Tooltip("Banner: height from the top of the screen (px at 1080p; under the level-up banner), width, how long it stays (s).")]
        public float QuestBannerY = -300f;
        public float QuestBannerWidth = 560f;
        public float QuestBannerSeconds = 2.6f;
        [Tooltip("Banner slides down this far (px) as it comes in, and starts at this scale before springing to 1.")]
        public float QuestBannerDrop = 26f;
        public float QuestBannerPop = 1.18f;
        public float QuestBannerSpring = 230f;
        public float QuestBannerDamping = 17f;
        public int QuestBannerTitleSize = 34;
        public int QuestBannerLabelSize = 17;
        public Color QuestBannerBack = new Color(0.99f, 0.94f, 0.82f, 0.96f);
        public Color QuestBannerRim = new Color(0.72f, 0.5f, 0.3f, 1f);
        public Color QuestBannerTitle = new Color(0.36f, 0.2f, 0.11f, 1f);
        [Tooltip("Small label colour per moment: new quest, goal reached, quest complete.")]
        public Color QuestLabelNew = new Color(0.27f, 0.55f, 0.42f, 1f);
        public Color QuestLabelReady = new Color(0.85f, 0.52f, 0.12f, 1f);
        public Color QuestLabelDone = new Color(0.78f, 0.36f, 0.24f, 1f);
        public Color QuestRewardColor = new Color(0.55f, 0.36f, 0.16f, 1f);
        [Tooltip("Tracker (the quest line at the top right): pop scale on each counted kill, spring, and the colour flash.")]
        public float QuestTrackerPop = 1.22f;
        public float QuestTrackerSpring = 260f;
        public float QuestTrackerDamping = 15f;
        public Color QuestTrackerFlash = new Color(1f, 0.86f, 0.42f, 1f);
        public float QuestTrackerFlashTime = 0.6f;
        [Tooltip("While a quest waits to be turned in, the tracker glows gently between its colour and this one (pulses per second).")]
        public Color QuestTrackerReady = new Color(1f, 0.82f, 0.36f, 1f);
        public float QuestTrackerReadyPulse = 0.8f;
    }
}
