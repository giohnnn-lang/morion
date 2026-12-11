using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Swings into pond water (Wading.StrikeSplash)")]
        [Tooltip("A swing whose blade point is over pond water throws a crown of droplets and a ring, bigger for the finisher and the skills.")]
        public bool WadeStrikeEnabled = true;
        [Tooltip("Droplets per normal swing, per finisher, and per skill burst.")]
        public int WadeStrikeDroplets = 10;
        public int WadeStrikeFinisherDroplets = 16;
        public int WadeStrikeSkillDroplets = 22;
        [Tooltip("Splash and ring size (x a footstep's) for a normal swing, the finisher, and a skill burst.")]
        public float WadeStrikeScale = 1.2f;
        public float WadeStrikeFinisherScale = 1.6f;
        public float WadeStrikeSkillScale = 2.2f;
    }
}
