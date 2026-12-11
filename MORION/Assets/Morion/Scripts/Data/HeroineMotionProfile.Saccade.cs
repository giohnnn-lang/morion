using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Eye darts (HeroineMotion.Saccade): her eyes jump to a new spot now and then, quick, then hold")]
        public bool SaccadeEnabled = true;
        [Tooltip("Seconds her eyes hold a spot before the next dart, picked at random in this range.")]
        public float SaccadeHoldMin = 0.6f;
        public float SaccadeHoldMax = 2.2f;
        [Tooltip("Dart reach (deg) while nothing holds her attention: left/right and up/down.")]
        public float SaccadeYaw = 6f;
        public float SaccadePitch = 3f;
        [Tooltip("Dart reach (deg) while she looks at someone or something: small darts around it.")]
        public float SaccadeFixYaw = 1.5f;
        public float SaccadeFixPitch = 1f;
        [Tooltip("How fast the eyes jump (1/s, higher is snappier).")]
        public float SaccadeSpeed = 35f;
        [Tooltip("A dart at least this far (deg) may come with a blink (chance below), as eyes often do.")]
        public float SaccadeBlinkMinDeg = 4f;
        [Range(0f, 1f)] public float SaccadeBlinkChance = 0.35f;
    }
}
