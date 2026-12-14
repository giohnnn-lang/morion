using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Scratch (MonsterBounce.Scratch): left standing idle, it now and then tips to one side for a quick, jiggly scratch")]
        public bool ScratchEnabled = true;
        [Tooltip("Seconds of standing idle before the first scratch can come, and the usual gap between scratches after that (s; each gap varies 0.6-1.4x).")]
        public float ScratchAfter = 3.5f;
        public float ScratchEvery = 8f;
        [Tooltip("How long a scratch lasts (s).")]
        public float ScratchSeconds = 0.9f;
        [Tooltip("How far it tips to the side (deg), how hard the scratching jiggles it (deg) and how fast (Hz).")]
        public float ScratchTiltDeg = 15f;
        public float ScratchJiggleDeg = 4f;
        public float ScratchHz = 11f;
        [Tooltip("How much it squishes in time with the jiggle (share of its height).")]
        public float ScratchSquish = 0.04f;
    }
}
