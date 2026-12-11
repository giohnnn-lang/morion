using System.Collections.Generic;
using UnityEngine;

namespace Morion.Data
{
    [System.Serializable]
    public class RegionSpec
    {
        public string Name = "";
        public string Subtitle = "";
        [Tooltip("Scene object the region is centred on (by name), plus an offset; if it is missing, Center is used.")]
        public string Anchor = "";
        public Vector3 Offset;
        public Vector2 Center;
        public float Radius = 14f;
    }

    public partial class LookProfile
    {
        [Header("Region title: the place's name fades in at the top when the heroine walks into a new area")]
        public bool RegionsEnabled = true;
        [Tooltip("Checked in order; the first one she is inside wins. Outside all of them: the fallback name.")]
        public List<RegionSpec> Regions = new List<RegionSpec>
        {
            new RegionSpec { Name = "모리온 마을", Subtitle = "햇살이 머무는 작은 마을", Anchor = "Villager", Radius = 16f },
            new RegionSpec { Name = "이끼 동굴", Subtitle = "슬라임킹이 잠든 곳", Anchor = "DungeonZone", Radius = 13f },
        };
        public string RegionFallbackName = "푸른 초원";
        public string RegionFallbackSubtitle = "바람이 지나가는 들판";
        [Tooltip("She has to be this far past the edge to count as having left (m), and stay in a new area this long (s) before its title shows.")]
        public float RegionExitMargin = 3f;
        public float RegionSettle = 0.6f;
        [Tooltip("The same title is not shown again within this many seconds; the first title waits this long after the scene starts.")]
        public float RegionRepeatGap = 20f;
        public float RegionStartDelay = 1.2f;
        [Tooltip("Title: height from the top (px at 1080p), how long it stays (s), sizes, colours.")]
        public float RegionTitleY = -128f;
        public float RegionTitleSeconds = 3.2f;
        public int RegionTitleSize = 42;
        public int RegionSubtitleSize = 18;
        public Color RegionTitleColor = new Color(1f, 0.96f, 0.86f, 1f);
        public Color RegionSubtitleColor = new Color(0.98f, 0.9f, 0.74f, 1f);
        public Color RegionShadowColor = new Color(0.3f, 0.17f, 0.08f, 0.75f);
        public Color RegionLineColor = new Color(1f, 0.9f, 0.68f, 0.9f);
        [Tooltip("The thin lines either side of the title grow out to this length (px).")]
        public float RegionLineLength = 150f;
    }
}
