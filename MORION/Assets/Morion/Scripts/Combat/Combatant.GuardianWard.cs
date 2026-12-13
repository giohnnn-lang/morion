namespace Morion.Combat
{
    public partial class Combatant
    {
        partial void GuardWard(ref float raw)
        {
            if (!IsPlayer) return;
            var pc = GetComponent<Morion.Player.PlayerController>();
            if (pc != null) pc.GuardianWardTake(ref raw);
        }
    }
}
