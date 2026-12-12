using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Drink (MonsterAI.Drink): now and then a wander leg ends at a pond shore near home, where it dips down and laps")]
        public bool DrinkEnabled = true;
        [Tooltip("Chance a new wander leg goes to the water instead (0..1), and how long before it may drink again (s).")]
        [Range(0f, 1f)] public float DrinkChance = 0.3f;
        public float DrinkCooldown = 14f;
        [Tooltip("Farthest a drinking spot may be from its home (m), and how far back from the shoreline it stands (m).")]
        public float DrinkReach = 4.5f;
        public float DrinkGap = 0.4f;
        [Tooltip("How long it drinks (s) and how long dipping down / coming back up takes (s).")]
        public float DrinkSeconds = 3.2f;
        public float DrinkEase = 0.4f;
        [Tooltip("Nose-down lean while drinking (deg) and how far the body sinks (m).")]
        public float DrinkDipDeg = 22f;
        public float DrinkDipDrop = 0.04f;
        [Tooltip("Laps per second, the extra nod of each lap (deg) and its little squash (share of height).")]
        public float DrinkLapHz = 2f;
        public float DrinkLapDeg = 6f;
        public float DrinkLapSquash = 0.05f;
        [Tooltip("Size of the ripple ring each lap leaves on the water.")]
        public float DrinkRingScale = 0.3f;
    }
}
