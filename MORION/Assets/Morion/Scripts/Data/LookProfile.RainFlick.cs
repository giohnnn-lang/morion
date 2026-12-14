using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Rain flick (Combat/WeaponSlash.RainFlick): in rain, her swing flings a spray of water off the blade's edge")]
        public bool RainFlickEnabled = true;
        [Tooltip("Only when the rain has made things at least this wet (0..1); the spray grows from half to full as it gets wetter.")]
        [Range(0f, 1f)] public float RainFlickWetFrom = 0.5f;
        [Tooltip("Droplets for an ordinary swing at full wet; the finishing swing throws more (multiplier).")]
        public int RainFlickCount = 8;
        public float RainFlickFinisherMul = 1.6f;
        [Tooltip("A blade at least this hot (0..1, the iron longsword's temper) steams in the rain instead (PlayerController.RainQuench), so it flings nothing; below that the spray thins as it heats. 0: heat is ignored.")]
        [Range(0f, 1f)] public float RainFlickHeatOff = 0.5f;
        [Tooltip("Where along the arc the droplets leave (0 start .. 1 end of the swing): they come off the later part, where the blade slows.")]
        [Range(0f, 1f)] public float RainFlickFrom = 0.45f;
        [Tooltip("How much each droplet heads outward from her rather than along the swing (0..1), and how much it tips up (0..1).")]
        [Range(0f, 1f)] public float RainFlickOut = 0.35f;
        [Range(0f, 1f)] public float RainFlickUp = 0.2f;
        [Tooltip("The droplets' speed (m/s), life (s) and size (m).")]
        public float RainFlickSpeed = 4.2f;
        public float RainFlickLife = 0.45f;
        public float RainFlickSize = 0.05f;
        public Color RainFlickColor = new Color(0.78f, 0.9f, 1f, 0.75f);
    }
}
