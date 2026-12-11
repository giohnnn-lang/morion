using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Grass parts for monsters and villagers too (GrassField.Pushers)")]
        [Tooltip("Monsters and walking villagers near the heroine lean the grass away like she does.")]
        public bool GrassPushersEnabled = true;
        [Tooltip("How many of them at once (nearest first, up to 6) and how far from the heroine (m) they are looked for.")]
        [Range(0, 6)] public int GrassPushersMax = 6;
        public float GrassPushersRange = 18f;
        [Tooltip("Their push radius is their collider's size plus this (m), and the bend at the tip (m).")]
        public float GrassPushersPad = 0.35f;
        public float GrassPushersStrength = 0.3f;
        [Tooltip("Seconds between looking for who is around (positions themselves follow every frame).")]
        public float GrassPushersScan = 0.5f;
    }
}
