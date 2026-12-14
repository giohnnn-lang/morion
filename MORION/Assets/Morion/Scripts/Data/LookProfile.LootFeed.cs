using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Loot feed (UI LootFeed): each item she gets slides in as a small card on the right")]
        public bool LootFeedEnabled = true;
        [Tooltip("How long a card stays (s), its fade in / out (s), its slide in (s) and how far it slides (px).")]
        public float LootFeedSeconds = 4f;
        public float LootFeedFadeIn = 0.25f;
        public float LootFeedFadeOut = 0.5f;
        public float LootFeedSlideIn = 0.35f;
        public float LootFeedSlidePx = 70f;
        [Tooltip("Most cards at once (the oldest leave early), and how quickly older cards slide down to make room.")]
        public int LootFeedMax = 4;
        public float LootFeedShiftRate = 14f;
        [Tooltip("The same item with the same outcome within this many seconds of the newest card adds ×2 to it instead.")]
        public float LootFeedMergeWindow = 1.5f;
        [Tooltip("Card size (px), gap between cards (px from top to top), gap from the right edge (px) and where the stack's top sits (px from the middle, + up).")]
        public float LootFeedWidth = 300f;
        public float LootFeedHeight = 58f;
        public float LootFeedSpacing = 64f;
        public float LootFeedMargin = 28f;
        public float LootFeedTopY = 60f;
        [Tooltip("Icon size (px), name and line text sizes, and how much the name takes its rarity's colour (0 white .. 1 full).")]
        public float LootFeedIconSize = 46f;
        public int LootFeedNameSize = 19;
        public int LootFeedTagSize = 14;
        [Range(0f, 1f)] public float LootFeedNameTint = 0.7f;
        public Color LootFeedPanel = new Color(0.12f, 0.1f, 0.18f, 0.88f);
        [Tooltip("The line under the name for each outcome ({0} in the sold line is the gold it fetched), and its colour.")]
        public string LootFeedEquippedTag = "바로 장착";
        public string LootFeedBetterTag = "▲ 더 좋은 장비 (I키)";
        public string LootFeedStoredTag = "가방에 넣음";
        public string LootFeedSoldTag = "가방이 가득 차 판매 +{0}G";
        public string LootFeedPotionTag = "포션 +1";
        public Color LootFeedEquippedColor = new Color(0.62f, 0.85f, 1f, 1f);
        public Color LootFeedBetterColor = new Color(0.5f, 1f, 0.5f, 1f);
        public Color LootFeedStoredColor = new Color(0.82f, 0.8f, 0.86f, 1f);
        public Color LootFeedSoldColor = new Color(1f, 0.84f, 0.4f, 1f);
        public Color LootFeedPotionColor = new Color(1f, 0.72f, 0.8f, 1f);
    }
}
