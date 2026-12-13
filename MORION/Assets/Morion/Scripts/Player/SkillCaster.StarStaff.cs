using Morion.Player;

namespace Morion
{
    // GEAR_STARSTAFF: after a skill's mana is spent, her star staff may give part of it back (PlayerController.StarStaff).
    public partial class SkillCaster
    {
        // self-tests that measure her mana exactly: hold the slow natural mana regen still while they run
        internal static bool RegenHoldForTest;

        partial void StarStaffSpent(float mpCost)
        {
            if (_player != null) _player.StarStaffCast(mpCost);
        }
    }
}
