using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Fire blast (FireBlast): a fireball that reaches a creature bursts into tongues of flame that lick out and curl back, with embers and a scorch ring")]
        public bool BlastEnabled = true;
        [Tooltip("Flame tongues, their reach (m) with random spread, width at the root (m).")]
        public int BlastTongues = 11;
        public float BlastReach = 1.15f;
        public float BlastReachJitter = 0.35f;
        public float BlastWidth = 0.26f;
        [Tooltip("Timing (game s): out, then back in and fade. Tongues lean up by this share (fire rises).")]
        public float BlastOut = 0.08f;
        public float BlastBack = 0.3f;
        public float BlastRise = 0.45f;
        [Tooltip("Brightness, embers thrown, scorch ring radius (m), camera shake and impact light.")]
        public float BlastBrightness = 1.7f;
        public int BlastEmbers = 18;
        public float BlastRing = 1.4f;
        public float BlastShake = 0.12f;
        public float BlastLight = 5f;
    }
}
