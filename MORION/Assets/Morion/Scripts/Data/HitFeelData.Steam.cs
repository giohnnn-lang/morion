using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Steam (Combat/Steam): fire meeting frost. A fireball on a chilled creature bursts into steam for a bonus hit; the ice nova on a burning one puts the fire out in a hiss of steam")]
        public bool SteamEnabled = true;
        [Tooltip("Bonus hit when a fireball meets a chilled creature: this share of the fireball's hit, counted as critical, with this knockback. The chill ends.")]
        public float SteamBurstShare = 0.6f;
        public float SteamBurstKnock = 6f;
        public string SteamBurstText = "증기 폭발";
        [Tooltip("Camera shake of the burst.")]
        public float SteamBurstShake = 0.25f;
        [Tooltip("The ice nova on a burning creature puts its fire out; this word pops over it.")]
        public string SteamDouseText = "치익";
        [Tooltip("Steam puffs: count for the burst and for a doused fire, size (m), life (s), rise speed (m/s) and colour.")]
        public int SteamBurstPuffs = 26;
        public int SteamDousePuffs = 12;
        public float SteamPuffSize = 0.7f;
        public float SteamPuffLife = 1.3f;
        public float SteamRise = 1.1f;
        public Color SteamColor = new Color(0.92f, 0.95f, 1.00f, 0.6f);
        [Tooltip("Ring on the ground under the burst (m).")]
        public float SteamRingRadius = 2.2f;
    }
}
