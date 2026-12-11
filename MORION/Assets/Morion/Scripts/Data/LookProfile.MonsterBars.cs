using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Monster HP bars: a small bar over a monster after it is hit, fading out when the fight moves on")]
        public bool MonsterBarsEnabled = true;
        [Tooltip("Bar size in pixels at 1080p (scales with screen height) and how far above the monster's top it floats (m).")]
        public Vector2 MonsterBarSize = new Vector2(74f, 9f);
        public float MonsterBarHeadroom = 0.3f;
        [Tooltip("Seconds the bar stays after the last hit, then its fade-out time.")]
        public float MonsterBarHold = 4f;
        public float MonsterBarFade = 0.4f;
        [Tooltip("Bar pops to this scale on each hit and springs back.")]
        public float MonsterBarHitPop = 1.18f;
        public Color MonsterBarFill = new Color(0.96f, 0.52f, 0.34f, 1f);
        public Color MonsterBarTrail = new Color(1f, 0.92f, 0.78f, 0.95f);
        public Color MonsterBarBack = new Color(0.22f, 0.13f, 0.11f, 0.85f);
        [Tooltip("Most bars shown at once (the most recently hit win).")]
        public int MonsterBarMax = 12;
    }
}
