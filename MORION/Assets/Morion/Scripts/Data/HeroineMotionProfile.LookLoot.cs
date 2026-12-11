using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Look at loot (HeroineMotion.LookLoot): with no monster in range, her eyes go to a drop lying near her")]
        public bool LookLootEnabled = true;
        [Tooltip("A resting drop closer than this (m) is looked at (monsters come first, then drops, then townsfolk).")]
        public float LookLootRange = 5f;
    }
}
