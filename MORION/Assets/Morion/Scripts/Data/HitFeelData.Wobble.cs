using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Punch wobble (after the squash, the body springs tall and settles)")]
        [Tooltip("Height of the settle wobble as a share of the squash amount; 0 turns it off.")]
        [Range(0f, 1f)] public float PunchWobbleShare = 0.45f;
        [Tooltip("Wobble speed in cycles per second.")]
        public float PunchWobbleHz = 7f;
        [Tooltip("Real seconds the wobble takes to fade out after the squash ends.")]
        public float PunchWobbleSeconds = 0.22f;
    }
}
