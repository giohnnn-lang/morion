using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Screen fade: when she falls, the screen dims to a warm dark before the warp home, then opens again")]
        public bool FadeEnabled = true;
        public Color FadeColor = new Color(0.13f, 0.08f, 0.06f, 1f);
        [Tooltip("Seconds to dim before the respawn warp, to hold fully dark after it, and to open again.")]
        public float FadeOutSeconds = 0.7f;
        public float FadeHoldSeconds = 0.25f;
        public float FadeInSeconds = 0.8f;
        [Tooltip("A short line shown in the middle while it is dark (empty for none).")]
        public string FadeRespawnLine = "마을에서 다시 일어나요";
        public int FadeLineSize = 26;
        public Color FadeLineColor = new Color(1f, 0.92f, 0.8f, 1f);
    }
}
