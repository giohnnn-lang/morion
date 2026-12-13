using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Finisher echo (Player/PlayerController.Echo): a weapon's 3rd swing strikes again a beat later; share and size per weapon (WeaponSlashStyle.FinisherEcho*)")]
        public bool EchoEnabled = true;
        [Tooltip("Seconds after the finisher lands, and the echo's radius (m) for a weapon of size 1.")]
        public float EchoDelay = 0.2f;
        public float EchoRadius = 1.7f;
        [Tooltip("Knockback of the echo, the ring's brightness and the sparks it throws.")]
        public float EchoKnockback = 2.5f;
        public float EchoRingBright = 1.1f;
        public int EchoSparks = 10;
        [Tooltip("Light flash at the echo (0 = none).")]
        public float EchoLight = 3f;
    }
}
