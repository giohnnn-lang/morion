using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ultimate afterglow (UltimateStrike.Afterglow): after the bloom the dawn light lingers on her blade for a while")]
        public bool UltAfterglowEnabled = true;
        [Tooltip("How long the light lingers (s) after the bloom fades, and how much harder her swings land meanwhile (share, eases off as it fades).")]
        public float UltAfterglowSeconds = 6f;
        public float UltAfterglowDamage = 0.2f;
        [Tooltip("Golden sparks where each swing bites, motes shed along the blade (every s, how many), and their colour.")]
        public int UltAfterglowSparks = 6;
        public float UltAfterglowMoteEvery = 0.12f;
        public int UltAfterglowMotes = 2;
        public Color UltAfterglowColor = new Color(1f, 0.86f, 0.5f, 1f);
    }
}
