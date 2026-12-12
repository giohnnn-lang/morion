using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Feint (MonsterAI.Feint): a fox in reach may wind up exactly like a bite, twitch forward, then hop back and bite for real right after, catching a dodge thrown too early. Not in the automated runs")]
        public bool FeintEnabled = true;
        [Tooltip("Species that feint (comma separated ids).")]
        public string FeintSpecies = "fox";
        [Tooltip("Chance, each time its bite is ready, that it feints first; and the least time between feints (s).")]
        [Range(0f, 1f)] public float FeintChance = 0.3f;
        public float FeintCooldown = 7f;
        [Tooltip("The twitch forward after the wind-up: time (s), how far (local units) and how far it noses down (deg).")]
        public float FeintJabSeconds = 0.12f;
        public float FeintJabDist = 0.18f;
        public float FeintJabDeg = 6f;
        [Tooltip("The hop back: time (s), distance it moves back (m), hop height (local units) and how far it rears (deg).")]
        public float FeintBackSeconds = 0.32f;
        public float FeintBackDist = 0.8f;
        public float FeintBackHop = 0.12f;
        public float FeintBackDeg = 10f;
        [Tooltip("Its real bite comes this many seconds after the hop back ends.")]
        public float FeintFollowSeconds = 0.15f;
    }
}
