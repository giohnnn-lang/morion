using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Arrow pierce (ArrowPierce): each multi-shot arrow that strikes a creature punches through it: a streak of light shoots on out of the far side along its flight, and a ring punches out around the entry point, facing the arrow")]
        public bool PierceEnabled = true;
        [Tooltip("Streak length past the hit (m) and width (m); the head runs out in PierceSeconds and the tail chases it; then a short fade (game s).")]
        public float PierceLength = 1.6f;
        public float PierceWidth = 0.09f;
        public float PierceSeconds = 0.14f;
        public float PierceFade = 0.1f;
        [Tooltip("Punch ring: widest radius (m) and its time (game s).")]
        public float PierceRing = 0.7f;
        public float PierceRingSeconds = 0.2f;
        [Tooltip("Brightness and sparks at the hit.")]
        public float PierceBrightness = 1.6f;
        public int PierceSparks = 5;
    }
}
