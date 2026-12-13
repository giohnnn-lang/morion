using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Riposte (MonsterAI.Riposte): after she parries its bite, her first blow within this long is a counter (see Counter*)")]
        public bool RiposteEnabled = true;
        [Tooltip("How long it stays open after the parry (s).")]
        public float RiposteSeconds = 1.1f;
    }
}
