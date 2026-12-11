using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Music: night (BgmLayers.Night)")]
        [Tooltip("After dark the calm loop softens and loses its top; a fight opens it back up. Off = same music day and night (old rule).")]
        public bool BgmNightEnabled = true;
        [Tooltip("Calm loop level at full night, as a share of its day level.")]
        [Range(0f, 1f)] public float BgmNightVolume = 0.75f;
        [Tooltip("Low-pass cutoff by day (wide open) and at full night (Hz).")]
        public float BgmDayCutoffHz = 22000f;
        public float BgmNightCutoffHz = 1800f;
    }
}
