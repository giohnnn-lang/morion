using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Shared wind: slow gusts, stronger in rain (Systems/WindDirector)")]
        [Tooltip("One wind strength for grass, trees and bushes, chimney smoke and cloud drift, so they all pick up and settle together.")]
        public bool WindEnabled = true;
        [Tooltip("Calm strength (1 = each system's own tuned amount).")]
        public float WindBase = 1f;
        [Tooltip("How far gusts raise and lower it (share of the base), and roughly how many seconds a gust lasts.")]
        [Range(0f, 1f)] public float WindGustAmount = 0.35f;
        public float WindGustPeriod = 9f;
        [Tooltip("Extra strength at full rain (share of the base).")]
        [Range(0f, 2f)] public float WindRainBoost = 0.35f;
        [Tooltip("Never weaker than this (share of the base), so things never stand dead still.")]
        [Range(0f, 1f)] public float WindFloor = 0.45f;
    }
}
