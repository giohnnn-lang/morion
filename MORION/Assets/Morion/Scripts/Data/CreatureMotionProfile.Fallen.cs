using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Packmate falls (MonsterAI.Fallen): monsters close by flinch, turn to look and hesitate a moment")]
        public bool FallenFlinchEnabled = true;
        [Tooltip("Monsters within this many metres of the one that fell react.")]
        public float FallenFlinchRadius = 5f;
        [Tooltip("Length of the flinch (s); it stands still meanwhile.")]
        public float FallenFlinchSeconds = 0.4f;
        [Tooltip("Squash (share of height) and rear-back tilt (deg) at the jolt.")]
        public float FallenFlinchSquash = 0.12f;
        public float FallenFlinchTiltDeg = 8f;
    }
}
