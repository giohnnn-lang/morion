using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Luck cheer (HeroineMotion.LuckCheer): her wooden sword's lucky blow lands and she is delighted")]
        public bool LuckCheerEnabled = true;
        [Tooltip("How long the cheer lasts (s).")]
        public float LuckCheerSeconds = 0.8f;
        [Tooltip("How far her head tips side to side (deg) and how many side-to-side swings it makes over the cheer.")]
        public float LuckCheerTiltDeg = 12f;
        public float LuckCheerWiggles = 2f;
        [Tooltip("How far her chest lifts back (deg).")]
        public float LuckCheerLeanDeg = 6f;
    }
}
