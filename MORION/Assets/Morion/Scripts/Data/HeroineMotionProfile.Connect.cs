using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Blade connects (HeroineMotion.Connect): her landed swing kicks back into her chest")]
        public bool ConnectEnabled = true;
        [Tooltip("A monster hurt this long (s) after a swing started, close to her, counts as her blade landing.")]
        public float ConnectWindow = 0.45f;
        [Tooltip("How close (m) the hurt monster must be.")]
        public float ConnectRange = 3.2f;
        [Tooltip("Peak chest tip back (deg) when a swing lands.")]
        public float ConnectDeg = 3.5f;
        public float ConnectCritMul = 1.4f;
        public float ConnectKillMul = 1.3f;
        public float ConnectFinisherMul = 1.3f;
        [Tooltip("Spring of the kick back (Hz, damping 0..1).")]
        public float ConnectHz = 5f;
        [Range(0.05f, 0.95f)] public float ConnectDamping = 0.5f;
        [Tooltip("Share of the tip on the lower spine (the rest on the upper spine).")]
        [Range(0f, 1f)] public float ConnectSpine1Share = 0.4f;
        [Tooltip("Share of the tip the head turns back, so her eyes stay on the target.")]
        [Range(0f, 1f)] public float ConnectHeadCounter = 0.6f;
    }
}
