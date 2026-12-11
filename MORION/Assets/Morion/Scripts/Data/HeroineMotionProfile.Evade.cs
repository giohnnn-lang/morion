using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Dodge evade window (PlayerController.TryStartDodge -> Combatant.Evade)")]
        [Tooltip("For this long (s) from the start of a dodge, monster bites miss her. 0 = none (old rule). " +
                 "The dodge itself lasts DodgeSeconds (.3), so .22 leaves the tail of the roll open.")]
        [Range(0f, 0.6f)] public float DodgeEvadeSeconds = 0.22f;
    }
}
