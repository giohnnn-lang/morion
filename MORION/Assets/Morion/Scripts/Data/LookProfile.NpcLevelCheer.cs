using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers cheer her level-up (NpcLife.LevelCheer): turn to her and hop for joy")]
        public bool NpcLevelCheerEnabled = true;
        [Tooltip("Villagers within this distance (m) of her when she levels up cheer; each starts up to this many s late.")]
        public float NpcLevelCheerRange = 22f;
        public float NpcLevelCheerSpread = 0.6f;
        [Tooltip("After cheering, they keep facing her this long (s).")]
        public float NpcLevelCheerFace = 2.5f;
    }
}
