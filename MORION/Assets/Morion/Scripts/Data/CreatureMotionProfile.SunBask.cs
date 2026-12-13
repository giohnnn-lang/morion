using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Sun bask (MonsterBounce.SunBask): on a dry, bright day a creature that has stood still a while settles down to soak up the sun")]
        public bool SunBaskEnabled = true;
        [Tooltip("Seconds it must stand still with nothing going on before it settles.")]
        public float SunBaskAfter = 4f;
        [Tooltip("How fast it settles (weight per second); it rouses 4x faster.")]
        public float SunBaskRate = 0.5f;
        [Tooltip("How much it flattens (share of height), how far its top tips back toward the sky (deg).")]
        public float SunBaskFlat = 0.08f;
        public float SunBaskTipDeg = 7f;
        [Tooltip("A slow contented sway side to side: how far (deg) and how often (Hz).")]
        public float SunBaskSwayDeg = 3f;
        public float SunBaskSwayHz = 0.25f;
        [Tooltip("Rain this wet (WeatherSystem.Wet, 0..1) or wetter and it will not bask.")]
        public float SunBaskWetMax = 0.3f;
    }
}
