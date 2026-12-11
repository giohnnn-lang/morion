using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Speech bubbles: villagers' lines appear in a warm bubble over their heads, typed out, then fade")]
        public bool SpeechEnabled = true;
        [Tooltip("Typing speed (characters per second).")]
        public float SpeechCharsPerSec = 36f;
        [Tooltip("How long a finished line stays: a base time plus this much per character (s).")]
        public float SpeechHoldBase = 1.6f;
        public float SpeechHoldPerChar = 0.06f;
        public float SpeechFade = 0.25f;
        [Tooltip("Pop-in start scale and the bubble's widest width (px at 1080p).")]
        public float SpeechPop = 0.82f;
        public float SpeechMaxWidth = 440f;
        public int SpeechFontSize = 20;
        public int SpeechNameSize = 14;
        public Color SpeechBack = new Color(0.99f, 0.95f, 0.86f, 0.96f);
        public Color SpeechTextColor = new Color(0.3f, 0.18f, 0.11f, 1f);
        public Color SpeechNameBack = new Color(0.55f, 0.36f, 0.27f, 0.98f);
        public Color SpeechNameColor = new Color(1f, 0.93f, 0.78f, 1f);
        [Tooltip("Gap above the speaker's head (m), and the distance (m) past which her walking away hides the bubble.")]
        public float SpeechHeadGap = 0.35f;
        public float SpeechHideDistance = 9f;
    }
}
