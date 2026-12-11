using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Footfalls: dust where each foot actually lands, skid dust on hard stops and turns")]
        [Tooltip("Replaces PlayerController's timed step dust (every 0.24 s at the root) with a puff under the foot that just planted.")]
        public bool FootfallEnabled = true;
        [Tooltip("A foot counts as lifted once it is this far above its lowest recent height (m).")]
        public float FootLiftHeight = 0.05f;
        [Tooltip("...and as planted again once it is back within this height (m).")]
        public float FootContactHeight = 0.02f;
        [Tooltip("No footfall dust below this planar speed (m/s).")]
        public float FootfallMinSpeed = 0.6f;
        [Tooltip("Speed from which a footfall counts as a running step (more dust).")]
        public float FootfallRunSpeed = 3.4f;
        public int FootfallWalkPuffs = 1;
        public int FootfallRunPuffs = 2;
        public Color FootfallDustColor = new Color(0.78f, 0.70f, 0.55f, 1f);

        [Tooltip("Skid: a hard stop (deceleration, m/s^2) or a sharp turn (deg/s) at speed kicks dust at the feet.")]
        public bool SkidEnabled = true;
        public float SkidDecel = 9f;
        public float SkidTurnRate = 360f;
        public float SkidMinSpeed = 2.6f;
        public int SkidPuffs = 4;
        public float SkidCooldown = 0.4f;
    }
}
