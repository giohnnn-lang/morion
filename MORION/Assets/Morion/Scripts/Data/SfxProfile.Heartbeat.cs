using UnityEngine;

namespace Morion.Data
{
    public partial class SfxProfile
    {
        [Header("Heartbeat at low HP (LookDirector.Combat)")]
        [Tooltip("A soft low lub-dub in time with the low-HP vignette's pulse.")]
        public bool HeartbeatEnabled = true;
        [Tooltip("Volume at its strongest (near empty HP); it grows as HP drops below the low-HP line.")]
        public float Heartbeat = 0.45f;
        [Tooltip("How far into low HP (0..1 of the vignette's amount) before it is heard.")]
        [Range(0f, 1f)] public float HeartbeatMinLow = 0.15f;
        [Tooltip("Where in the beat cycle (0..1) the sound starts; the vignette's first thump peaks at 0.08.")]
        [Range(0f, 1f)] public float HeartbeatPhase = 0.06f;
    }
}
