using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Elite break (MonsterAI.EliteBreak): elites have the boss's break gauge too, on a smaller scale")]
        [Tooltip("An elite's hits fill a break gauge like the boss's (Break*); full, it reels groggy and takes extra damage.")]
        public bool EliteBreakEnabled = true;
        [Tooltip("How fast an elite's gauge fills against the boss's rule (0.7 = 70%), and its groggy time as a share of BreakSeconds.")]
        public float EliteBreakFillMul = 0.7f;
        public float EliteBreakSecondsMul = 0.65f;
        [Tooltip("Size of its break: camera shake, sparks and ring, as a share of the boss's.")]
        [Range(0f, 1f)] public float EliteBreakFxMul = 0.5f;
    }
}
