using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Afterimages: soft glowing copies of the heroine left behind while she dodges or dashes (Systems/DodgeGhosts)")]
        public bool GhostEnabled = true;
        [Tooltip("Also leave afterimages during the dash-strike skill, not only the Space dodge.")]
        public bool GhostOnDash = true;
        [Tooltip("A new copy every this many seconds while the move lasts (a 0.28 s dodge leaves about 6).")]
        public float GhostEvery = 0.045f;
        [Tooltip("How long one copy takes to fade out (s).")]
        public float GhostLife = 0.32f;
        [Tooltip("Most copies alive at once; the oldest goes first.")]
        public int GhostMax = 10;
        [Tooltip("Tint of the copies, strength of a fresh copy, and how fast strength falls off (power on 1 - age).")]
        public Color GhostColor = new Color(0.62f, 0.80f, 1.00f);
        [Range(0f, 2f)] public float GhostStartAlpha = 0.55f;
        public float GhostFadePower = 1.6f;
        [Tooltip("Shader look: HDR brightness, rim sharpness (higher = thinner rim) and the faint fill across the body.")]
        public float GhostIntensity = 1.2f;
        [Range(0.5f, 8f)] public float GhostRimPower = 2.5f;
        [Range(0f, 1f)] public float GhostFill = 0.22f;
        [Tooltip("A copy drifts up this fast (m/s) and grows this much over its life, so it reads as dissolving.")]
        public float GhostRise = 0.18f;
        public float GhostGrow = 0.04f;
        [Tooltip("Renderers whose material is already transparent (auras, glows) are not copied.")]
        public bool GhostSkipTransparent = true;
    }
}
