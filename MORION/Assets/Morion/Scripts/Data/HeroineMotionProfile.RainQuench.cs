using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Rain quench (PlayerController.RainQuench): rain cools her heated iron blade sooner, hissing as the drops hit it")]
        public bool RainQuenchEnabled = true;
        [Tooltip("In the heaviest rain the blade holds its heat for only this share of IronTemperHold (scaled by how wet it is).")]
        [Range(0.1f, 1f)] public float RainQuenchHoldShare = 0.5f;
        [Tooltip("Rain lighter than this (Wet 0..1) does not quench.")]
        [Range(0f, 1f)] public float RainQuenchFrom = 0.15f;
        [Tooltip("While hot in the rain, a small puff of steam rises off the blade every this many seconds at full heat and full rain, this many motes.")]
        public float RainQuenchPuffEvery = 0.3f;
        public int RainQuenchPuff = 2;
    }
}
