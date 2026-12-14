using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers in the rain (NpcLife.Rain): hunch against it, then shake the water off when it stops")]
        public bool NpcRainEnabled = true;
        [Tooltip("At full wetness: hunched forward (deg) and squashed down by this share, with a small chilly shiver (deg, Hz).")]
        public float NpcRainHunchDeg = 6f;
        public float NpcRainSquash = 0.04f;
        public float NpcRainShiverDeg = 0.8f;
        public float NpcRainShiverHz = 7f;
        [Tooltip("How fast (per s) the hunch follows the weather's wetness.")]
        public float NpcRainRate = 0.8f;
        [Tooltip("When the rain stops after being at least this wet (0..1), each villager shakes the water off: side-to-side (deg, Hz) for this long (s), up to this many s apart.")]
        [Range(0f, 1f)] public float NpcRainShakeFrom = 0.5f;
        public float NpcRainShakeDeg = 9f;
        public float NpcRainShakeHz = 5f;
        public float NpcRainShakeSeconds = 0.8f;
        public float NpcRainShakeSpread = 1.2f;
    }
}
