using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Wading: footsteps in pond water splash and leave ripple rings (Systems/Wading)")]
        public bool WadeEnabled = true;
        [Tooltip("A foot counts as in the water this far inside the shoreline (m), so the dry shore edge stays dusty.")]
        public float WadeInset = 0.2f;
        [Tooltip("Droplets thrown up by a walking / running step, their speed (sideways, up), life and size.")]
        public int WadeDroplets = 8;
        public int WadeRunDroplets = 13;
        public float WadeDropletSpread = 1.3f;
        public float WadeDropletUp = 2.6f;
        public float WadeDropletLife = 0.42f;
        public float WadeDropletSize = 0.065f;
        public Color WadeDropletColor = new Color(0.80f, 0.95f, 1f, 0.9f);
        [Tooltip("Ripple ring on the water: start / end radius (m), life (s), band width (relative), colour and alpha.")]
        public float WadeRingStart = 0.12f;
        public float WadeRingEnd = 0.85f;
        public float WadeRingSeconds = 0.9f;
        public float WadeRingWidth = 0.14f;
        public Color WadeRingColor = new Color(0.86f, 0.97f, 1f, 1f);
        [Range(0f, 1f)] public float WadeRingAlpha = 0.5f;
        [Tooltip("While someone stands still in the water, a slow ring every this many seconds.")]
        public float WadeIdleRingEvery = 1.8f;
        [Tooltip("Monsters (and the heroine when her feet aren't tracked) ripple once per this much travel (m).")]
        public float WadeStride = 0.9f;
        [Tooltip("Monster rings and splashes are this size of hers.")]
        public float WadeMonsterScale = 0.8f;
        public int WadeMaxRings = 32;
    }
}
