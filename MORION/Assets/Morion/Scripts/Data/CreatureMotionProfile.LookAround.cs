using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Look around (MonsterAI.LookAround): resting between wander walks, it turns to look this way and that")]
        public bool LookAroundEnabled = true;
        [Tooltip("Seconds between looks, picked at random in this range.")]
        public float LookAroundEveryMin = 1.2f;
        public float LookAroundEveryMax = 2.8f;
        [Tooltip("How far each look turns (deg), picked at random in this range, left or right.")]
        public float LookAroundMinDeg = 30f;
        public float LookAroundMaxDeg = 80f;
    }
}
