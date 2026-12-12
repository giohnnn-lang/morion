using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Charge: a second attack. From mid range the creature paws the ground, then rushes in a straight line (MonsterAI.Charge)")]
        [Tooltip("Off: only the pounce bite. The boss does not charge unless ChargeOnBoss.")]
        public bool ChargeEnabled = true;
        public bool ChargeOnBoss = false;
        [Tooltip("It may start a charge while she is between these distances (m) and it is chasing her; chance per second; seconds before the next one; how many creatures may charge at once.")]
        public float ChargeMinRange = 3.5f;
        public float ChargeMaxRange = 7.5f;
        public float ChargeChance = 0.6f;
        public float ChargeCooldown = 7f;
        public int ChargeMaxAtOnce = 1;
        [Tooltip("Wind-up (s): it crouches back and paws the ground (rocks at this rate, Hz, by this much, deg) while a lane shows where it will run. It aims where she stands at the end.")]
        public float ChargeWindup = 0.75f;
        public float ChargeScrapeHz = 7f;
        public float ChargeScrapeDeg = 6f;
        public float ChargeCrouchBack = 0.12f;
        public float ChargeCrouchFlatten = 0.12f;
        [Tooltip("Run: speed (m/s) and how far (m); hit reach (m), damage (x its bite) and knockback; forward lean (deg) and stretch.")]
        public float ChargeSpeed = 10f;
        public float ChargeDistance = 8f;
        public float ChargeHitRadius = 0.9f;
        public float ChargeDamageMul = 1.3f;
        public float ChargeKnockback = 9f;
        public float ChargeLeanDeg = 14f;
        public float ChargeStretch = 0.12f;
        [Tooltip("After the run it skids to a stop (s). If it missed it is dizzy (s; wobbles by deg at Hz): a window to hit back. If it hit, a short recover (s).")]
        public float ChargeSkidSeconds = 0.35f;
        public float ChargeDizzySeconds = 1.3f;
        public float ChargeDizzyDeg = 12f;
        public float ChargeDizzyHz = 2.2f;
        public float ChargeRecoverSeconds = 0.35f;
        [Tooltip("Lane width (m) on the ground during the wind-up; dust puff interval (s) while pawing and skidding.")]
        public float ChargeLaneWidth = 0.9f;
        public float ChargeDustEvery = 0.08f;
    }
}
