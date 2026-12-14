using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Breath fog (HeroineMotion.BreathFog): on cold nights (and chilly rain) each breath out leaves a small puff of mist at her mouth")]
        public bool BreathFogEnabled = true;
        [Tooltip("Mist starts once the night is at least this dark (0..1) and is full at midnight; full rain brings that start earlier by this share of it (0..1). Never by day.")]
        [Range(0f, 1f)] public float BreathFogNightFrom = 0.4f;
        [Range(0f, 1f)] public float BreathFogRainAdd = 0.35f;
        [Tooltip("Mist bits in a full puff, and how many times more when she is out of breath after a run.")]
        public int BreathFogCount = 6;
        public float BreathFogWindedMul = 1.6f;
        [Tooltip("Where the puff leaves her head: forward (m) and down (m) from the head bone.")]
        public float BreathFogForward = 0.14f;
        public float BreathFogDown = 0.05f;
        [Tooltip("How fast the mist drifts out (m/s), and up (m/s), how long it lasts (s) and how big each bit is (m).")]
        public float BreathFogSpeed = 0.45f;
        public float BreathFogRise = 0.15f;
        public float BreathFogLife = 0.9f;
        public float BreathFogSize = 0.07f;
        public Color BreathFogColor = new Color(0.9f, 0.94f, 1f, 0.28f);
    }
}
