using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Status pips (UI/MonsterBars.Status): small marks left of a monster's HP bar for burning, chilled and frozen")]
        public bool StatusPipsEnabled = true;
        [Tooltip("Pip size and the gap between pips and to the bar (px at 1080p).")]
        public float StatusPipSize = 11f;
        public float StatusPipGap = 3f;
        public Color StatusBurnColor = new Color(1f, 0.55f, 0.18f, 1f);
        public Color StatusChillColor = new Color(0.55f, 0.85f, 1f, 1f);
        public Color StatusFrozenColor = new Color(0.86f, 0.96f, 1f, 1f);
        [Tooltip("Dark backing behind each pip; the coloured part drains as the status wears off.")]
        public Color StatusPipBack = new Color(0.08f, 0.06f, 0.1f, 0.75f);
        [Tooltip("A chill this many seconds from its end or more shows a full pip.")]
        public float StatusChillFullSeconds = 3f;
        [Tooltip("The burning pip flickers this fast (Hz) by this much brightness.")]
        public float StatusBurnFlickerHz = 7f;
        [Range(0f, 0.6f)] public float StatusBurnFlicker = 0.25f;
        [Tooltip("A new pip pops in from this scale.")]
        public float StatusPipPop = 1.6f;
        [Tooltip("While a monster burns, is chilled or is frozen, its bar stays up instead of fading after the last hit.")]
        public bool StatusKeepsBar = true;
    }
}
