using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Fright (MonsterBounce.Fright): a creature close to one that is killed flinches away from it")]
        public bool FrightEnabled = true;
        [Tooltip("Creatures closer than this (m) to the kill flinch; the closer, the harder.")]
        public float FrightRange = 4f;
        [Tooltip("Tip away from the kill (deg) and pop up (m) at point-blank range; uses the hit recoil's spring.")]
        public float FrightDeg = 9f;
        public float FrightHop = 0.05f;
    }
}
