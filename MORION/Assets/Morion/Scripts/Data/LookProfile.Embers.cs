using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Skill projectiles: embers shed along the flight and a lively flicker of the glowing core")]
        public bool ProjEmbersEnabled = true;
        [Tooltip("Embers per second, their life (s) and size (m).")]
        public float ProjEmberRate = 55f;
        public float ProjEmberLife = 0.32f;
        public float ProjEmberSize = 0.085f;
        [Tooltip("Random drift (m/s), how much of the projectile's speed they keep (0 = left hanging behind), and how much they rise.")]
        public float ProjEmberSpread = 0.7f;
        [Range(0f, 1f)] public float ProjEmberCarry = 0.12f;
        public float ProjEmberRise = 0.6f;
        [Tooltip("Embers are the projectile's colour lifted toward white by this much.")]
        [Range(0f, 1f)] public float ProjEmberWhite = 0.35f;
        [Tooltip("Core flicker: size wobble (fraction) and speed (Hz).")]
        [Range(0f, 0.4f)] public float ProjFlicker = 0.12f;
        public float ProjFlickerHz = 17f;
    }
}
