using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ultimate grade (LookDirector.Ultimate): the screen dims and closes in while she gathers the ultimate, then flashes warm on release")]
        public bool UltGradeEnabled = true;
        [Tooltip("Gather: how far in (0..1 of the gather) the dim is fully in, and how much darker / greyer / closed-in it gets.")]
        public float UltGradeDimIn = 0.35f;
        public float UltGradeDimExposure = -0.45f;
        public float UltGradeDimSaturation = -25f;
        public float UltGradeDimVignette = 0.25f;
        public Color UltGradeDimVignetteColor = new Color(0.16f, 0.08f, 0.05f, 1f);
        [Tooltip("Release: a warm flash of this exposure / saturation that fades out over this many (real) seconds.")]
        public float UltGradeFlashExposure = 0.6f;
        public float UltGradeFlashSaturation = 12f;
        public float UltGradeFlashSeconds = 0.25f;
    }
}
