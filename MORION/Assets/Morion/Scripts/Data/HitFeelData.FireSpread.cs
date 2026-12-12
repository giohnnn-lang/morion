using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Fire spread (Combat/FireSpread): a creature that falls while burning bursts into flame and sets the creatures near it alight")]
        public bool FireSpreadEnabled = true;
        [Tooltip("Creatures within this distance (m) catch fire, the nearest first, at most this many.")]
        public float FireSpreadRadius = 3.5f;
        public int FireSpreadMax = 4;
        [Tooltip("Each one burns as if hit for this share of the hit that lit the fallen one (at least 1).")]
        public float FireSpreadShare = 0.8f;
        public string FireSpreadText = "불길 번짐";
        [Tooltip("Burst look: flame sparks where it fell and on each one caught, ring, light, camera shake, colour.")]
        public int FireSpreadSparks = 22;
        public int FireSpreadCatchSparks = 8;
        public float FireSpreadLight = 4f;
        public float FireSpreadShake = 0.15f;
        public Color FireSpreadColor = new Color(1.00f, 0.55f, 0.15f, 1f);
    }
}
