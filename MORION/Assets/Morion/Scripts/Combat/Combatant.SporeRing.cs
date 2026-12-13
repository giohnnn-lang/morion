namespace Morion.Combat
{
    // GEAR_SPORERING (hook): after a blow lands on the heroine and she is still standing, her worn mushroom ring
    // gets a look at the wound (Player/PlayerController.SporeRing).
    public partial class Combatant
    {
        partial void HurtAfter(float dmg)
        {
            if (!IsPlayer || dmg <= 0f || HP <= 0f) return;
            var pc = GetComponent<Morion.Player.PlayerController>();
            if (pc != null) pc.SporeRingHurt();
        }
    }
}
