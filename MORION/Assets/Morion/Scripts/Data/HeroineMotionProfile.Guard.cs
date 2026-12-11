using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Ready stance (HeroineMotion.Guard): with a monster after her close by, she sinks a little and leans in")]
        public bool GuardEnabled = true;
        [Tooltip("A living monster that has picked a target within this many metres puts her on guard.")]
        public float GuardRange = 7f;
        [Tooltip("Seconds she stays on guard after the last such monster is gone or far.")]
        public float GuardLinger = 2f;
        [Tooltip("How fast the stance comes in and goes away (weight per second).")]
        public float GuardInRate = 3f;
        public float GuardOutRate = 1.2f;
        [Tooltip("At full stance: pelvis drop (m, the knees bend through the foot IK) and chest lean forward (deg).")]
        public float GuardPelvisDrop = 0.045f;
        public float GuardChestDeg = 5f;
        [Tooltip("Share of the chest lean the head turns back, so her eyes stay on the fight.")]
        [Range(0f, 1f)] public float GuardHeadKeep = 0.7f;
        [Tooltip("Stance weight while she moves or swings (1 when standing).")]
        [Range(0f, 1f)] public float GuardWhileMoving = 0.35f;
        [Range(0f, 1f)] public float GuardInAttack = 0.5f;
        [Tooltip("Above this speed (m/s) she counts as moving.")]
        public float GuardStandSpeed = 0.3f;
    }
}
