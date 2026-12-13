namespace Morion.Combat
{
    // COMBAT_OVERKILL: how far past zero the killing blow went (MonsterAI.Overkill reads it).
    public partial class Combatant
    {
        public float LastOverkill { get; private set; }
    }
}
