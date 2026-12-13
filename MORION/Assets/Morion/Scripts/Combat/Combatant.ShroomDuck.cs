namespace Morion.Combat
{
    // MMOTION_SHROOMDUCK: a mushroom ducked under its cap takes less from a blow (MonsterAI.ShroomDuck).
    public partial class Combatant
    {
        MonsterAI _dkAi;
        bool _dkLooked;

        partial void ShroomDuck(ref float raw)
        {
            if (IsPlayer || !MonsterAI.ShroomDuckLive) return;
            if (!_dkLooked) { _dkLooked = true; _dkAi = GetComponent<MonsterAI>(); }
            if (_dkAi != null) _dkAi.DuckIncoming(ref raw);
        }
    }
}
