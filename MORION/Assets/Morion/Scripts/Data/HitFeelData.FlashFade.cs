using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Hit flash fade (the flash holds a beat, then fades instead of switching off)")]
        public bool FlashFadeEnabled = true;
        [Tooltip("Share of the flash that stays at full brightness before it starts to fade.")]
        [Range(0f, 1f)] public float FlashHoldShare = 0.3f;
        [Tooltip("Shape of the fade: 1 even, higher drops quicker at first.")]
        public float FlashFadePower = 1.5f;
    }
}
