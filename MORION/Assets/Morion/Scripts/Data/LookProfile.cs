using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Morion.Data
{
    // Tunables for LookDirector (runtime colour grade on top of the authored Art/PostProfile).
    // Asset: Resources/MorionFeel/Look. Missing asset = these defaults. All grade values are OFFSETS on the
    // authored profile's own values, so retuning PostProfile in the Editor still works as before.
    [CreateAssetMenu(menuName = "Morion/Look Profile", fileName = "Look")]
    public partial class LookProfile : ScriptableObject
    {
        [Header("Tone mapping (added at runtime only if the profile has none)")]
        public bool AddTonemapping = true;
        [Tooltip("Neutral keeps hues and only rolls off blown highlights (bloom, sun, sparks). ACES is moodier.")]
        public TonemappingMode Tonemap = TonemappingMode.Neutral;

        [Header("Time-of-day grade (follows DayNightCycle)")]
        public bool TimeGradeEnabled = true;
        [Tooltip("White balance temperature offset at dawn/dusk (+ = warmer, golden hour).")]
        public float DuskTemperature = 14f;
        [Tooltip("White balance temperature offset at night (- = cooler, moonlight).")]
        public float NightTemperature = -22f;
        public float DuskSaturation = 8f;
        public float NightSaturation = -18f;
        [Tooltip("Post exposure offsets (EV). The sun light already dims at night, keep these small.")]
        public float DuskExposure = 0.05f;
        public float NightExposure = -0.25f;
        [Tooltip("Bloom intensity offsets: torches, lantern and fireflies glow more after dark.")]
        public float DuskBloom = 0.1f;
        public float NightBloom = 0.35f;
        public float NightVignette = 0.15f;
        [Tooltip("How fast the grade follows the clock (1/s). Higher = snappier.")]
        public float GradeSmoothing = 2f;

        public static LookProfile LoadOrDefault()
        {
            var p = Resources.Load<LookProfile>("MorionFeel/Look");
            return p != null ? p : CreateInstance<LookProfile>();
        }
    }
}
