using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Blade edge badge (EdgeBadge): a small round badge over the parry slot while her blade is frosted or keeps the fire")]
        public bool EdgeBadgeEnabled = true;
        [Tooltip("Size (px) and the gap above the parry slot (px).")]
        public float EdgeBadgeSize = 28f;
        public float EdgeBadgeGap = 6f;
        [Tooltip("Fill colours for the frost edge (PlayerController.FrostEdge) and the ember edge (PlayerController.EmberEdge), and the pop when one starts.")]
        public Color EdgeBadgeFrost = new Color(0.72f, 0.9f, 1f, 1f);
        public Color EdgeBadgeEmber = new Color(1f, 0.6f, 0.25f, 1f);
        public float EdgeBadgePop = 1.3f;
        [Tooltip("Caption under it for each.")]
        public string EdgeBadgeFrostCaption = "서리";
        public string EdgeBadgeEmberCaption = "불씨";
    }
}
