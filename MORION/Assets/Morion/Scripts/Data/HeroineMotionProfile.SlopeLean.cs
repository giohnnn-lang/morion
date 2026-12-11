using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Slope lean (HeroineMotion.SlopeLean): she leans into an uphill and sits back a little going downhill")]
        public bool SlopeLeanEnabled = true;
        [Tooltip("Share of the ground's grade (deg along the way she walks) her upper body leans.")]
        [Range(0f, 1f)] public float SlopeLeanShare = 0.35f;
        [Tooltip("Most she leans forward uphill / back downhill (deg).")]
        public float SlopeLeanMaxUp = 7f;
        public float SlopeLeanMaxDown = 4f;
        [Tooltip("Below this planar speed (m/s) she stands upright; the lean grows to full over the same speed again.")]
        public float SlopeLeanMinSpeed = 0.4f;
        [Tooltip("The grade is measured from where she was this long ago (s), so footstep bobs do not read as slopes.")]
        public float SlopeLeanSampleSeconds = 0.1f;
        [Tooltip("How fast the measured grade and the lean follow (1/s).")]
        public float SlopeLeanSmoothing = 3f;
        [Tooltip("Share of the lean the head takes back, so her gaze stays on the path (0..1).")]
        [Range(0f, 1f)] public float SlopeLeanHeadCounter = 0.5f;
    }
}
