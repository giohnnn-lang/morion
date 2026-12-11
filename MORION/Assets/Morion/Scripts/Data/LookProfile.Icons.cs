using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Item icons")]
        [Tooltip("Show items as the item itself (cut out of its card art: Resources/MorionIcons/ItemsCut, made by MORION/Tools/icon_cutout.py) instead of the framed dark card. Off = the original card icons.")]
        public bool CutoutItemIcons = true;
    }
}
