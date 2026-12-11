using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Provoked: a hit wakes it up (MonsterAI)")]
        [Tooltip("For this long (s) after taking a hit, the creature chases her even past its usual sight range: " +
                 "a creature struck from afar (a skill, a bolt) comes for her instead of wandering on. 0 = off (old rule).")]
        [Range(0f, 20f)] public float ProvokeSeconds = 6f;
        [Tooltip("While provoked it chases out to SightRange x this.")]
        [Range(1f, 5f)] public float ProvokeRangeMul = 2.5f;
    }
}
