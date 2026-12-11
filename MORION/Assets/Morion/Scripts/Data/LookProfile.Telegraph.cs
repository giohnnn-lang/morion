using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Attack telegraph: a warm warning fan on the ground in front of a monster while it winds up")]
        public bool TelegraphEnabled = true;
        public Color TelegraphColor = new Color(1f, 0.46f, 0.24f, 1f);
        [Tooltip("Fan width (deg) and extra length past the attack reach for the pounce (m).")]
        public float TelegraphAngle = 80f;
        public float TelegraphExtra = 0.6f;
        [Tooltip("Brightness of the outline and of the filling area (the fill grows out to the edge as the pounce nears).")]
        public float TelegraphEdge = 0.55f;
        public float TelegraphFill = 0.3f;
        [Tooltip("Brightness boost in the last moment before the pounce, and how long the fan takes to fade after.")]
        public float TelegraphFlash = 0.6f;
        public float TelegraphFadeOut = 0.12f;
        [Tooltip("Scale for the boss's fan.")]
        public float TelegraphBossScale = 1.6f;
    }
}
