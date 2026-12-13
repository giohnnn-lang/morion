using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Gear set bonus switching on: a ring in the set colour, a circle of sparkles and a short banner over her")]
        public bool SetFxEnabled = true;
        public float SetFxRingSize = 1.5f;
        public int SetFxSparkles = 14;
        [Tooltip("Banner text; {0} is the set name. Two-piece bonus / full set.")]
        public string SetFxTextTwo = "{0} 2세트 효과";
        public string SetFxTextFull = "{0} 세트 완성!";
        [Tooltip("Banner height above her (fraction of her height) and its size.")]
        public float SetFxTextHeight = 1.25f;
        public float SetFxTextSize = 0.75f;
    }
}
