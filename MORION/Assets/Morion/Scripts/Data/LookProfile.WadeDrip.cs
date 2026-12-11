using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Dripping after wading: water runs off her legs for a while after she steps out of a pond (Systems/Wading.Drip)")]
        public bool WadeDripEnabled = true;
        [Tooltip("How long she drips after leaving the water (s); the drip slows to nothing over this time.")]
        public float WadeDripSeconds = 2.5f;
        [Tooltip("Drops per second just after she steps out.")]
        public float WadeDripRate = 12f;
        [Tooltip("Drops start between the feet and this height (m), within this radius (m) of her centre.")]
        public float WadeDripHeight = 0.55f;
        public float WadeDripRadius = 0.14f;
        [Tooltip("Drop size as a share of WadeDropletSize, and drop life (s).")]
        public float WadeDripSize = 0.55f;
        public float WadeDripLife = 0.35f;
    }
}
