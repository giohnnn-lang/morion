using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Luck gleam (EquipLook.LuckGleam): gold twinkles wink on the wooden sword while its next swing is the lucky one")]
        public bool NoviceLuckGleamEnabled = true;
        [Tooltip("Seconds between twinkles, and how many sparkles each twinkle has (colour: NoviceLuckColor).")]
        public float NoviceLuckGleamEvery = 0.25f;
        public int NoviceLuckGleamMotes = 2;
    }
}
