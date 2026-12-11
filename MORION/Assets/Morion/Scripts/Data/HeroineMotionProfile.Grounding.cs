using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Steady ground contact (HeroineMotion host)")]
        [Tooltip("The CharacterController's grounded flag drops for single frames on flat ground. A drop shorter than " +
                 "this (s) while she is not really rising or falling still counts as on the ground, so feet, footsteps, " +
                 "lean and idle sway do not twitch. 0 = use the raw flag.")]
        public float GroundFlickerSeconds = 0.1f;
        [Tooltip("Vertical speed (m/s) beyond which she is off the ground at once (a jump or a fall), flicker or not.")]
        public float GroundFlickerMaxVy = 1f;
    }
}
