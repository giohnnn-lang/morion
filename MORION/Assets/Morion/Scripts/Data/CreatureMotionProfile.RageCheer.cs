using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Rage cheer (MonsterBounce.RageCheer): the boss roars into its second wind and the small creatures round it bounce, fired up")]
        public bool RageCheerEnabled = true;
        [Tooltip("Small creatures within this distance (m) of the boss when it roars cheer.")]
        public float RageCheerRadius = 10f;
        [Tooltip("How fast the roar carries (m/s), and the longest a creature waits for it (s).")]
        public float RageCheerRingSpeed = 8f;
        public float RageCheerMaxWait = 1f;
        [Tooltip("How long the cheer lasts (s) and how many hops it takes in that time.")]
        public float RageCheerSeconds = 1.1f;
        public float RageCheerHops = 3f;
        [Tooltip("How high each hop goes (m) and how much it stretches tall in the air (share).")]
        public float RageCheerHeight = 0.22f;
        public float RageCheerStretch = 0.1f;
        [Tooltip("How far it tips its face up toward the roar (deg) and wiggles side to side (deg).")]
        public float RageCheerLookUpDeg = 10f;
        public float RageCheerWiggleDeg = 9f;
    }
}
