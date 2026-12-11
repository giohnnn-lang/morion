using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Hit recoil (directional, every species)")]
        [Tooltip("On a hit the body tips away from the attacker, pops up a little and springs back.")]
        public bool RecoilEnabled = true;
        [Tooltip("Peak tilt away from the hit (deg).")]
        public float RecoilDeg = 12f;
        public float RecoilCritMul = 1.5f;
        public float RecoilMaxDeg = 24f;
        [Tooltip("Small upward pop on a hit (m, peak).")]
        public float RecoilHop = 0.05f;
        public float RecoilHz = 4.5f;
        [Range(0f, 1f)] public float RecoilDamping = 0.35f;
    }
}
