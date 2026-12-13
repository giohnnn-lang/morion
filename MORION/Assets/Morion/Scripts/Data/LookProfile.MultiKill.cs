using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Multi-kill banner: several creatures felled close together (UI/MultiKillBanner)")]
        [Tooltip("When creatures fall within the window of each other, a word pops up high in the middle of the screen: 2, 3, 4 and more in a row each have their own word and colour. One banner at a time; a further kill upgrades it.")]
        public bool MultiKillEnabled = true;
        [Tooltip("Seconds allowed between one kill and the next for them to count together.")]
        public float MultiKillWindow = 1.3f;
        [Tooltip("Words for 2, 3, 4 kills in a row; past the last one, MultiKillMore is used with {0} = the count.")]
        public string[] MultiKillWords = { "더블 처치!", "트리플 처치!", "쿼드 처치!" };
        public string MultiKillMore = "{0}마리 연속 처치!";
        [Tooltip("Colours for 2, 3, 4 and more (the last is used past the end).")]
        public Color[] MultiKillColors =
        {
            new Color(1f, 0.9f, 0.5f, 1f),
            new Color(1f, 0.7f, 0.35f, 1f),
            new Color(1f, 0.52f, 0.45f, 1f),
            new Color(1f, 0.45f, 0.7f, 1f),
        };
        [Tooltip("Font size, height on the screen (share from the bottom), pop-in scale, how long it shows (s) and fades (s). Unscaled time.")]
        public int MultiKillFontSize = 44;
        [Range(0f, 1f)] public float MultiKillHeight = 0.7f;
        public float MultiKillPop = 1.6f;
        public float MultiKillHold = 1.1f;
        public float MultiKillFade = 0.35f;
    }
}
