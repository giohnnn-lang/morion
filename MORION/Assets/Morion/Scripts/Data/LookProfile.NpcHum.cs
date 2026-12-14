using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villager hum (Systems NpcHum): villagers left to themselves hum a little tune now and then (music notes, FX HumNotes)")]
        public bool NpcHumEnabled = true;
        [Tooltip("Time between tunes for each villager (s, picked between the two).")]
        public float NpcHumEveryMin = 9f;
        public float NpcHumEveryMax = 18f;
        [Tooltip("Notes in one tune (picked between the two) and the gap between them (s, with a little spread).")]
        public int NpcHumNotesMin = 2;
        public int NpcHumNotesMax = 4;
        public float NpcHumNoteGap = 0.55f;
        [Tooltip("Not while she is with them, not deep in the night (night share above this), not in the rain (wet above this), and only within this distance of the camera (m).")]
        [Range(0f, 1f)] public float NpcHumMaxNight = 0.6f;
        [Range(0f, 1f)] public float NpcHumMaxWet = 0.3f;
        public float NpcHumMaxDistance = 26f;
    }
}
