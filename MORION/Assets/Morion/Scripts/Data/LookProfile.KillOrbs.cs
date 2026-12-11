using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Kill orbs: gold and experience motes burst from a fallen monster, hang, then fly into her")]
        public bool KillOrbsEnabled = true;
        [Tooltip("Orbs per kill: a base count plus one per this much XP, clamped; the boss gets the max.")]
        public int OrbBase = 4;
        public float OrbXpPerOrb = 10f;
        public int OrbMax = 14;
        public Color OrbGold = new Color(1f, 0.8f, 0.3f, 1f);
        public Color OrbXp = new Color(0.62f, 0.9f, 1f, 1f);
        [Tooltip("Orb size (m), how hard they burst out (m/s) and upward (m/s), and how long they hang before homing (s).")]
        public float OrbSize = 0.2f;
        public float OrbBurst = 3.2f;
        public float OrbBurstUp = 3.4f;
        public float OrbHang = 0.38f;
        [Tooltip("Homing: acceleration toward her (m/s^2), top speed (m/s), arrival distance (m), chest height (m).")]
        public float OrbHomeAccel = 46f;
        public float OrbHomeSpeed = 16f;
        public float OrbArrive = 0.45f;
        public float OrbChest = 1.0f;
        [Tooltip("Orbs still flying after this many seconds are absorbed anyway.")]
        public float OrbMaxSeconds = 2.2f;
    }
}
