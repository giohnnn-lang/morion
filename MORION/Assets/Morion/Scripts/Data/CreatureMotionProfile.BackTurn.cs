using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Back turn (MonsterAI.BackTurn): struck from behind, a creature whips round to face her")]
        public bool BackTurnEnabled = true;
        [Tooltip("How long (s) it holds its bite while it turns round, so it does not bite the instant it faces her.")]
        public float BackTurnHold = 0.35f;
    }
}
