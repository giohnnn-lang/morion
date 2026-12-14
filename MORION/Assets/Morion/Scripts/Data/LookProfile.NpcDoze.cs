using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villager doze (NpcLife.Doze): at night villagers left alone nod off; she startles them awake coming near")]
        public bool NpcDozeEnabled = true;
        [Tooltip("Left alone this long (s) at night before nodding off; how fast (per s) they drift off, and how much faster they wake.")]
        public float NpcDozeAfter = 6f;
        public float NpcDozeRate = 0.25f;
        public float NpcDozeWakeMul = 6f;
        [Tooltip("Dozing: head and body drooped forward (deg) with a slow nod (deg, per s), and sagging by this share.")]
        public float NpcDozeDroopDeg = 9f;
        public float NpcDozeNodDeg = 3f;
        public float NpcDozeNodHz = 0.22f;
        public float NpcDozeSag = 0.05f;
        [Tooltip("Woken by her coming near while this drowsy or more (0..1): a startled jump (bounce size) and a quick shake (deg) for this long (s).")]
        [Range(0f, 1f)] public float NpcDozeStartleFrom = 0.4f;
        public float NpcDozeStartleBounce = 0.16f;
        public float NpcDozeShakeDeg = 7f;
        public float NpcDozeShakeSeconds = 0.5f;
    }
}
