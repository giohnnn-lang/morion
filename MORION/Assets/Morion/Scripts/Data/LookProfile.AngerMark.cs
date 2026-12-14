using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Anger mark (FX AngerMark): an SD-style red cross vein that throbs beside a creature's head when it is cross")]
        public bool AngerEnabled = true;
        [Tooltip("When it shows: the heroine dodged its bite (it overreached) / the boss flies into its rage (a bigger mark).")]
        public bool AngerOnWhiff = true;
        public bool AngerOnEnrage = true;
        public float AngerEnrageScale = 1.8f;
        [Tooltip("Size (m across) on a small creature, as a share of the body's height, and the most it gets.")]
        public float AngerSize = 0.22f;
        [Range(0.05f, 0.4f)] public float AngerShare = 0.2f;
        public float AngerMax = 0.5f;
        [Tooltip("Where it sits: height (share of the body's height) and how far out to the side, away from where a sweat drop goes (share of the half width, plus metres).")]
        [Range(0.5f, 1.3f)] public float AngerHeight = 0.95f;
        [Range(0f, 1.5f)] public float AngerSide = 0.75f;
        public float AngerSideAdd = 0.08f;
        [Tooltip("Shape: how thick each of the four curved strokes is (share of the mark), how far they curl (deg) and the dark outline (share).")]
        [Range(0.05f, 0.3f)] public float AngerStroke = 0.13f;
        [Range(40f, 120f)] public float AngerCurl = 80f;
        [Range(0f, 0.1f)] public float AngerOutline = 0.045f;
        [Tooltip("Timing: whole life (s), pop-in (s), fade at the end (s); throbs per second and how much each throb swells it (share).")]
        public float AngerSeconds = 1.3f;
        public float AngerPopIn = 0.14f;
        public float AngerFadeOut = 0.25f;
        public float AngerThrobHz = 3.2f;
        [Range(0f, 0.5f)] public float AngerThrob = 0.16f;
        [Tooltip("The same creature shows no new mark sooner than this (s).")]
        public float AngerCooldown = 1.6f;
        public int AngerMaxOut = 10;
        [Tooltip("Colours: the strokes and their outline.")]
        public Color AngerColor = new Color(1f, 0.25f, 0.22f, 1f);
        public Color AngerRim = new Color(0.45f, 0.05f, 0.08f, 1f);
    }
}
