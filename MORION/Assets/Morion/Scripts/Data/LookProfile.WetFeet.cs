using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Wet feet (Systems/Footprints.WetFeet): stepping out of a pond, her prints are dark and wet for a while")]
        public bool WetFeetPrintsEnabled = true;
        [Tooltip("How long her feet stay wet after leaving the water (s); the wetness fades over that time.")]
        public float WetFeetSeconds = 10f;
        [Tooltip("Extra strength of a print made with fully wet feet, and extra time it stays before fading (s).")]
        public float WetFeetAlpha = 0.2f;
        public float WetFeetStay = 4f;
    }
}
