using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Sun shafts through tree crowns (LightShafts)")]
        [Tooltip("Soft warm beams slant down from the nearest tree crowns along the sun, by day only.")]
        public bool ShaftsEnabled = true;
        [Tooltip("At most this many beams, from trees within ShaftMaxDistance (m) of the heroine.")]
        [Range(0, 24)] public int ShaftMax = 10;
        public float ShaftMaxDistance = 26f;
        [Tooltip("Longest beam (m); a beam also stops a little past the ground.")]
        public float ShaftLength = 8f;
        [Tooltip("Beam width at the crown and at the ground (m).")]
        public Vector2 ShaftWidth = new Vector2(0.9f, 1.6f);
        [ColorUsage(false, true)] public Color ShaftColor = new Color(1f, 0.92f, 0.72f);
        [Tooltip("Overall brightness (additive; keep low, these sit on top of everything).")]
        [Range(0f, 1f)] public float ShaftStrength = 0.16f;
        [Tooltip("Extra brightness when the sun is low (morning / late afternoon).")]
        [Range(0f, 2f)] public float ShaftLowSunBoost = 0.6f;
        [Tooltip("Slow breathing of each beam (cycles per second) and how deep it goes.")]
        public float ShaftPulseSpeed = 0.12f;
        [Range(0f, 1f)] public float ShaftPulseDepth = 0.35f;
    }
}
