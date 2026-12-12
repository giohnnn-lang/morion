namespace Morion.Combat
{
    // COMBAT_FREEZE: a hit on a creature frozen by the ice nova shatters its ice shell (Combat/Frozen) for a bonus
    // critical hit.
    public partial class Combatant
    {
        internal Frozen Ice;

        partial void FrozenHit(ref float raw, ref bool crit)
        {
            if (Ice != null && Ice.Holding) Ice.Shatter(ref raw, ref crit);
        }
    }
}
