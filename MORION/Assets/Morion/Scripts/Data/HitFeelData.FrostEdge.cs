using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Frost edge (PlayerController.FrostEdge / EquipLook.FrostEdge): after the ice nova her blade stays frosted a while and its hits chill")]
        public bool FrostEdgeEnabled = true;
        [Tooltip("Seconds the blade stays frosted after an ice nova.")]
        public float FrostEdgeSeconds = 5f;
        [Tooltip("A blade hit while frosted slows the creature to this share of its speed for this long (the nova's slow, so it chills).")]
        [Range(0.1f, 1f)] public float FrostEdgeSlow = 0.75f;
        public float FrostEdgeSlowSeconds = 1.2f;
        [Tooltip("Frost sparkles shed along the blade: seconds between bursts, sparkles per burst, and frost flecks at each hit.")]
        public float FrostEdgeEvery = 0.12f;
        public int FrostEdgeSparks = 2;
        public int FrostEdgeHitSparks = 6;
        [ColorUsage(true, true)] public Color FrostEdgeColor = new Color(0.7f, 0.92f, 1.4f, 1f);
        [Tooltip("The last seconds the sparkles thin out, so the frost visibly wears off.")]
        public float FrostEdgeFadeOut = 1.2f;
    }
}
