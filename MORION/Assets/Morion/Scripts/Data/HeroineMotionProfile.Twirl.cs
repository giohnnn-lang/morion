using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Blade twirl (HeroineMotion.Twirl): as she sighs at a fight's end, she spins her sword once in hand")]
        public bool TwirlEnabled = true;
        [Tooltip("Seconds into the sigh before the spin starts (she breathes in first).")]
        public float TwirlDelay = 0.2f;
        [Tooltip("Seconds the spin takes, slow start, fast middle, caught at the end.")]
        public float TwirlSeconds = 0.6f;
        [Tooltip("Whole turns of the blade around her grip.")]
        [Range(0.5f, 3f)] public float TwirlTurns = 1f;
        [Tooltip("Small overshoot past rest as she catches it, as a share of a turn, settled over the last part.")]
        [Range(0f, 0.1f)] public float TwirlCatchOvershoot = 0.03f;
        [Tooltip("Sparkles along the blade tip as the spin is caught (0 = none).")]
        public int TwirlGleamSparks = 6;
        [ColorUsage(true, true)] public Color TwirlGleamColor = new Color(1.6f, 1.5f, 1.2f, 1f);
    }
}
