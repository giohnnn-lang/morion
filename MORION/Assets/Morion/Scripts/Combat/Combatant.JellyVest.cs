namespace Morion.Combat
{
    // GEAR_JELLYVEST (hook): when the heroine takes a blow that gets through, her worn jelly gear gets a say in the
    // knockback before it is applied (Player/PlayerController.JellyVest).
    public partial class Combatant
    {
        partial void JellyKnock(ref float knockback)
        {
            if (!IsPlayer) return;
            var pc = GetComponent<Morion.Player.PlayerController>();
            if (pc != null) pc.JellyCushion(ref knockback);
        }
    }
}
