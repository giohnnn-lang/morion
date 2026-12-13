using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Just parry (MonsterAI.JustParry): when her parry was a just parry")]
        [Tooltip("Its reel and its opening to her counter last this many times longer (1 = no change).")]
        public float JustParryStretch = 1.5f;
    }
}
