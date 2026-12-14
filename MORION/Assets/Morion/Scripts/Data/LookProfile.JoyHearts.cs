using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Joy hearts (FX JoyHearts): little hearts float up from the heroine's head when she gets something good")]
        public bool JoyEnabled = true;
        [Tooltip("The least rarity that makes her this happy (0 common, 1 fine, 2 rare, 3 epic, 4 legendary, 5 unique), and how many hearts at that rarity / how many more per step above it (at most JoyMaxHearts).")]
        [Range(0, 5)] public int JoyMinRarity = 2;
        public int JoyFirstHearts = 2;
        public int JoyHeartsPerStep = 1;
        public int JoyMaxHearts = 6;
        [Tooltip("Timing (s): how far apart the hearts set off, each heart's life, its pop-in and its fade.")]
        public float JoyStagger = 0.12f;
        public float JoySeconds = 1.4f;
        public float JoyPopIn = 0.18f;
        public float JoyFadeOut = 0.45f;
        [Tooltip("Path: how high a heart rises (m), how wide it sways (m) and how often (Hz), how far apart they start across her head (m), and how far over her head they start (m).")]
        public float JoyRise = 0.75f;
        public float JoySway = 0.07f;
        public float JoySwayHz = 1.3f;
        public float JoySpread = 0.36f;
        public float JoyStartAbove = 0.04f;
        [Tooltip("Heart size (m across) and how much the later ones shrink (share each).")]
        public float JoySize = 0.16f;
        [Range(0f, 0.3f)] public float JoyShrink = 0.08f;
        [Tooltip("Colours: the hearts, how far the highest-rarity heart takes on the item's rarity colour (0..1), outline darkness (share of the colour) and the shine.")]
        public Color JoyColor = new Color(1f, 0.5f, 0.68f, 1f);
        [Range(0f, 1f)] public float JoyRarityTint = 0.55f;
        [Range(0f, 1f)] public float JoyRimDark = 0.55f;
        public Color JoyShine = new Color(1f, 1f, 1f, 0.9f);
    }
}
