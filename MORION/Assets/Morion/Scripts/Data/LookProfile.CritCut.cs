using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Critical cut line (Combat.CritCut)")]
        [Tooltip("A critical hit or a killing blow on a creature draws one thin, bright cut line across it, slanted against the blow and facing the camera, that zips across, holds a moment and thins away (real time, so it reads during the hit stop). A killing critical crosses it with a second line.")]
        public bool CritCutEnabled = true;
        [Tooltip("Cut length (m) at the least, and as a share of the creature's height when that is longer; a killing blow makes it longer by this factor.")]
        public float CritCutLength = 1.6f;
        public float CritCutBodyShare = 1.5f;
        public float CritCutKillMul = 1.25f;
        [Tooltip("Width at its middle (m), tapering to points at both ends.")]
        public float CritCutWidth = 0.07f;
        [Tooltip("Timing (real seconds): zipping across, holding, thinning away.")]
        public float CritCutDraw = 0.05f;
        public float CritCutHold = 0.05f;
        public float CritCutFade = 0.16f;
        [Tooltip("Slant from flat on screen (degrees), picked between these and leaning against the blow.")]
        public float CritCutAngleMin = 25f;
        public float CritCutAngleMax = 50f;
        [Tooltip("Brightness (HDR, for the bloom) of a critical and of a killing blow; the second line of a killing critical crosses at this angle (degrees).")]
        [ColorUsage(true, true)] public Color CritCutColor = new Color(3.2f, 3.0f, 2.6f, 1f);
        [ColorUsage(true, true)] public Color CritCutKillColor = new Color(3.6f, 2.4f, 1.6f, 1f);
        public float CritCutCrossDeg = 70f;
        [Tooltip("How many cut lines can show at once (pooled).")]
        public int CritCutPool = 6;
    }
}
