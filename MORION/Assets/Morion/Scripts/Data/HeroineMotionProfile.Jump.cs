using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Jump (PlayerController, LeftAlt)")]
        [Tooltip("Upward speed at take-off (m/s). 5.2 = the old fixed jump (about 1.4 m high).")]
        public float JumpSpeed = 5.2f;
        [Tooltip("A jump pressed this long (s) after she walked off an edge or the ground check flickered on a slope " +
                 "still goes. 0 = only while touching the ground (old rule).")]
        [Range(0f, 0.3f)] public float JumpCoyoteSeconds = 0.1f;
        [Tooltip("A jump pressed this long (s) before landing is remembered and goes on touch-down. 0 = off.")]
        [Range(0f, 0.3f)] public float JumpBufferSeconds = 0.12f;
        [Tooltip("Letting go of the key while still rising multiplies the upward speed by this, so a tap hops lower " +
                 "than a hold. 1 = always the full jump (old rule).")]
        [Range(0.2f, 1f)] public float JumpReleaseCut = 0.6f;
        [Tooltip("Gravity multiplier while falling, for a lighter rise and a firmer drop. 1 = same as rising (old rule).")]
        [Range(1f, 2.5f)] public float JumpFallGravityScale = 1.2f;
        [Tooltip("Take-off stretch: kick into the landing squash spring the other way, so she springs tall as she " +
                 "leaves the ground (landing kick is SquashKick 6). 0 = none (old rule).")]
        [Range(0f, 8f)] public float JumpTakeoffStretch = 3f;
    }
}
