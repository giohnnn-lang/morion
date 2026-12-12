using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Ultimate pose (HeroineMotion.UltPose): while her ultimate gathers she sinks and folds in over the power; when it blooms she arches back, chin up, and settles. Real time (the world is slowed meanwhile). Eyes are left alone")]
        public bool UltPoseEnabled = true;
        [Tooltip("Gather, at full: chest folds forward (deg), head bows (deg), hips sink (m), shoulders draw up (deg).")]
        public float UltFoldDeg = 12f;
        public float UltBowDeg = 9f;
        public float UltSink = 0.07f;
        public float UltShoulderDeg = 6f;
        [Tooltip("Bloom: chest arches back (deg) and chin lifts (deg) at the peak; length in real seconds and where it peaks (share).")]
        public float UltArchDeg = 16f;
        public float UltChinDeg = 12f;
        public float UltBloomSeconds = 0.7f;
        [Range(0.05f, 0.9f)] public float UltBloomPeakAt = 0.18f;
        [Tooltip("When the gather ends the fold lets go over this long (real s), so the release reads as a spring, not a jump.")]
        public float UltReleaseSeconds = 0.08f;
    }
}
