using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Wading (HeroineMotion.Wade): in pond water she leans into it with shoulders up; stepping out she shakes it off")]
        public bool WadeEnabled = true;
        [Tooltip("How fast the wading posture comes and goes (weight per second).")]
        public float WadeEaseRate = 4f;
        [Tooltip("Chest lean forward (deg) at WadeLeanSpeed or faster in the water.")]
        public float WadeLeanDeg = 4f;
        public float WadeLeanSpeed = 3f;
        [Tooltip("Shoulders raised for balance while in the water (deg).")]
        public float WadeShoulderDeg = 4f;
        [Tooltip("She shakes off only after this long in the water (s).")]
        public float WadeShakeMinSeconds = 1f;
        [Tooltip("The shake: length (s), side-to-side twist rate (Hz) and peak twist of the chest (deg).")]
        public float WadeShakeSeconds = 0.55f;
        public float WadeShakeHz = 7f;
        public float WadeShakeDeg = 7f;
        [Tooltip("A hop or fall longer than this (s) cuts the shake.")]
        public float WadeShakeAirCut = 0.2f;
    }
}
