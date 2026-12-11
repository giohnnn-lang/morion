using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Soft distance blur (tilt-shift feel)")]
        [Tooltip("Gaussian depth of field: the heroine and everything around her stay sharp, the far field melts softly, so the high quarter view reads like a little diorama.")]
        public bool DofEnabled = true;
        [Tooltip("Blur starts this far (m) past the heroine (camera-to-heroine distance + this).")]
        public float DofStartPastFocus = 7f;
        [Tooltip("Blur reaches full strength this many metres after it starts.")]
        public float DofRamp = 22f;
        [Tooltip("Strength of the far blur (URP Gaussian max radius, 0.5..1.5).")]
        [Range(0.5f, 1.5f)] public float DofMaxRadius = 1.1f;
        [Tooltip("Higher quality sampling (smoother, a little more GPU). Off fits the GTX 1050 Ti budget.")]
        public bool DofHighQuality = false;
        [Tooltip("How fast the sharp zone follows camera zoom (1/s).")]
        public float DofFollow = 4f;
    }
}
