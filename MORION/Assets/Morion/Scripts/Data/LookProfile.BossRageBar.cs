using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Boss rage on the boss bar (UI/BossBarUI.Rage): once the boss enrages, its bar burns orange and pulses, and its name gains a word")]
        public bool BossRageEnabled = true;
        [Tooltip("Bar colour while enraged, how fast it pulses (Hz) and how far each pulse eases back toward the plain colour (0..1).")]
        public Color BossRageColor = new Color(1f, 0.42f, 0.12f, 1f);
        public float BossRagePulseHz = 1.6f;
        [Range(0f, 1f)] public float BossRagePulse = 0.35f;
        [Tooltip("The name line while enraged; {0} is the boss's name.")]
        public string BossRageLabel = "{0} · 분노";
    }
}
