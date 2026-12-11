using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Feet on the ground (two-bone leg IK)")]
        public bool FootIKEnabled = true;
        [Tooltip("Layers the feet stand on. Character controllers, combatants and the heroine's own colliders are always skipped.")]
        public LayerMask FootGroundMask = ~0;
        [Tooltip("Ray start height above the character root (m).")]
        public float FootRayUp = 0.6f;
        [Tooltip("Furthest a foot may reach DOWN to find ground, e.g. a step edge or the CC skin gap (m).")]
        public float FootMaxDrop = 0.45f;
        [Tooltip("Furthest a foot may be pushed UP by a bump or slope (m).")]
        public float FootMaxRaise = 0.35f;
        [Tooltip("Extra sole offset (m). Positive lifts both feet if the soles sink into the ground.")]
        public float FootSoleOffset = 0f;
        [Tooltip("How fast each foot's height correction follows the ground (1/s).")]
        public float FootTargetSmoothing = 20f;
        [Tooltip("How fast the pelvis drops/rises to let the lower foot reach (1/s).")]
        public float PelvisSmoothing = 12f;
        [Tooltip("Share of the lower foot's drop the pelvis takes (1 = all of it).")]
        public float PelvisDropShare = 1f;
        [Tooltip("Foot counts as planted below this animated height above the sole plane (m); planted feet tilt to the ground.")]
        public float FootPlantHeight = 0.07f;
        [Tooltip("Max ankle tilt to match a slope (deg).")]
        public float FootMaxTilt = 25f;
        [Tooltip("Blend speed of the whole leg IK in/out (jump, dodge, death) (1/s).")]
        public float FootIKBlendRate = 10f;
        [Tooltip("Leg IK weight while dodging/rolling (0 = clip only).")]
        public float FootIKDodgeWeight = 0f;
    }
}
