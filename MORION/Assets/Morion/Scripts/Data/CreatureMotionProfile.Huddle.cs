using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Huddle (MonsterBounce.Huddle): dozing creatures close together lean into each other and nod off in time")]
        public bool HuddleEnabled = true;
        [Tooltip("How near (m) a dozing neighbour must be, and how drowsy (0..1) both must be; it looks again every so often (s).")]
        public float HuddleRadius = 1.9f;
        [Range(0f, 1f)] public float HuddleMinDrowsy = 0.5f;
        public float HuddleLookEvery = 1.2f;
        [Tooltip("Leaning in: how far (deg), eased at this rate (per s). Then both sway together slowly (deg) at this rate (per s), in step.")]
        public float HuddleLeanDeg = 11f;
        public float HuddleRate = 0.6f;
        public float HuddleSwayDeg = 2.5f;
        public float HuddleSwayHz = 0.18f;
    }
}
