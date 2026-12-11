using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Sword strike reach (PlayerController.Strike)")]
        [Tooltip("How far ahead of her (m) the centre of the blade's hit area sits.")]
        public float StrikeReach = 1.4f;
        [Tooltip("Radius (m) of the hit area for the 1st/2nd swing and for the combo finisher (3rd swing).")]
        public float StrikeRadius = 1.6f;
        public float FinisherStrikeRadius = 1.9f;
        [Tooltip("Knockback given to what the swing hits, and to what the finisher hits.")]
        public float StrikeKnockback = 7.5f;
        public float FinisherKnockback = 11f;
    }
}
