using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Burn panic (MonsterAI.BurnPanic): set alight, an ordinary creature may panic and dash about in a zigzag away from her, hopping high and fast, until the fire is out or the panic passes. Never the boss; not in the automated runs")]
        public bool PanicEnabled = true;
        [Tooltip("Chance each time it is set alight; how long the panic lasts at most (s, it also ends with the fire).")]
        [Range(0f, 1f)] public float PanicChance = 0.6f;
        public float PanicSeconds = 1.8f;
        [Tooltip("Run speed (x its own) and the zigzag: swing either side of straight away (deg) and swings per second.")]
        public float PanicSpeedMul = 1.5f;
        public float PanicZigDeg = 50f;
        public float PanicZigHz = 1.6f;
        [Tooltip("Hops while it runs: per second, height (m), stretch at the top (share), forward lean (deg).")]
        public float PanicHopRate = 5f;
        public float PanicHopHeight = 0.22f;
        public float PanicStretch = 0.1f;
        public float PanicLeanDeg = 10f;
    }
}
