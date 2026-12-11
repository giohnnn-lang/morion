using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Hurt gait (MonsterBounce.Hurt)")]
        [Tooltip("Below this share of HP a creature moves hurt: every other hop is lower (a limp), it lists to one side and sags a little. Deeper as HP drops.")]
        public bool HurtGaitEnabled = true;
        [Range(0.05f, 0.8f)] public float HurtGaitHpFraction = 0.35f;
        [Tooltip("How much lower the weak-side hop is (share of the hop) at the bottom of low HP.")]
        [Range(0f, 1f)] public float HurtLimpShare = 0.45f;
        [Tooltip("Lean to one side (deg) and flattening of the body (share of its height) at the bottom of low HP.")]
        public float HurtListDeg = 6f;
        [Range(0f, 0.3f)] public float HurtSagY = 0.05f;
        [Tooltip("How fast the hurt look comes and goes (per second).")]
        public float HurtGaitFadeRate = 2f;
    }
}
