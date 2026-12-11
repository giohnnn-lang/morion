using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Touchdown by ground (MonsterBounce.Surface)")]
        [Tooltip("Read the ground under each touchdown (StepSurfaces): dust colour, puff count and the paw sound follow it. Off = soil dust, no sound check (old rule).")]
        public bool TouchdownSurfaceEnabled = true;
        public Color TouchdownSoilDustColor = new Color(0.78f, 0.72f, 0.62f);
        public Color TouchdownStoneDustColor = new Color(0.76f, 0.76f, 0.78f);
        public Color TouchdownWoodDustColor = new Color(0.70f, 0.58f, 0.44f);
        [Tooltip("Share of TouchdownPuffs thrown on stone or wood (rounded half up); soil keeps them all.")]
        [Range(0f, 1f)] public float TouchdownHardPuffShare = 0.5f;
        [Tooltip("Pitch of the touchdown sound. Bigger strides sound lower: pitch x (TouchdownRefStride / CycleDist) ^ TouchdownPitchBySize.")]
        public float TouchdownStepPitch = 1f;
        public float TouchdownRefStride = 0.9f;
        [Range(0f, 1.5f)] public float TouchdownPitchBySize = 0.5f;
        [Tooltip("Level at a walk vs a full run (by gait energy): a creature ambling up is quieter than one charging.")]
        [Range(0f, 1f)] public float TouchdownWalkLevel = 0.6f;
    }
}
