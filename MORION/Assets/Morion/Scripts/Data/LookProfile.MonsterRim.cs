using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Creature rim light: soft silhouette edge, warm pulse while winding up (Combat/MonsterRim)")]
        public bool MonsterRimEnabled = true;
        [Tooltip("Rim colour in calm (rgb).")]
        public Color MonsterRimColor = new Color(0.86f, 0.94f, 1f, 1f);
        [Tooltip("Rim strength in calm, and the extra share at full night (creatures read better in the dark).")]
        [Range(0f, 2f)] public float MonsterRimStrength = 0.35f;
        [Range(0f, 2f)] public float MonsterRimNightBoost = 0.6f;
        [Tooltip("How tight the rim hugs the silhouette (higher = thinner edge).")]
        [Range(0.5f, 8f)] public float MonsterRimPower = 3f;
        [Tooltip("Rim colour and strength while the creature winds up an attack, and how many pulses over the wind-up.")]
        public Color MonsterRimWindColor = new Color(1f, 0.55f, 0.3f, 1f);
        [Range(0f, 3f)] public float MonsterRimWindStrength = 1.1f;
        [Range(0f, 6f)] public float MonsterRimWindPulses = 2f;
        [Tooltip("How fast the rim warms up and cools down (per second).")]
        public float MonsterRimWarmRate = 8f;
        [Tooltip("Seconds between looks for new creatures (and putting the rim back after a hit flash).")]
        public float MonsterRimScan = 0.5f;
    }
}
