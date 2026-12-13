using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Elite bar (UI/MonsterBars.Elite): an elite's HP bar has a gold rim and its name and trait above it in its aura colour")]
        public bool EliteBarEnabled = true;
        [Tooltip("Name text size (px at 1080p) and the gap above the bar (px).")]
        public int EliteBarNameSize = 15;
        public float EliteBarNameGap = 2f;
        [Tooltip("Rim colour of an elite's bar (the bar's back shows around the fill as a rim).")]
        public Color EliteBarRim = new Color(1f, 0.8f, 0.36f, 0.95f);
    }
}
