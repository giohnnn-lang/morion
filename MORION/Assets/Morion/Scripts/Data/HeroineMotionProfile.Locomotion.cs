using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Locomotion numbers (PlayerController; defaults = the old fixed numbers)")]
        [Tooltip("Run speed multiplier while sprint is held.")]
        public float SprintMultiplier = 1.5f;
        [Tooltip("Seconds to ease into the wanted speed while a direction is held, and to ease to a stop when let go.")]
        public float MoveSmoothTime = 0.05f;
        public float StopSmoothTime = 0.045f;
        [Tooltip("Share of the run speed kept while swinging (feet mostly planted), and how long after the step-in it lasts (s).")]
        [Range(0f, 1f)] public float SwingMoveShare = 0.3f;
        public float SwingSettleSeconds = 0.12f;
        [Tooltip("Step-in on a swing: forward speed at the start (m/s) and how long it lasts (s); it fades out linearly.")]
        public float LungeSpeed = 4.2f;
        public float LungeSeconds = 0.14f;
        [Tooltip("How fast she turns to face where she runs (1/s, frame-rate independent).")]
        public float FaceTurnRate = 14f;
        [Tooltip("Seconds between footstep dust puffs when walking / sprinting, and puffs per step " +
                 "(only when FootfallFx is not making dust from the feet).")]
        public float StepIntervalWalk = 0.24f;
        public float StepIntervalSprint = 0.16f;
        public int StepDustPuffs = 2;
        [Tooltip("Landing: falls faster than this (m/s) make dust and a squash; at LandFullFallSpeed the squash and " +
                 "thump are full strength.")]
        public float LandDustMinFallSpeed = 2f;
        public float LandFullFallSpeed = 8f;
        public int LandDustPuffs = 7;
        [Tooltip("Landing camera dip (m at full strength) and the landing strength (0..1 of LandFullFallSpeed) it starts at. " +
                 "0 dip = off (old rule).")]
        public float LandCamDip = 0.07f;
        [Range(0f, 1f)] public float LandCamDipMinStrength = 0.35f;
    }
}
