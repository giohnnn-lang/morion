using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers watch fights (NpcLife.Watch): turn to a fight nearby, cheer a win, wince when she is hurt")]
        public bool NpcWatchEnabled = true;
        [Tooltip("A hit within this distance (m) of a villager catches its eye; it keeps watching this long (s) after the last hit.")]
        public float NpcWatchRange = 14f;
        public float NpcWatchHold = 3f;
        [Tooltip("While watching: leaning forward (deg), eager.")]
        public float NpcWatchLeanDeg = 5f;
        [Tooltip("A monster beaten in sight: a cheer hop this big (share of NpcCheerBounce), after this short delay (s).")]
        public float NpcWatchCheerShare = 0.7f;
        public float NpcWatchCheerDelay = 0.25f;
        [Tooltip("She is hurt in sight: the villager winces, leaning back (deg) and shrinking (share) for this long (s).")]
        public float NpcWatchWinceDeg = 8f;
        public float NpcWatchWinceSquash = 0.05f;
        public float NpcWatchWinceSeconds = 0.45f;
    }
}
