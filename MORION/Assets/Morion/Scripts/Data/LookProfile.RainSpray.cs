using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Rain spray (HitMatter.RainSpray): in rain, a creature struck flings a fan of water off its wet body along the blow")]
        public bool RainSprayEnabled = true;
        [Tooltip("Only when the rain has made things at least this wet (0..1); the spray grows from half to full as it gets wetter.")]
        [Range(0f, 1f)] public float RainSprayWetFrom = 0.5f;
        [Tooltip("Droplets for an ordinary hit at full wet; a critical hit and a killing blow throw more (multipliers).")]
        public int RainSprayCount = 10;
        public float RainSprayCritMul = 1.5f;
        public float RainSprayKillMul = 2f;
        [Tooltip("How wide the fan opens round the blow (deg), how much it tips up (0..1), and the droplets' speed (m/s), life (s) and size (m).")]
        public float RainSpraySpreadDeg = 110f;
        public float RainSprayUp = 0.45f;
        public float RainSpraySpeed = 3.2f;
        public float RainSprayLife = 0.5f;
        public float RainSpraySize = 0.07f;
        public Color RainSprayColor = new Color(0.74f, 0.88f, 1f, 0.8f);
    }
}
