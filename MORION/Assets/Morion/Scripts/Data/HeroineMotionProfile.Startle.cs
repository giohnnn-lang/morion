using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Startle (HeroineMotion.Startle): a monster close by notices her before she is on guard, and she starts")]
        public bool StartleEnabled = true;
        [Tooltip("Only a monster noticing her within this many metres startles her.")]
        public float StartleRange = 6f;
        [Tooltip("No startle once her ready stance is above this weight (she already knows), or within the cooldown (s).")]
        public float StartleMaxGuard = 0.3f;
        public float StartleCooldown = 4f;
        [Tooltip("Length of the start (s), and the quick shoulder lift and chest pull-back at its peak (deg).")]
        public float StartleSeconds = 0.35f;
        public float StartleShoulderDeg = 7f;
        public float StartleChestDeg = 4f;
    }
}
