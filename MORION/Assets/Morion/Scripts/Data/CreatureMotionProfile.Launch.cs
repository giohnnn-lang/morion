using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Launch (MonsterAI.Launch): a heavy skill hit (power slash; shadow strike when critical) pops a creature into the air in a backflip; it lands with a squash and a puff of dust and wobbles dazed before it carries on. Never the boss")]
        public bool LaunchEnabled = true;
        public bool LaunchOnSlash = true;
        public bool LaunchOnDashCrit = true;
        [Tooltip("Time in the air (s), peak height (m) and how far it flips over backwards (deg; 360 = a full flip).")]
        public float LaunchAirSeconds = 0.55f;
        public float LaunchHeight = 0.9f;
        public float LaunchSpinDeg = 360f;
        [Tooltip("Stretch up while rising (share).")]
        public float LaunchStretch = 0.12f;
        [Tooltip("Landing: squash (share) easing out over this long (s).")]
        public float LaunchLandSquash = 0.3f;
        public float LaunchLandSeconds = 0.22f;
        [Tooltip("Dazed after landing: this long (s), a side wobble of this many degrees at this rate (Hz).")]
        public float LaunchDazeSeconds = 0.4f;
        public float LaunchDazeDeg = 9f;
        public float LaunchDazeHz = 3f;
        [Tooltip("Least time between launches of the same creature (s).")]
        public float LaunchCooldown = 2.5f;
    }
}
