using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Grass ripple from big swings (GrassField.Wave)")]
        [Tooltip("The finisher and the spin skill send a ring through the grass that lays the blades outward as it passes.")]
        public bool GrassWaveEnabled = true;
        [Tooltip("How fast the ring spreads (m/s), its size when it starts (m) and how long it lasts (s).")]
        public float GrassWaveSpeed = 7f;
        public float GrassWaveStartRadius = 0.4f;
        public float GrassWaveLife = 0.45f;
        [Tooltip("Width of the ring's band of bent grass (m).")]
        public float GrassWaveWidth = 0.9f;
        [Tooltip("Bend at the blade tip (m) from the finisher, and from the spin skill.")]
        public float GrassWaveBend = 0.45f;
        public float GrassWaveSkillBend = 0.6f;
        [Tooltip("A landing on grass sends a small ring too: tip bend (m) for the hardest landing, and the landing strength (0..1) below which there is none.")]
        public float GrassWaveLandBend = 0.3f;
        [Range(0f, 1f)] public float GrassWaveLandMin = 0.35f;
        [Tooltip("Tip bend (m) of the ring when the slime king slams down on grass.")]
        public float GrassWaveBossBend = 0.8f;
    }
}
