using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Look at a packmate (MonsterAI.PalLook): resting, it sometimes turns to a packmate close by")]
        public bool PalLookEnabled = true;
        [Tooltip("Chance (0..1) that a look-around turns to the nearest calm packmate instead of a random way.")]
        [Range(0f, 1f)] public float PalLookChance = 0.35f;
        [Tooltip("A packmate farther than this (m) is not looked at.")]
        public float PalLookRange = 3.5f;
    }
}
