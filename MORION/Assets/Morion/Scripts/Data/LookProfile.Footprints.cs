using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Footprints: soft prints her steps leave on the ground, fading after a while (Systems/Footprints)")]
        public bool PrintsEnabled = true;
        [Tooltip("Steps slower than this (m/s) leave no print (shuffling on the spot).")]
        public float PrintMinSpeed = 0.4f;
        [Tooltip("Print size: width and length (m).")]
        public Vector2 PrintSize = new Vector2(0.12f, 0.22f);
        [Tooltip("Tint and strength of a fresh print on dry ground.")]
        public Color PrintColor = new Color(0.30f, 0.22f, 0.15f, 0.26f);
        [Tooltip("How long a print stays before it starts to fade, and how long the fade takes (s).")]
        public float PrintStay = 7f;
        public float PrintFade = 3f;
        [Tooltip("In rain (scaled by how wet it is): extra strength and extra time before fading, so prints read as mud.")]
        public float PrintWetAlpha = 0.16f;
        public float PrintWetStay = 6f;
        [Tooltip("Most prints at once; the oldest goes first.")]
        public int PrintMax = 64;
        [Tooltip("Height above the ground the print is laid at (m) and the steepest ground it is laid on (deg).")]
        public float PrintLift = 0.012f;
        public float PrintMaxSlope = 35f;
        [Tooltip("Shader look: edge softness and the darker pressed rim.")]
        [Range(0.02f, 0.5f)] public float PrintSoftness = 0.18f;
        [Range(0f, 1f)] public float PrintRim = 0.35f;
    }
}
