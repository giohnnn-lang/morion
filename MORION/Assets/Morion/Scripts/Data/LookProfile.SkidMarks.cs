using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Skid marks (Footprints.Skids): a knockback slide over soil scrapes two grooves into the ground")]
        public bool SkidMarksEnabled = true;
        [Tooltip("Width (m) of the scraped strip (two grooves side by side).")]
        public float SkidWidth = 0.16f;
        [Tooltip("How dark the marks are (alpha, before fading).")]
        [Range(0f, 1f)] public float SkidAlpha = 0.32f;
        [Tooltip("Seconds the marks stay at full strength, then seconds to fade out.")]
        public float SkidStay = 5f;
        public float SkidFade = 3f;
        [Tooltip("Most mark pieces kept at once (oldest go first).")]
        public int SkidMax = 80;
        [Tooltip("A slide point within this many seconds of the last one continues the same streak.")]
        public float SkidJoin = 0.25f;
        [Tooltip("Pieces shorter than this (m) wait for the next point; a jump longer than SkidMaxStep starts a new streak.")]
        public float SkidMinStep = 0.04f;
        public float SkidMaxStep = 0.8f;
    }
}
