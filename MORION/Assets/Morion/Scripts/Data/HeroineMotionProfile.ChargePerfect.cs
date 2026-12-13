using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Charge perfect (PlayerController.ChargePerfect): let go right as the charge fills for a sure critical")]
        public bool ChargePerfectEnabled = true;
        [Tooltip("How long after the charge fills (s) a release still counts as perfect.")]
        public float ChargePerfectWindow = 0.2f;
        [Tooltip("The mark of a perfect release: colour, tight ring radius (m), sparks and a flash of light.")]
        public Color ChargePerfectColor = new Color(1f, 0.97f, 0.82f, 1f);
        public float ChargePerfectRing = 1.4f;
        public int ChargePerfectSparks = 22;
        public float ChargePerfectLight = 3f;
    }
}
