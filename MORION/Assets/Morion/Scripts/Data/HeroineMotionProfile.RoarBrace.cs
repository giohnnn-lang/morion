using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Roar brace (HeroineMotion.RoarBrace): when the boss roars into its second wind near her, she braces against it")]
        public bool RoarBraceEnabled = true;
        [Tooltip("Only a roar this close (m) reaches her; the least time between two braces (s).")]
        public float RoarBraceRadius = 16f;
        public float RoarBraceCooldown = 3f;
        [Tooltip("How fast she sets herself (s) and how long she takes to ease out once the roar ends (s).")]
        public float RoarBraceIn = 0.15f;
        public float RoarBraceOut = 0.5f;
        [Tooltip("How far her chest leans back away from the roar (deg), her head tucks (deg) and turns aside (deg), and her shoulders hunch (deg).")]
        public float RoarBraceLeanDeg = 10f;
        public float RoarBraceTuckDeg = 8f;
        public float RoarBraceTurnDeg = 14f;
        public float RoarBraceShoulderDeg = 9f;
        [Tooltip("The shiver through her chest while it roars (deg) and how fast it is (Hz).")]
        public float RoarBraceShiverDeg = 2.5f;
        public float RoarBraceShiverHz = 14f;
    }
}
