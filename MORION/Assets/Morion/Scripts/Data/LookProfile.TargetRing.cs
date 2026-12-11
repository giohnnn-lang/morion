using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Target ring: a soft ring under the creature the next swing will turn toward (Combat/TargetRing)")]
        public bool TargetRingEnabled = true;
        [Tooltip("The swing turns toward the nearest creature within this distance (m); keep it equal to the swing's aim range.")]
        public float TargetRingRange = 3.2f;
        [Tooltip("Ring radius = the creature's ground footprint x this, plus TargetRingPad (m).")]
        public float TargetRingScale = 1.15f;
        public float TargetRingPad = 0.25f;
        [Tooltip("Colours: normal, and while that creature winds up an attack (a quiet warning).")]
        public Color TargetRingColor = new Color(1f, 0.86f, 0.5f, 0.75f);
        public Color TargetRingWarnColor = new Color(1f, 0.45f, 0.32f, 0.85f);
        [Tooltip("Seconds to fade in / out and to slide to a new target; spin speed of the outer dashes (rad/s).")]
        public float TargetRingFade = 0.12f;
        public float TargetRingSlide = 0.08f;
        public float TargetRingSpin = 0.9f;
        [Tooltip("A hit on the target flashes the ring (0..1) and the flash fades over this many seconds.")]
        [Range(0f, 1f)] public float TargetRingHitPulse = 1f;
        public float TargetRingPulseFade = 0.25f;
        [Tooltip("Shader look: ring width, edge softness, outer dash count and length, faint inner fill; lift off the ground (m).")]
        [Range(0.02f, 0.4f)] public float TargetRingWidth = 0.09f;
        [Range(0.005f, 0.2f)] public float TargetRingSoftness = 0.04f;
        [Range(0, 12)] public int TargetRingDashes = 3;
        [Range(0.05f, 0.95f)] public float TargetRingDashFill = 0.55f;
        [Range(0f, 0.5f)] public float TargetRingInnerFill = 0.08f;
        public float TargetRingLift = 0.03f;
    }
}
