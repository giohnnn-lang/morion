using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge slash (PlayerController.ChargeSlash): keep holding attack after a swing to wind up a big slash")]
        public bool ChargeEnabled = true;
        [Tooltip("Hold this long (s) after the press before the wind-up starts, then this long to fill it.")]
        public float ChargeHoldStart = 0.35f;
        public float ChargeSeconds = 0.85f;
        [Tooltip("Let go before it is full and nothing happens; at full, the slash hits this many times her attack.")]
        public float ChargeDamageMul = 2.6f;
        [Tooltip("Where it bites: reach ahead of her (m), radius (m) and knockback.")]
        public float ChargeReach = 1.5f;
        public float ChargeRadius = 2.3f;
        public float ChargeKnockback = 13f;
        [Tooltip("Sparks gathering at the blade while it fills: one small burst every this many seconds, more as it fills.")]
        public float ChargeSparkEvery = 0.09f;
        public int ChargeSparksMax = 5;
        public Color ChargeColor = new Color(1f, 0.86f, 0.5f, 1f);
        [Tooltip("When it is full: a bright burst at the blade and a ring at her feet (m).")]
        public int ChargeReadySparks = 18;
        public float ChargeReadyRing = 1.2f;
        [Tooltip("The slash itself: ground ring (m), sparks and screen shake.")]
        public float ChargeSlashRing = 2.6f;
        public int ChargeSlashSparks = 26;
        public float ChargeSlashShake = 0.2f;
        [Tooltip("After the charged slash she waits this long (s) before the next swing.")]
        public float ChargeRecover = 0.45f;
    }
}
