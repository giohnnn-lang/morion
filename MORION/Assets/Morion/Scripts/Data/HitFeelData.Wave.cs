using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Slash wave (SlashWave): a sword skill sends a glowing crescent flying forward at waist height, leaving a fading scar on the ground")]
        public bool WaveEnabled = true;
        [Tooltip("Crescent arc (deg), radius (m), band thickness (m) and height above the ground (m).")]
        public float WaveArc = 120f;
        public float WaveRadius = 1.1f;
        public float WaveThickness = 0.28f;
        public float WaveHeight = 0.8f;
        [Tooltip("It starts this far in front of her (m) and flies this far (m) in Fly game seconds, widening by Grow, then fades over Fade s.")]
        public float WaveStart = 0.5f;
        public float WaveDistance = 3.2f;
        public float WaveFly = 0.22f;
        public float WaveGrow = 0.45f;
        public float WaveFade = 0.14f;
        public float WaveBrightness = 1.6f;
        [Tooltip("Ground scar: width (m), how long it lingers (s) and its brightness.")]
        public float WaveScarWidth = 0.22f;
        public float WaveScarSeconds = 0.7f;
        public float WaveScarBrightness = 0.8f;
    }
}
