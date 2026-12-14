using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Chest peek (HeroineMotion.ChestPeek): opening a treasure chest she leans in to peek, then straightens up delighted")]
        public bool ChestPeekEnabled = true;
        [Tooltip("Only a chest this close to her (flat, m).")]
        public float ChestPeekRadius = 3.5f;
        [Tooltip("How long the whole moment lasts (s), and the share of it spent leaning in (0..1).")]
        public float ChestPeekSeconds = 1.6f;
        public float ChestPeekShare = 0.35f;
        [Tooltip("Leaning in: chest forward (deg) and head down (deg).")]
        public float ChestPeekLeanDeg = 14f;
        public float ChestPeekHeadDownDeg = 12f;
        [Tooltip("Delighted: chest back (deg), head up (deg) and shoulders up (deg).")]
        public float ChestPeekBackDeg = 6f;
        public float ChestPeekHeadUpDeg = 10f;
        public float ChestPeekShoulderDeg = 6f;
        [Tooltip("The most her head turns toward the chest (deg).")]
        public float ChestPeekTurnDeg = 25f;
    }
}
