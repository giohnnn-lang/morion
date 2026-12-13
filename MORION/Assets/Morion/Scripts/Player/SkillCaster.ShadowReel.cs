using UnityEngine;
using Morion.Combat;

namespace Morion
{
    // The shadow strike's landing sends the creature it cut reeling (MonsterAI.ShadowReel, MMOTION_SHADOWREEL).
    public partial class SkillCaster
    {
        public int ShadowReelsCaused { get; private set; }

        partial void OnDashReel(Combatant c)
        {
            if (c == null || c.IsDead) return;
            var ai = c.GetComponent<MonsterAI>();
            if (ai != null && ai.ShadowReel()) ShadowReelsCaused++;
        }

        internal void DashReelForTest(Combatant c) => OnDashReel(c);
    }
}
