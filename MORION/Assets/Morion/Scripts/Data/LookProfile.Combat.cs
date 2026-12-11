using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Hurt pulse (the heroine takes damage)")]
        public bool HurtPulseEnabled = true;
        [Tooltip("Extra vignette at the moment of the hit, fading out.")]
        public float HurtVignette = 0.2f;
        public Color HurtVignetteColor = new Color(0.55f, 0.05f, 0.06f);
        [Tooltip("Chromatic aberration spike at the moment of the hit (0..1).")]
        public float HurtChromatic = 0.35f;
        [Tooltip("Fade time in real seconds (not slowed by hit stop).")]
        public float HurtPulseSeconds = 0.4f;
        public float HurtCritMul = 1.3f;

        [Header("Low HP (heartbeat vignette, colour drains)")]
        public bool LowHpEnabled = true;
        [Tooltip("HP fraction where the effect starts; it is full at 0 HP.")]
        [Range(0.05f, 0.6f)] public float LowHpThreshold = 0.3f;
        public float LowHpVignette = 0.14f;
        public float LowHpDesaturation = -25f;
        public float LowHpBeatHz = 1.2f;
        [Tooltip("Share of the vignette that pulses with the heartbeat (0..1).")]
        [Range(0f, 1f)] public float LowHpBeatShare = 0.35f;

        [Header("Kill flash (a monster dies to the heroine)")]
        public bool KillFlashEnabled = true;
        public float KillFlashExposure = 0.12f;
        public float KillFlashSeconds = 0.18f;
    }
}
