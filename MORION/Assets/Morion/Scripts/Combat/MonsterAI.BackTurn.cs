using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_BACKTURN: a creature struck from behind (Combatant.Backstab) whips round at once to face where the blow
    // came from, so only the first blow from behind is free; it holds its bite for BackTurnHold while it gathers
    // itself. The jump and glance (MonsterBounce.BackJolt) cover the snap. Gameplay: only where the backstab's extra
    // damage is live. Numbers: CreatureMotionProfile.BackTurn*.
    public partial class MonsterAI
    {
        public int BackTurns { get; private set; }

        internal void BackTurn(Vector3 hitDir)
        {
            var M = Motion;
            hitDir.y = 0f;
            if (M == null || !M.BackTurnEnabled || hitDir.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(-hitDir.normalized) * ModelRotation;   // face back along the blow, toward her
            _attackCd = Mathf.Max(_attackCd, Mathf.Max(0f, M.BackTurnHold));
            BackTurns++;
        }
    }
}
