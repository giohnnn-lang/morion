using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Rain slip (HeroineMotion.RainSlip): stopping short from a run on rain-soaked ground, she slips and catches her balance")]
        public bool RainSlipEnabled = true;
        [Tooltip("Only when the rain has made things at least this wet (0..1).")]
        [Range(0f, 1f)] public float RainSlipWetFrom = 0.5f;
        [Tooltip("A run: at least RunSpeed (m/s) for at least MinRun seconds. A stop: down to StopSpeed (m/s) within Window seconds of the run.")]
        public float RainSlipRunSpeed = 3.4f;
        public float RainSlipMinRun = 0.6f;
        public float RainSlipStopSpeed = 0.5f;
        public float RainSlipWindow = 0.45f;
        [Tooltip("How long the slip lasts (s), and the least time between two (s).")]
        public float RainSlipSeconds = 0.7f;
        public float RainSlipCooldown = 3f;
        [Tooltip("Her upper body tips back (deg) and wobbles side to side (deg, how many swings); the head steadies against it (share of the wobble).")]
        public float RainSlipBackDeg = 8f;
        public float RainSlipWobbleDeg = 9f;
        public float RainSlipWobbles = 2f;
        public float RainSlipHeadSteady = 0.6f;
        [Tooltip("Both shoulders come up as she catches her balance (deg).")]
        public float RainSlipShoulderDeg = 8f;
        [Tooltip("Droplets thrown up at her feet, and their colour.")]
        public int RainSlipDrops = 10;
        public Color RainSlipDropColor = new Color(0.72f, 0.86f, 1f, 0.8f);
    }
}
