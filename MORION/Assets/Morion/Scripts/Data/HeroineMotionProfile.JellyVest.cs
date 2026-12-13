using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Jelly vest (PlayerController.JellyVest): slime-jelly body gear wobbles under a blow and cushions the knockback")]
        public bool JellyVestEnabled = true;
        [Tooltip("ItemData.Id of the body gear made of slime jelly.")]
        public string[] JellyVestItems = { "slime_jelly_vest", "kings_mantle" };
        [Tooltip("Share of a blow's knockback the jelly soaks up (0..1).")]
        [Range(0f, 1f)] public float JellyVestCushion = 0.4f;
        [Tooltip("How hard the blow squashes her body spring (0..1 of a hard landing), so she wobbles like jelly.")]
        [Range(0f, 1f)] public float JellyVestWobble = 0.55f;
        [Tooltip("Jelly droplets that spray from her chest, and their colour.")]
        public int JellyVestDrops = 8;
        public Color JellyVestColor = new Color(0.5f, 0.95f, 0.55f, 1f);
    }
}
