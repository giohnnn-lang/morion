using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Just parry daunt (MonsterAI.JustDaunt): creatures near one she just-parried flinch and hold back")]
        [Tooltip("Whether this creature is daunted when a packmate close by is just-parried (it flinches toward it, as at a fallen packmate: Fallen*).")]
        public bool JustDauntEnabled = true;
        [Tooltip("Reach from the parried creature (m), read from the parried one's profile.")]
        public float JustDauntRadius = 5f;
        [Tooltip("Its next bite waits at least this long (s).")]
        public float JustDauntDelay = 0.6f;
    }
}
