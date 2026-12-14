using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers and chests (NpcLife.Chest): a chest opening nearby draws them up on tiptoe for a look")]
        public bool NpcChestEnabled = true;
        [Tooltip("A chest opening within this distance (m) catches their eye; the look lasts this long (s).")]
        public float NpcChestRange = 16f;
        public float NpcChestSeconds = 2.4f;
        [Tooltip("On tiptoe: stretched taller by this share, leaning toward it (deg); a little impressed hop (share of NpcGreetBounce) this far into the look (0..1).")]
        public float NpcChestTiptoe = 0.07f;
        public float NpcChestLeanDeg = 6f;
        public float NpcChestHop = 0.8f;
        [Range(0f, 1f)] public float NpcChestHopAt = 0.45f;
    }
}
