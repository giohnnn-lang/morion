using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Projectile homing (SkillCaster.Homing)")]
        [Tooltip("Fireballs and the triple shot bend gently toward a creature ahead of them, so a near miss still lands. Each shot picks the living creature closest to its own line inside the cone, so the triple shot's side shots go for side creatures when there are any. Off in the automated runs (tests turn it on).")]
        public bool HomingEnabled = true;
        [Tooltip("How fast a shot can turn (degrees per second), and how long after launch it flies straight before it starts to bend (s).")]
        public float HomingTurnDeg = 110f;
        public float HomingDelay = 0.06f;
        [Tooltip("Which creatures a shot looks for: within this half-angle of its flight (degrees) and this distance (m).")]
        [Range(5f, 90f)] public float HomingConeDeg = 35f;
        public float HomingRange = 9f;
    }
}
