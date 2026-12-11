using UnityEngine;

namespace Morion.Data
{
    // Tunables for HeroineMotion, the procedural bone layer on top of the heroine's Animator.
    // Asset: Resources/MorionMotion/Heroine.asset. Each motion feature adds its own fields in a
    // HeroineMotionProfile.<Feature>.cs partial file, so features can be cherry-picked one by one
    // (fields a feature does not have yet are simply ignored when the asset loads).
    [CreateAssetMenu(menuName = "Morion/Heroine Motion", fileName = "Heroine")]
    public partial class HeroineMotionProfile : ScriptableObject
    {
        [Header("Host")]
        [Tooltip("Master switch for the whole procedural layer (Animator output is left untouched when off).")]
        public bool Enabled = true;
        [Tooltip("Velocity smoothing (1/s) used by every feature (lean, look, breathing).")]
        public float VelocitySmoothing = 18f;
        [Tooltip("Acceleration smoothing (1/s).")]
        public float AccelSmoothing = 10f;
        [Tooltip("Turn-rate smoothing (1/s).")]
        public float TurnRateSmoothing = 14f;
        [Tooltip("Log which bones were found at startup ([MOTION] line).")]
        public bool LogBones = true;

        public static HeroineMotionProfile LoadOrDefault()
        {
            var p = Resources.Load<HeroineMotionProfile>("MorionMotion/Heroine");
            return p != null ? p : CreateInstance<HeroineMotionProfile>();
        }
    }
}
