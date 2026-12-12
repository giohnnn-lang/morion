using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("NPC glance (NpcLife.Glance): left alone, villagers now and then look off to one side, and shift their weight")]
        public bool NpcGlanceEnabled = true;
        [Tooltip("Seconds between glances (min, max) and how long each glance holds (min, max).")]
        public Vector2 NpcGlanceWait = new Vector2(4f, 10f);
        public Vector2 NpcGlanceHold = new Vector2(1f, 2.2f);
        [Tooltip("How far a glance turns from their own facing (deg, min and max); never past NpcMaxTurn.")]
        public float NpcGlanceMinDeg = 18f;
        public float NpcGlanceMaxDeg = 40f;
        [Tooltip("Slow side-to-side weight shift: lean (deg) and sways per second.")]
        public float NpcSwayDeg = 1.2f;
        public float NpcSwayHz = 0.11f;
    }
}
