using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Bee duck (HeroineMotion.BeeDuck): a bee she startles zips off right by her and she ducks away from it")]
        public bool BeeDuckEnabled = true;
        [Tooltip("Only a bee this close to her (flat, m) and this high above her feet (m) makes her duck.")]
        public float BeeDuckRadius = 1.6f;
        public float BeeDuckMaxHeight = 2.2f;
        [Tooltip("Not while she is on guard more than this (0..1).")]
        public float BeeDuckMaxGuard = 0.5f;
        [Tooltip("How long the duck lasts (s), and the least time between two (s).")]
        public float BeeDuckSeconds = 0.6f;
        public float BeeDuckCooldown = 4f;
        [Tooltip("How far her head tilts away from the bee (deg), turns away from it (deg) and pulls back (deg).")]
        public float BeeDuckTiltDeg = 12f;
        public float BeeDuckTurnDeg = 18f;
        public float BeeDuckBackDeg = 6f;
        [Tooltip("How far the shoulder on the bee's side comes up (deg).")]
        public float BeeDuckShoulderDeg = 6f;
    }
}
