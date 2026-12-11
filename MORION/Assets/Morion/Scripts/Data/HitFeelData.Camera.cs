using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Camera shake feel")]
        [Tooltip("Smooth noise shake (eases out) instead of a new random offset every frame, which buzzes at high frame rates.")]
        public bool SmoothShake = true;
        [Tooltip("How fast the smooth shake wobbles (Hz).")]
        public float ShakeNoiseHz = 18f;
        [Tooltip("Camera roll added to the shake, degrees per meter of shake amplitude (0.2 m shake -> 0.8 deg).")]
        public float ShakeRollDegPerMeter = 4f;

        [Header("Directional camera kick (meters, follows the hit direction, springs back)")]
        public float KickNormal = 0.05f;
        public float KickCrit = 0.09f;
        public float KickKill = 0.14f;
        public float KickPlayerHit = 0.1f;
        public float KickHz = 6f;
        [Range(0f, 1f)] public float KickDamping = 0.6f;
    }
}
