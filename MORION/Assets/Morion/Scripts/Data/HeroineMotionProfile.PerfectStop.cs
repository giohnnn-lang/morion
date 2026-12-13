using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Perfect stop (PlayerController.PerfectStop): a perfect charged release that connects freezes the moment")]
        public bool PerfectStopEnabled = true;
        [Tooltip("Hit-stop (real seconds), longer than an ordinary hit's.")]
        public float PerfectStopSeconds = 0.14f;
        [Tooltip("Camera jolt forward along the blow (m).")]
        public float PerfectStopKick = 0.16f;
        [Tooltip("Word that rises over her, and how high it starts (m).")]
        public string PerfectStopText = "완벽!";
        public float PerfectStopTextHeight = 2.3f;
    }
}
