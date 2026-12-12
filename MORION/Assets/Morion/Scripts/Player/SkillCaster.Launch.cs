using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // MMOTION_LAUNCH: the power slash, and the shadow strike when it is critical, pop the creature they hit into the
    // air (MonsterAI.Launch).
    public partial class SkillCaster
    {
        public int Launched { get; private set; }

        partial void OnHeavyHit(Combatant c, SkillData s, bool crit)
        {
            if (c == null || c.IsDead || s == null) return;
            var ai = c.GetComponent<MonsterAI>();
            var M = ai != null ? ai.Motion : null;
            if (M == null) return;
            bool due = s.Kind == SkillKind.Single ? M.LaunchOnSlash : s.Kind == SkillKind.DashStrike && crit && M.LaunchOnDashCrit;
            if (due && ai.TryLaunch()) Launched++;
        }
    }
}
