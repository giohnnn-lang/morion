using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Holy dazzle (MonsterAI.HolyDazzle): her holy light (heal skill) dazzles creatures close by")]
        public bool HolyDazzleEnabled = true;
        [Tooltip("Reach from her (m), how long it stands shielding its eyes (s), then how slow it moves (share of speed) and for how long after (s).")]
        public float HolyDazzleRadius = 5f;
        public float HolyDazzleSeconds = 0.8f;
        [Range(0.1f, 1f)] public float HolyDazzleSlow = 0.6f;
        public float HolyDazzleSlowSeconds = 1.2f;
        [Tooltip("Pose: rears back (deg) and squashes (share), with a small shake (deg) as if blinking the light away.")]
        public float HolyDazzleTiltDeg = 16f;
        public float HolyDazzleSquash = 0.12f;
        public float HolyDazzleShakeDeg = 3f;
        public float HolyDazzleShakeHz = 9f;
    }
}
