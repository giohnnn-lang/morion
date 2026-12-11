using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Idle stretch (HeroineMotion.Stretch): left standing a while out of a fight, she arches and stretches once")]
        public bool StretchEnabled = true;
        [Tooltip("Standing still this long (s) before the first stretch, and this long again between stretches.")]
        public float StretchDelay = 12f;
        public float StretchRepeat = 30f;
        [Tooltip("Length of one stretch (s).")]
        public float StretchSeconds = 2.4f;
        [Tooltip("Chest arched back, extra head tilt back and shoulder lift at the top of the stretch (deg).")]
        public float StretchChestDeg = 9f;
        public float StretchHeadDeg = 8f;
        public float StretchShoulderDeg = 10f;
        [Tooltip("When she moves, is hit or a fight starts, the stretch fades out this fast (weight per second).")]
        public float StretchCutRate = 6f;
        [Tooltip("No stretch while her ready stance is above this weight.")]
        public float StretchMaxGuard = 0.05f;
    }
}
