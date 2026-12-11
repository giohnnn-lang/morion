using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Camera: frame the fight and ease the zoom (Camera/QuarterViewCamera.Combat)")]
        [Tooltip("Slide the camera's aim toward the nearest creature so the heroine and her foe share the frame.")]
        public bool CamFightEnabled = true;
        [Tooltip("Creatures closer than this (m) count as in the fight.")]
        public float CamFightRange = 7f;
        [Tooltip("Share of the way toward the nearest creature the aim slides, and the most it may slide (m).")]
        [Range(0f, 0.6f)] public float CamFightShare = 0.3f;
        public float CamFightMaxShift = 1.4f;
        [Tooltip("Extra distance per creature beyond the first, and the most it may add (m).")]
        public float CamFightZoomPerFoe = 0.5f;
        public float CamFightZoomMax = 1.5f;
        [Tooltip("Seconds the fight framing takes to settle in or out.")]
        public float CamFightSmoothTime = 0.45f;
        [Tooltip("Ease the mouse-wheel zoom instead of jumping per wheel step, and how many seconds it takes.")]
        public bool CamZoomEase = true;
        public float CamZoomSmoothTime = 0.18f;
    }
}
