namespace Morion.Combat
{
    // BOSS_BREAK: hits on the boss fill its break gauge, and land harder while it stands groggy (MonsterAI.Break).
    public partial class Combatant
    {
        MonsterAI _breakAi;
        bool _breakLooked;

        partial void BreakHit(ref float raw, ref bool crit)
        {
            if (IsPlayer) return;
            if (!_breakLooked) { _breakAi = GetComponent<MonsterAI>(); _breakLooked = true; }
            if (_breakAi != null) _breakAi.BreakIncoming(ref raw, ref crit);
        }
    }
}
