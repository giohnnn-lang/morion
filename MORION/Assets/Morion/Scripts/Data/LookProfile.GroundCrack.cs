using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ground cracks (Combat.GroundCrack)")]
        [Tooltip("The heaviest blows split the ground: jagged cracks run out from where the boss's slam lands and where her ultimate strikes, then close up and fade. Dark lines on the ground with a thin glowing seam inside (the ultimate's seam glows gold; the slam's is a dull ember). No cracks on water or with no ground below.")]
        public bool CrackEnabled = true;
        [Tooltip("How many main cracks, how many points each bends at, how far each bends (degrees), and the chance (0..1) a crack forks once halfway.")]
        public int CrackBranches = 8;
        public int CrackSegments = 4;
        public float CrackJitterDeg = 22f;
        [Range(0f, 1f)] public float CrackForkChance = 0.45f;
        [Tooltip("Crack width at the centre (m), tapering to a point; the glowing seam's width as a share of it.")]
        public float CrackWidth = 0.13f;
        [Range(0f, 1f)] public float CrackSeamShare = 0.35f;
        [Tooltip("Timing (s): the cracks run out over Open, stay, then fade; the seam's glow fades over its own time.")]
        public float CrackOpen = 0.14f;
        public float CrackStay = 2.2f;
        public float CrackFade = 1.2f;
        public float CrackSeamFade = 0.7f;
        [Tooltip("Crack radius as a share of the slam's radius and of the ultimate's radius.")]
        public float CrackSlamShare = 0.85f;
        public float CrackUltShare = 0.6f;
        [Tooltip("Colours: the dark crack (its alpha is how dark), the slam's seam and the ultimate's seam (HDR for the bloom).")]
        public Color CrackColor = new Color(0.16f, 0.12f, 0.09f, 0.8f);
        [ColorUsage(true, true)] public Color CrackSlamSeam = new Color(1.1f, 0.55f, 0.22f, 1f);
        [ColorUsage(true, true)] public Color CrackUltSeam = new Color(2.6f, 2.0f, 0.9f, 1f);
        [Tooltip("How far down from the blow the ground is looked for (m), and how many crack sets can stay at once.")]
        public float CrackReach = 2.5f;
        public int CrackMax = 4;
    }
}
