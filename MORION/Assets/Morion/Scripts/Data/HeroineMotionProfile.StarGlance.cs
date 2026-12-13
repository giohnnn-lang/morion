using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Star glance (HeroineMotion.StarGlance): after a star staff cast she watches her stardust go up, then follows it down to her feet")]
        public bool StarGlanceEnabled = true;
        [Tooltip("How far her face tips up while the dust hangs (deg), with her chest arching a little (deg).")]
        public float StarGlanceUpDeg = 18f;
        public float StarGlanceChestDeg = 4f;
        [Tooltip("After it lands (StarStaffDelay) her head dips this far to watch it settle round her feet (deg), over StarGlanceSettle s.")]
        public float StarGlanceDownDeg = 10f;
        public float StarGlanceSettle = 0.5f;
    }
}
