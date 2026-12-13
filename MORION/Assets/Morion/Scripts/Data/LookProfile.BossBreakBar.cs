using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Boss break gauge: a thin strip under the boss HP bar that fills with her hits and pulses while the boss is groggy")]
        public bool BossBreakBarEnabled = true;
        [Tooltip("Strip height and gap under the HP bar (px).")]
        public float BossBreakBarHeight = 5f;
        public float BossBreakBarGap = 3f;
        public Color BossBreakBarBack = new Color(0.16f, 0.12f, 0.1f, 0.85f);
        public Color BossBreakBarFill = new Color(0.98f, 0.86f, 0.52f, 1f);
        [Tooltip("Colour when full / groggy, and how fast it pulses while groggy (Hz).")]
        public Color BossBreakBarFull = new Color(1f, 0.62f, 0.28f, 1f);
        public float BossBreakBarPulseHz = 3f;
        [Tooltip("How fast the strip follows the gauge (share per second).")]
        public float BossBreakBarSpeed = 3f;
    }
}
