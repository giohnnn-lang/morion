using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Shadow cross (ShadowCross): when the shadow strike lands, two blade strokes are drawn across the creature in an X, one after the other; each is cut from end to end, holds, then fades as it widens, and a burst of sparks flies out where they cross")]
        public bool ShadowEnabled = true;
        [Tooltip("Stroke length and widest width (m); tilt of each stroke from upright (degrees); height of the crossing point above the creature's feet (m).")]
        public float ShadowLength = 2.6f;
        public float ShadowWidth = 0.22f;
        public float ShadowTilt = 38f;
        public float ShadowHeight = 0.9f;
        [Tooltip("Timing (game s): each stroke is cut in this time; the second starts this much after the first; both hold, then fade.")]
        public float ShadowStroke = 0.07f;
        public float ShadowGap = 0.08f;
        public float ShadowHold = 0.12f;
        public float ShadowFade = 0.3f;
        [Tooltip("How much wider a stroke gets as it fades (x of its width); brightness; sparks where they cross.")]
        public float ShadowSpread = 1.8f;
        public float ShadowBrightness = 1.6f;
        public int ShadowSparks = 12;
    }
}
