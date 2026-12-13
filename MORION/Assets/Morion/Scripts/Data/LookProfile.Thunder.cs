using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Thunder: in heavy rain a far-off strike lights the whole picture, then a rumble rolls in (Systems/LookDirector.Thunder)")]
        public bool ThunderEnabled = true;
        [Tooltip("Rain wetness (0..1) from which strikes can come; below it the sky stays quiet.")]
        [Range(0f, 1f)] public float ThunderMinWet = 0.75f;
        [Tooltip("Seconds between strikes (random in range). The count restarts each time the rain gets heavy enough.")]
        public Vector2 ThunderEvery = new Vector2(14f, 34f);
        [Tooltip("Whole flash in seconds: a sharp first flash and a weaker second flicker inside it.")]
        public float ThunderFlashSeconds = 0.6f;
        [Tooltip("Strength of the second flicker against the first (0 = one flash only).")]
        [Range(0f, 1f)] public float ThunderSecondFlash = 0.6f;
        [Tooltip("Post exposure added at the peak of the flash of the nearest strike.")]
        public float ThunderFlashExposure = 0.85f;
        [Tooltip("White balance shift at the peak (negative = cooler, blue-white).")]
        public float ThunderFlashTemperature = -16f;
        [Tooltip("Saturation shift at the peak (the flash washes colour out a little).")]
        public float ThunderFlashSaturation = -10f;
        [Tooltip("Flash strength of the farthest strike against the nearest (each strike picks a distance at random).")]
        [Range(0f, 1f)] public float ThunderFarFlash = 0.5f;
        [Tooltip("Seconds from the flash to the rumble: x for the nearest strike, y for the farthest.")]
        public Vector2 ThunderRumbleDelay = new Vector2(0.5f, 2.6f);
        [Tooltip("Rumble length in seconds, and its level for the nearest strike (the farthest plays at half).")]
        public float ThunderRumbleSeconds = 3.4f;
        public float ThunderVolume = 0.3f;
    }
}
