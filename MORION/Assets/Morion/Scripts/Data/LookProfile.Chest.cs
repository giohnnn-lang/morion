using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Treasure chest opening: a little wind-up, the lid swings open on its back hinge, light and glitter spill out, the reward pops")]
        public bool ChestFxEnabled = true;
        [Tooltip("Wind-up before the lid moves (s) and how much the chest squashes in it.")]
        public float ChestWindup = 0.16f;
        public float ChestSquash = 0.1f;
        [Tooltip("Lid swing: time (s), final angle (deg) and overshoot (0 = none, 1.7 = springy).")]
        public float ChestOpenSeconds = 0.5f;
        public float ChestOpenAngle = 105f;
        public float ChestOvershoot = 1.5f;
        [Tooltip("Glitter rising out of the chest and coins tossed over the rim.")]
        public int ChestGlints = 26;
        public int ChestCoins = 10;
        public float ChestGlintRise = 3.2f;
        public float ChestCoinToss = 1.8f;
        public Color ChestGlintColor = new Color(1f, 0.88f, 0.45f, 1f);
        public Color ChestCoinColor = new Color(1f, 0.74f, 0.22f, 1f);
        [Tooltip("Warm light that blooms from inside as the lid opens: colour, peak intensity, range (m), life (s).")]
        public Color ChestLightColor = new Color(1f, 0.82f, 0.5f, 1f);
        public float ChestLightIntensity = 2.4f;
        public float ChestLightRange = 4.5f;
        public float ChestLightSeconds = 1.1f;
        [Tooltip("When (s after the lid starts) the reward item rises out and the '+N G' shows.")]
        public float ChestRewardDelay = 0.28f;
        public Color ChestGoldColor = new Color(1f, 0.84f, 0.3f, 1f);
        public float ChestGoldSize = 1.05f;
    }
}
