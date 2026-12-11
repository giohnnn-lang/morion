using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Hit react: flinch away from the hit (upper body, hip, head)")]
        [Tooltip("A hit tips the upper body away from the attacker (Combatant.LastHitDirection), nudges the hip that way (the feet stay planted by foot IK) and snaps the head toward the attacker, then everything springs back.")]
        public bool HitReactEnabled = true;
        [Tooltip("Peak tip of the chest away from the hit (deg).")]
        public float HitReactTipDeg = 9f;
        public float HitReactCritMul = 1.5f;
        public float HitReactMaxDeg = 20f;
        [Tooltip("How the tip is shared between Spine01 and Spine02 (they add up).")]
        [Range(0f, 1f)] public float HitReactSpine1Share = 0.4f;
        [Range(0f, 1f)] public float HitReactSpine2Share = 0.6f;
        [Tooltip("Share of the tip the head takes back so the eyes do not swing as far (0..1).")]
        [Range(0f, 1f)] public float HitReactHeadLevel = 0.4f;
        [Tooltip("Peak hip slide along the hit (m).")]
        public float HitReactHipShove = 0.04f;
        public float HitReactMaxShove = 0.1f;
        public float HitReactHz = 5f;
        [Range(0f, 1f)] public float HitReactDamping = 0.4f;
        [Tooltip("Head turn toward the attacker, as a share of the angle between facing and the attacker.")]
        [Range(0f, 1f)] public float HitReactHeadFollow = 0.3f;
        public float HitReactHeadMaxDeg = 18f;
        public float HitReactHeadHz = 3f;
        [Range(0f, 1f)] public float HitReactHeadDamping = 0.6f;
        [Tooltip("How much of the generic backward hurt flinch stays once this is on (0 = none, 1 = all).")]
        [Range(0f, 1f)] public float HitReactOldFlinchShare = 0.3f;
    }
}
