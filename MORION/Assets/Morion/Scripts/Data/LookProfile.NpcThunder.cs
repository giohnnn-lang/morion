using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers and thunder (NpcLife.Thunder): duck at a rumble, tremble, then peek up at the sky")]
        public bool NpcThunderEnabled = true;
        [Tooltip("Only a rumble at least this near (0..1) makes them duck; its nearness scales the duck.")]
        [Range(0f, 1f)] public float NpcThunderFrom = 0.2f;
        [Tooltip("The whole reaction lasts this long (s); each villager starts up to this many s late.")]
        public float NpcThunderSeconds = 1.6f;
        public float NpcThunderSpread = 0.25f;
        [Tooltip("Ducked: bent forward (deg) and squashed down by this share, trembling side to side (deg, Hz).")]
        public float NpcThunderDuckDeg = 14f;
        public float NpcThunderSquash = 0.1f;
        public float NpcThunderTrembleDeg = 2.5f;
        public float NpcThunderTrembleHz = 11f;
        [Tooltip("At the end: tips back to peek up at the sky (deg).")]
        public float NpcThunderPeekDeg = 7f;
    }
}
