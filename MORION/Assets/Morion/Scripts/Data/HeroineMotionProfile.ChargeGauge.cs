using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge gauge (PlayerController.ChargeGauge): a ring of light at her feet that fills as she winds up the charged slash")]
        public bool ChargeGaugeEnabled = true;
        [Tooltip("Ring: outer radius (m), width (m) and the gap between its segments (share of a segment).")]
        public float ChargeGaugeRadius = 0.85f;
        public float ChargeGaugeWidth = 0.07f;
        [Range(0f, 0.9f)] public float ChargeGaugeGap = 0.25f;
        [Tooltip("Brightness of the lit part and of the faint track (times ChargeColor).")]
        public float ChargeGaugeBright = 1.6f;
        public float ChargeGaugeTrack = 0.18f;
        [Tooltip("When full: the pop (extra size share) and how long it settles (s); then it breathes between this low share and full, at this rate (Hz).")]
        public float ChargeGaugePop = 0.25f;
        public float ChargeGaugePopSeconds = 0.25f;
        [Range(0f, 1f)] public float ChargeGaugeBreathLow = 0.55f;
        public float ChargeGaugeBreathHz = 2.2f;
        [Tooltip("How fast it fades out after she lets go (alpha per second).")]
        public float ChargeGaugeFadeRate = 4f;
    }
}
