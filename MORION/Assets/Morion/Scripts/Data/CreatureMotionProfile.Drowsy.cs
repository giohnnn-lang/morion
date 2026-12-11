using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Drowsy at night (MonsterBounce.Drowsy): a creature standing about at night breathes slow and deep and droops")]
        public bool DrowsyEnabled = true;
        [Tooltip("Breathing rate and depth at full night, as multiples of the day values.")]
        public float DrowsyBreathRateMul = 0.6f;
        public float DrowsyBreathAmpMul = 1.5f;
        [Tooltip("Body sag (share of height) and forward droop (deg) at full night.")]
        public float DrowsySag = 0.03f;
        public float DrowsyDroopDeg = 5f;
        [Tooltip("How fast it settles into or out of drowsiness (weight per second).")]
        public float DrowsyRate = 0.6f;
    }
}
