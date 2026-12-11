using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Interact highlight (soft white outline)")]
        [Tooltip("A soft white rim appears around the chest, villager or shopkeeper the heroine can use right now (E), and a faint one on the nearest such thing a little further away.")]
        public bool OutlineEnabled = true;
        public Color OutlineColor = new Color(1f, 1f, 0.97f, 0.9f);
        [Tooltip("Rim width in pixels (at 1080p; scales with resolution).")]
        public float OutlineWidthPx = 3f;
        [Tooltip("Full rim within this reach (m) of the heroine. Matches the E interaction reach.")]
        public float OutlineReach = 2.6f;
        [Tooltip("Faint hint rim out to this distance (m), at OutlineHintAlpha of the full strength.")]
        public float OutlineHintRadius = 5f;
        [Range(0f, 1f)] public float OutlineHintAlpha = 0.35f;
        [Tooltip("Gentle breathing of the rim (0 = steady) and its speed (Hz).")]
        [Range(0f, 0.5f)] public float OutlinePulse = 0.15f;
        public float OutlinePulseHz = 1.1f;
        [Tooltip("Fade in/out speed (1/s).")]
        public float OutlineFade = 10f;
    }
}
