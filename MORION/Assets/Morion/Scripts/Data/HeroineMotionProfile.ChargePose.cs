using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge pose (HeroineMotion.ChargePose): she coils back while winding up a charged slash")]
        public bool ChargePoseEnabled = true;
        [Tooltip("At full charge: chest turned away from the swing (deg), leaned in (deg), sword shoulder drawn back and up (deg).")]
        public float ChargeCoilDeg = 16f;
        public float ChargeLeanDeg = 6f;
        public float ChargeShoulderDeg = 10f;
        [Tooltip("How much of the coil the head turns back, so her eyes stay ahead (0 = turns with the chest, 1 = stays straight).")]
        [Range(0f, 1f)] public float ChargeHeadKeep = 0.8f;
        [Tooltip("Once full, a fine shiver of held tension in the shoulders: size (deg) and speed (Hz).")]
        public float ChargeTrembleDeg = 1.2f;
        public float ChargeTrembleHz = 17f;
        [Tooltip("How fast the pose follows the charge (1/s).")]
        public float ChargePoseRate = 14f;
    }
}
