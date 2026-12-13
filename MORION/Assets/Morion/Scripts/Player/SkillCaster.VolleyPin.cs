using UnityEngine;
using Morion.Combat;

namespace Morion
{
    // Each multi-shot arrow that reaches a creature is counted toward its pin (MonsterAI.VolleyPin, MMOTION_VOLLEYPIN).
    public partial class SkillCaster
    {
        public int VolleyPinsCaused { get; private set; }

        void NoteVolleyHit(Combatant hit, Vector3 dir)
        {
            if (hit == null || hit.IsDead) return;
            var ai = hit.GetComponent<MonsterAI>();
            if (ai != null && ai.VolleyHit(dir)) VolleyPinsCaused++;
        }

        internal void VolleyHitForTest(Combatant hit, Vector3 dir) => NoteVolleyHit(hit, dir);
    }
}
