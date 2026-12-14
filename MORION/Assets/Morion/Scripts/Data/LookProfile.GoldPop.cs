using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Gold pop (HudPanel.GoldPop): gold she gains floats up from the gold count and the coin bounces; gold spent shows too")]
        public bool GoldPopEnabled = true;
        [Tooltip("How long the label shows (s), how far it rises (px), and how soon gains join one label (s).")]
        public float GoldPopSeconds = 1.1f;
        public float GoldPopRise = 16f;
        public float GoldPopJoin = 0.6f;
        public int GoldPopFontSize = 13;
        [Tooltip("Label text for a gain and a spend ({0} is the amount).")]
        public string GoldPopGainFormat = "+{0}G";
        public string GoldPopSpendFormat = "-{0}G";
        public Color GoldPopGainColor = new Color(1f, 0.86f, 0.36f, 1f);
        public Color GoldPopSpendColor = new Color(0.95f, 0.66f, 0.62f, 1f);
        [Tooltip("The coin's bounce on a gain: how big it pops (scale), how long it rings (s), and how much it dips on a spend (scale).")]
        public float GoldPopCoinScale = 1.35f;
        public float GoldPopCoinSeconds = 0.5f;
        public float GoldPopSpendDip = 0.85f;
        [Tooltip("How much the gold count brightens toward white on a gain, fading with the bounce (0..1).")]
        public float GoldPopBrighten = 0.6f;
    }
}
