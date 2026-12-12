using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Ambush (MonsterAI.Ambush): some slimes spawn lying in wait, melted flat into the ground like a puddle and barely breathing; when she comes close (or anything stirs it) it springs up at her and bites at once. Not the boss or an elite; no rolls in the automated runs")]
        public bool AmbushEnabled = true;
        [Tooltip("Species that do it (ids, comma-separated) and the chance each spawn lies in wait.")]
        public string AmbushSpecies = "slime";
        public float AmbushChance = 0.25f;
        [Tooltip("How close she has to come (m) before it springs.")]
        public float AmbushRange = 3.5f;
        [Tooltip("Lying in wait: height (share), width (x), sink into the ground (m), slow breathing (share, breaths per second).")]
        public float AmbushFlat = 0.3f;
        public float AmbushWide = 1.35f;
        public float AmbushSink = 0.08f;
        public float AmbushBreathe = 0.05f;
        public float AmbushBreatheRate = 0.4f;
        [Tooltip("The spring: its time (s), height (m), how far toward her it hops (m), stretch in the air (share); its bite comes this soon after (s); word shown over it.")]
        public float AmbushPopSeconds = 0.45f;
        public float AmbushPopHeight = 0.9f;
        public float AmbushPopReach = 1.2f;
        public float AmbushStretch = 0.3f;
        public float AmbushBiteAfter = 0.1f;
        public string AmbushText = "!";
    }
}
