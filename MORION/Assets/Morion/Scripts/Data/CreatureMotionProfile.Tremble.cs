using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Windup tremble (MonsterBounce.Tremble): crouched to pounce, it quivers harder and harder until it springs")]
        public bool WindupTrembleEnabled = true;
        [Tooltip("Share of the windup that passes before the quiver starts (the crouch settles first).")]
        [Range(0f, 0.9f)] public float WindupTrembleStart = 0.3f;
        [Tooltip("How the quiver grows toward the spring: 1 = evenly, 2 = mostly in the last moments.")]
        public float WindupTrembleRamp = 2f;
        [Tooltip("Side-to-side shiver of the body at its strongest (local units) and its roll (deg).")]
        public float WindupTrembleAmp = 0.018f;
        public float WindupTrembleDeg = 3f;
        [Tooltip("Shiver speed (Hz).")]
        public float WindupTrembleHz = 20f;
    }
}
