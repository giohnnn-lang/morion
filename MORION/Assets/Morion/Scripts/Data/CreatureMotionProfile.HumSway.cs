using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Hum sway (MonsterBounce.HumSway): calm creatures close by bop along when she taps her toe and hums")]
        public bool HumSwayEnabled = true;
        [Tooltip("How near she must be (m), and how much of her tapping must be under way (0..1) before it joins in.")]
        public float HumSwayRadius = 6f;
        [Range(0f, 1f)] public float HumSwayMinWeight = 0.3f;
        [Tooltip("How fast it falls in and out of the beat (per s).")]
        public float HumSwayFadeRate = 2.5f;
        [Tooltip("On each of her taps: how far it rocks (deg, left and right on alternate taps), how high it bobs (m) and how much taller it stretches (share).")]
        public float HumSwayRollDeg = 9f;
        public float HumSwayBob = 0.05f;
        public float HumSwayStretch = 0.06f;
    }
}
