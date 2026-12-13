using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Moonlight (PlayerController.Moonlight): a moon blade (LookProfile.MoonlightWeapons) bites harder at night")]
        [Tooltip("Extra share of a swing's damage at full night, scaled by how dark it is (0 = none).")]
        public float MoonlightDamage = 0.15f;
    }
}
