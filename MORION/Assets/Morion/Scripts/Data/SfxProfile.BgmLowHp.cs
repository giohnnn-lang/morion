using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Music: low HP (BgmLayers.Night)")]
        [Tooltip("At low HP the music closes in (a low-pass that deepens as HP drops), fight or not, so the heartbeat comes forward.")]
        public bool BgmLowHpEnabled = true;
        [Tooltip("Low-pass cutoff at the bottom of low HP (Hz); it opens back to the day cutoff as HP recovers.")]
        public float BgmLowHpCutoffHz = 900f;
    }
}
