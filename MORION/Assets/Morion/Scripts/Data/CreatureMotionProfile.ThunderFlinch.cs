using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Thunder flinch (MonsterBounce.ThunderFlinch): a near thunderclap makes the creature jump and look up")]
        public bool ThunderFlinchEnabled = true;
        [Tooltip("Strikes nearer than this (0 = farthest, 1 = nearest) make it flinch; at 1 the flinch is full.")]
        [Range(0f, 1f)] public float ThunderFlinchMinNear = 0.35f;
        [Tooltip("Tip back to look up (deg) and jump (m) at the nearest strike; uses the hit recoil's spring.")]
        public float ThunderFlinchDeg = 8f;
        public float ThunderFlinchHop = 0.06f;
        [Tooltip("Creatures farther than this (m) from the heroine do not react (out of sight anyway).")]
        public float ThunderFlinchRange = 30f;
    }
}
