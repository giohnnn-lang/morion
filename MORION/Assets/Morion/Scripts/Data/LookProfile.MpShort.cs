using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Mana short (HudPanel.MpShort): a skill turned down for want of mana shakes the MP bar and blinks the part still missing")]
        public bool MpShortEnabled = true;
        [Tooltip("How long the whole cue lasts (s).")]
        public float MpShortSeconds = 0.75f;
        [Tooltip("How far the MP bar shakes sideways at the start (px) and how fast (Hz).")]
        public float MpShortShakePx = 5f;
        public float MpShortShakeHz = 13f;
        [Tooltip("How many times the missing part blinks, and its colour (alpha = strength at the top of a blink).")]
        public int MpShortBlinks = 2;
        public Color MpShortNeedColor = new Color(0.78f, 0.88f, 1f, 0.6f);
        [Tooltip("The colour the MP numbers flush to at the start, fading back to white.")]
        public Color MpShortTextColor = new Color(1f, 0.6f, 0.58f, 1f);
    }
}
