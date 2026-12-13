using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Moon crescent (PlayerController.MoonCrescent): at night a moon blade's finisher sends a crescent of moonlight ahead")]
        public bool MoonCrescentEnabled = true;
        [Tooltip("How dark it must be (0..1, see WeaponSlash.NightShare) for the crescent to fly.")]
        [Range(0f, 1f)] public float MoonCrescentFrom = 0.5f;
        [Tooltip("The path it strikes along, from her (m): length and full width.")]
        public float MoonCrescentLength = 5f;
        public float MoonCrescentWidth = 1.6f;
        [Tooltip("Share of the finisher's blow each foe on the path takes (foes the finisher itself hit are left alone), and how hard it pushes.")]
        public float MoonCrescentShare = 0.5f;
        public float MoonCrescentKnock = 4f;
        public int MoonCrescentSparks = 6;
        public Color MoonCrescentColor = new Color(0.66f, 0.82f, 1f, 1f);
    }
}
