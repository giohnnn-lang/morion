using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Whirlwind spin (PlayerController.WhirlSpin)")]
        [Tooltip("Casting the whirlwind spins her whole body round on the spot: one turn for the main hit and one more for each follow-up spin, fast at first and easing out to face where she faced before, leaning back a touch while she turns fastest. Her facing and aim do not change; only her body turns.")]
        public bool WhirlSpinEnabled = true;
        [Tooltip("Time for the main turn (s); each follow-up turn adds the follow-up gap. Higher ease = a faster start and a longer settle.")]
        public float WhirlSpinSeconds = 0.32f;
        [Range(1f, 4f)] public float WhirlSpinEase = 2.2f;
        [Tooltip("Turn direction: 1 = clockwise seen from above, -1 = counter-clockwise.")]
        public float WhirlSpinDirection = 1f;
        [Tooltip("How far she leans back while spinning (degrees, at the fastest).")]
        public float WhirlSpinLean = 6f;
    }
}
