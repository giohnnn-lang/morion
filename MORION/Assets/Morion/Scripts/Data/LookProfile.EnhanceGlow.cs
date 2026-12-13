using UnityEngine;

namespace Morion.Data
{
    // One step of the enhancement look: from this +level up, the held weapon sheds motes in this colour and,
    // when Gleam is on, a line of light runs from hilt to tip every GleamEvery seconds.
    [System.Serializable]
    public class EnhanceGlowTier
    {
        public int FromLevel = 3;
        public Color Color = new Color(1f, 0.86f, 0.46f, 1f);
        public float MotesPerSecond = 2f;
        public bool Gleam;
        public float GleamEvery = 2.4f;
        public int GleamMotes = 6;
    }

    public partial class LookProfile
    {
        [Header("Enhanced weapons glow: +3 warm sparks, +6 a running gleam, +9 sky blue, +10 rose (her model untouched)")]
        public bool EnhanceGlowEnabled = true;
        [Tooltip("Tiers in rising FromLevel order; the highest tier at or below the weapon's +level is used.")]
        public EnhanceGlowTier[] EnhanceGlowTiers =
        {
            new EnhanceGlowTier { FromLevel = 3, Color = new Color(1f, 0.86f, 0.46f, 1f), MotesPerSecond = 2f },
            new EnhanceGlowTier { FromLevel = 6, Color = new Color(1f, 0.72f, 0.32f, 1f), MotesPerSecond = 3.5f, Gleam = true, GleamEvery = 2.4f, GleamMotes = 6 },
            new EnhanceGlowTier { FromLevel = 9, Color = new Color(0.62f, 0.86f, 1f, 1f), MotesPerSecond = 5f, Gleam = true, GleamEvery = 1.7f, GleamMotes = 8 },
            new EnhanceGlowTier { FromLevel = 10, Color = new Color(1f, 0.58f, 0.86f, 1f), MotesPerSecond = 6.5f, Gleam = true, GleamEvery = 1.3f, GleamMotes = 10 },
        };
        [Tooltip("Lifetime (s) of an enhancement mote and of a gleam mote; how far a mote drifts up (m/s).")]
        public float EnhanceMoteLife = 0.8f;
        public float EnhanceGleamLife = 0.35f;
        public float EnhanceMoteRise = 0.3f;
    }
}
