using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Ice slip (MonsterBounce.IceSlip): on a frozen patch the creature teeters and skids, worse the faster it goes")]
        public bool IceSlipEnabled = true;
        [Tooltip("Seconds to find its footing wobbly after stepping on the ice, and to steady again after stepping off.")]
        public float IceSlipEase = 0.25f;
        [Tooltip("Side-to-side teeter (deg) standing still and at full speed; its rate (Hz).")]
        public float IceSlipRollStill = 4f;
        public float IceSlipRollMoving = 11f;
        public float IceSlipHz = 2.3f;
        [Tooltip("Front-back windmill (deg) and a skidding yaw sway (deg) at full speed.")]
        public float IceSlipPitch = 5f;
        public float IceSlipYaw = 9f;
        [Tooltip("Squash while teetering: lower and wider, as if bracing.")]
        public float IceSlipBrace = 0.05f;
    }
}
