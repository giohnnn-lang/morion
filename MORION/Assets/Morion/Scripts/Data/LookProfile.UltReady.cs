using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ultimate ready aura: she glows while her ultimate waits (Player/UltReadyAura)")]
        [Tooltip("While the ultimate gauge is full and ready, a warm glow gathers around her: motes of light rise from a ring at her feet, a soft ring pulses on the ground now and then, and a small light breathes at her side. When it first fills, a burst of light marks the moment. It fades out the moment she casts.")]
        public bool UltReadyEnabled = true;
        public Color UltReadyColor = new Color(1f, 0.86f, 0.55f, 1f);
        [Tooltip("Seconds to fade in when ready and out when not.")]
        public float UltReadyFadeIn = 0.4f;
        public float UltReadyFadeOut = 0.15f;
        [Tooltip("Rising motes: per second, from a ring of this radius (m), rising at this speed (m/s), life (s) and size (m).")]
        public float UltReadyMotes = 8f;
        public float UltReadyMoteRing = 0.55f;
        public float UltReadyMoteRise = 0.9f;
        public float UltReadyMoteLife = 1f;
        public float UltReadyMoteSize = 0.06f;
        [Tooltip("Ground ring: every this many seconds, this radius (m), this brightness (x colour).")]
        public float UltReadyPulseEvery = 1.4f;
        public float UltReadyPulseRadius = 0.9f;
        public float UltReadyPulseBright = 0.7f;
        [Tooltip("Breathing light at her side: intensity (0 = no light), range (m) and breath period (s).")]
        public float UltReadyLight = 1f;
        public float UltReadyLightRange = 2.6f;
        public float UltReadyBreath = 1.6f;
        [Tooltip("The moment it fills: sparks and a flash of this intensity.")]
        public int UltReadyBurst = 14;
        public float UltReadyFlash = 4f;
    }
}
