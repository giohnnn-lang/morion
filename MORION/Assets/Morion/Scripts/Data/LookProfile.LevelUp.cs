using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Level up: a warm light column, ground rings, rising sparkles and a banner when she levels up")]
        public bool LevelUpFxEnabled = true;
        public Color LevelUpColor = new Color(1f, 0.82f, 0.42f, 1f);
        [Tooltip("Light column height and width (m) and how long the column and sparkles last (s).")]
        public float LevelUpBeamHeight = 5.5f;
        public float LevelUpBeamWidth = 1.6f;
        public float LevelUpSeconds = 1.4f;
        [Tooltip("Ground rings: how many, their radius (m) and the gap between them (s).")]
        public int LevelUpRings = 2;
        public float LevelUpRingRadius = 2.2f;
        public float LevelUpRingGap = 0.18f;
        public int LevelUpSparkles = 34;
        [Tooltip("Banner on screen: how long it shows (s), its pop-in scale, and its height from the top (px at 1080p).")]
        public float LevelUpBannerSeconds = 2.2f;
        public float LevelUpBannerPop = 1.6f;
        public float LevelUpBannerY = -170f;
    }
}
