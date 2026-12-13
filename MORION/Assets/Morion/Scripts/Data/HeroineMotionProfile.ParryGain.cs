using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Parry gain (PlayerController.ParryGain): a parry feeds the ultimate gauge (0..1)")]
        public bool ParryGainEnabled = true;
        [Tooltip("Gauge per parry, extra per chain link past the first, and the most one parry can add.")]
        public float ParryGainBase = 0.04f;
        public float ParryGainPerLink = 0.015f;
        public float ParryGainMax = 0.1f;
    }
}
