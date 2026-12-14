using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Hiccup (HeroineMotion.Hiccup): potions gulped back to back give her a short fit of hiccups")]
        public bool HiccupEnabled = true;
        [Tooltip("How many potions in a row (each within the window of the last, s) set her off. Never fewer than 2.")]
        public int HiccupDrinks = 3;
        public float HiccupWindow = 4f;
        [Tooltip("How many hiccups, when the first comes after the last drink (s, after the swig), and the time between them (s).")]
        public int HiccupCount = 3;
        public float HiccupDelay = 0.9f;
        public float HiccupGap = 0.7f;
        [Tooltip("Each jolt: how fast it pops (s) and how long it takes to ease off (s).")]
        public float HiccupAttack = 0.06f;
        public float HiccupDecay = 0.28f;
        [Tooltip("At the top of a jolt: chest popped back (deg), shoulders up (deg), head bobbed up (deg) and tilted to the side (deg, alternating).")]
        public float HiccupChestDeg = 5f;
        public float HiccupShoulderDeg = 7f;
        public float HiccupHeadDeg = 6f;
        public float HiccupTiltDeg = 5f;
    }
}
