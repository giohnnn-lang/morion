using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Wind brace (HeroineMotion.WindBrace): in strong gusts she leans into the wind and tucks her head")]
        public bool WindBraceEnabled = true;
        [Tooltip("Gusts above this (WindDirector.Gust01, 0..1, 0.5 average) start to push her; full at 1.")]
        [Range(0f, 0.99f)] public float WindBraceFrom = 0.65f;
        [Tooltip("How far her chest leans into the wind (deg) and how far her head tucks down (deg) at a full gust.")]
        public float WindBraceChestDeg = 6f;
        public float WindBraceHeadDeg = 5f;
        [Tooltip("A small sway with the gust (deg at full) and its rate (Hz).")]
        public float WindBraceSwayDeg = 1.2f;
        public float WindBraceSwayHz = 1.4f;
        [Tooltip("How quickly the brace follows the gust (weight per s). Her ready stance in a fight takes over.")]
        public float WindBraceRate = 2f;
    }
}
