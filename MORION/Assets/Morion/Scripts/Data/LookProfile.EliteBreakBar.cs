using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Elite break gauge (MonsterBars.EliteBreak)")]
        [Tooltip("A thin gauge under an elite's HP bar shows its break fill (MonsterAI.EliteBreak); while it reels groggy the gauge flashes and runs down with the spell.")]
        public bool EliteBreakBarEnabled = true;
        [Tooltip("Height and gap under the HP bar (reference pixels).")]
        public float EliteBreakBarHeight = 4f;
        public float EliteBreakBarGap = 2f;
        public Color EliteBreakBarBack = new Color(0.08f, 0.06f, 0.04f, 0.7f);
        public Color EliteBreakBarFill = new Color(1f, 0.82f, 0.35f, 1f);
        [Tooltip("Colours it flashes between while the elite is groggy, and how fast (Hz).")]
        public Color EliteBreakBarGroggy = new Color(1f, 0.97f, 0.8f, 1f);
        public float EliteBreakBarFlashHz = 5f;
    }
}
