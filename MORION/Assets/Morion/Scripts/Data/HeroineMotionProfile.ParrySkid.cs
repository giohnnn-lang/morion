using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry skid (PlayerController.ParrySkid): a caught bite slides her back a short way")]
        public bool ParrySkidEnabled = true;
        [Tooltip("Starting slide speed (m/s) and how long it eases to a stop (s). Distance is about speed x seconds / 3.")]
        public float ParrySkidSpeed = 4f;
        public float ParrySkidSeconds = 0.18f;
        [Tooltip("Dust puffs at her heels as she slides.")]
        public int ParrySkidDust = 4;
    }
}
