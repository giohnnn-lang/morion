using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Boss break (MonsterAI.Break): her hits fill a break gauge; full, the boss reels groggy and takes extra damage")]
        public bool BreakEnabled = true;
        [Tooltip("Gauge filled per share of its max HP dealt (4 = a fifth of its health fills it). Crits fill this much more.")]
        public float BreakFillPerHp = 4f;
        public float BreakCritBonus = 0.5f;
        [Tooltip("Left alone this long (s) the gauge drains at this rate (share per second).")]
        public float BreakDecayDelay = 2.5f;
        public float BreakDecayPerSec = 0.12f;
        [Tooltip("Groggy time (s), damage multiplier while groggy, and how long before the gauge fills again (s).")]
        public float BreakSeconds = 3.2f;
        public float BreakDamageMul = 1.5f;
        public float BreakCooldown = 8f;
        [Tooltip("Groggy pose: slump (squash share), forward droop (deg), and a slow sway (Hz, deg).")]
        public float BreakSlump = 0.16f;
        public float BreakDroopDeg = 14f;
        public float BreakSwayHz = 1.3f;
        public float BreakSwayDeg = 5f;
        [Tooltip("The moment it breaks: word over it, colour, camera shake, sparks and ring size (m).")]
        public string BreakText = "브레이크!";
        public Color BreakColor = new Color(1f, 0.88f, 0.4f, 1f);
        public float BreakShake = 0.25f;
        public int BreakBurst = 28;
        public float BreakRing = 3f;
    }
}
