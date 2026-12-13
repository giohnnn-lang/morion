using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("XP gain (HudPanel.XpGain): XP she earns floats up from the XP bar, and the bar's edge flashes")]
        [Tooltip("When she earns XP a small \"+N XP\" rises from the end of the XP bar and fades; gains close together add up in the same label. The bar's leading edge flashes and the bar brightens for a moment.")]
        public bool XpGainEnabled = true;
        [Tooltip("Seconds within which a new gain adds to the shown label (and restarts its rise), seconds the label lives, and pixels it rises.")]
        public float XpGainJoin = 0.6f;
        public float XpGainSeconds = 1.2f;
        public float XpGainRise = 18f;
        [Tooltip("Label text ({0} = amount), font size and colour.")]
        public string XpGainFormat = "+{0} XP";
        public int XpGainFontSize = 13;
        public Color XpGainColor = new Color(1f, 0.9f, 0.55f, 1f);
        [Tooltip("Seconds the bar's edge flash lasts, its width (px), its colour, and how much the bar brightens toward white at the flash.")]
        public float XpGainFlashSeconds = 0.5f;
        public float XpGainFlashWidth = 10f;
        public Color XpGainFlashColor = new Color(1f, 0.98f, 0.85f, 0.95f);
        [Range(0f, 1f)] public float XpGainBrighten = 0.45f;
    }
}
