using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Plank splinter (PlayerController.PlankSplinter): a bite turned aside with the wooden shield takes splinters back")]
        public bool PlankSplinterEnabled = true;
        [Tooltip("Shields that splinter.")]
        public string[] PlankSplinterItems = { "novice_shield" };
        [Tooltip("The nearest creature within this distance (m) of the bite takes this share of her attack, pushed back this hard.")]
        public float PlankSplinterRadius = 1.6f;
        public float PlankSplinterShare = 0.35f;
        public float PlankSplinterKnock = 1.5f;
        [Tooltip("Wood chips that burst at the bite, and their colour.")]
        public int PlankSplinterChips = 9;
        public Color PlankSplinterColor = new Color(0.74f, 0.52f, 0.3f, 1f);
    }
}
