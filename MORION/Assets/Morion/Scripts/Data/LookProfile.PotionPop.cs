using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Potion pop (HudPanel.PotionPop): potion counts on the status card flash when they change, grey when empty")]
        public bool PotionPopEnabled = true;
        [Tooltip("How long a flash takes to fade (s).")]
        public float PotionPopSeconds = 0.6f;
        [Tooltip("The potion dots' usual colours.")]
        public Color PotionPopRedDot = new Color(240.4f / 255f, 128.4f / 255f, 112.4f / 255f, 1f);
        public Color PotionPopBlueDot = new Color(120.4f / 255f, 180.4f / 255f, 240.4f / 255f, 1f);
        [Tooltip("Flash colour when one is drunk, and when one is gained.")]
        public Color PotionPopDrinkFlash = new Color(1f, 1f, 1f, 1f);
        public Color PotionPopGainFlash = new Color(1f, 0.86f, 0.42f, 1f);
        [Tooltip("Dot and number colour when she has none of that potion.")]
        public Color PotionPopEmptyDot = new Color(0.5f, 0.5f, 0.52f, 1f);
        public Color PotionPopEmptyNumber = new Color(0.66f, 0.66f, 0.68f, 1f);
    }
}
